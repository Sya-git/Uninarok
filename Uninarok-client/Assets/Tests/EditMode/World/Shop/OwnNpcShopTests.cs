using System;
using System.Linq;
using NUnit.Framework;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0029 FR-1, FR-3, FR-4, FR-5, FR-7 a FR-10 (PLAN-0029 4.2, 6; T2.6): a loja de NPC com a conexão simulada e sem cena.
    // Escritos antes do código (T2.7 os ativou). Usa WorldSession.Shop quando a sessão já o tiver (T2.8); antes disso,
    // uma loja própria inscrita à parte. Troca de mapa e morte só fecham a loja pelo WorldSession depois da T2.8: sem a
    // ligação, o teste chama Close, como o OwnNpcDialogTests.
    public class OwnNpcShopTests
    {
        const uint NpcId = 0x06000123;
        const uint Potion = 501, Knife = 1201, Arrow = 1750, Armor = 2301, Sword = 1101, Magnifier = 611;
        const uint Hand = 0x0002, Body = 0x0010, Ammo = 0x8000;
        const byte Healing = 0, ArmorType = 4, WeaponType = 5, AmmoType = 10, Usable = 2;
        const int Identified = 1, NormalFavorite = 2, EquipFavorite = 4;

        Rig _rig;
        OwnChatKit _chat;
        OwnNpcShop _shop;
        bool _wired;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            _chat = new OwnChatKit(_rig.Session);
            var wired = typeof(WorldSession).GetProperty("Shop");
            _wired = wired != null;
            if (_wired) _shop = (OwnNpcShop)wired.GetValue(_rig.Session);
            else
            {
                _shop = new OwnNpcShop(_rig.Session, _rig.Client, _rig.Flow);
                _shop.Register(new Subscriptions(_rig.Client));
            }
            _rig.Session.Status.Zeny = 1000;
        }

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
        }

        OwnCharacter Own => _rig.Session.Own;
        uint OwnId => _rig.Flow.Context.AccountId;
        int SentCount => _rig.Client.Sent.Count;

        // ---- pacotes de entrada (a carga, sem o id nem o tamanho) ----

        void Select() => _rig.Client.Deliver(new NPC_SHOP_SELECT(Hex(Le(NpcId))));

        static string BuyItem(uint id, uint price, uint final, byte type) =>
            Le(id) + Le(price) + Le(final) + $"{type:X2}" + Le16(0) + Le(0);

        void BuyList(params string[] items) => _rig.Client.Deliver(new NPC_BUY_LIST(Hex(string.Concat(items))));

        static string SellItem(int index, uint price, uint final) => Le16(index) + Le(price) + Le(final);

        void SellList(params string[] items) => _rig.Client.Deliver(new NPC_SELL_LIST(Hex(string.Concat(items))));

        void BuyResult(byte result) => _rig.Client.Deliver(new NPC_BUY_RESULT(Hex($"{result:X2}")));
        void SellResult(byte result) => _rig.Client.Deliver(new NPC_SELL_RESULT(Hex($"{result:X2}")));

        // ---- inventário e tabelas ----

        static string Normal(int index, uint id, byte type, int amount, uint location = 0, int flags = Identified) =>
            OwnInventoryTests.Normal(index, id, type, amount, location, flags);

        static string Equip(int index, uint id, byte type, uint location, uint wornAt = 0, int flags = Identified) =>
            OwnInventoryTests.Equip(index, id, type, location, wornAt, flags);

        // 2 poções x20, 3 flechas x100, 5 e 10 facas, 6 armadura vestida, 7 espada favorita, 9 lupa favorita.
        void FillInventory()
        {
            _rig.Client.Deliver(new INVENTORY_START(Hex("0000")));
            _rig.Client.Deliver(new INVENTORY_LIST_NORMAL(Hex("00" + string.Concat(
                Normal(2, Potion, Healing, 20), Normal(3, Arrow, AmmoType, 100, Ammo),
                Normal(9, Magnifier, Usable, 2, flags: Identified | NormalFavorite)))));
            _rig.Client.Deliver(new INVENTORY_LIST_EQUIP(Hex("00" + string.Concat(
                Equip(5, Knife, WeaponType, Hand), Equip(6, Armor, ArmorType, Body, Body),
                Equip(7, Sword, WeaponType, Hand, flags: Identified | EquipFavorite), Equip(10, Knife, WeaponType, Hand)))));
            _rig.Client.Deliver(new INVENTORY_END(Hex("0000")));
            _rig.Client.ClearRecords();
        }

        /// <summary>Loja de ferramentas: poção (50z, 46z com desconto), faca (equipamento, 100z) e flecha (munição, 10z).</summary>
        void OpenBuy()
        {
            BuyList(BuyItem(Potion, 50, 46, Healing), BuyItem(Knife, 100, 100, WeaponType), BuyItem(Arrow, 10, 10, AmmoType));
            Assert.AreEqual(ShopStage.Buying, _shop.Stage);
        }

        /// <summary>Venda: os índices 2, 3, 5 e 10 valem; 6 (vestido), 7 e 9 (favoritos) e 99 (sem item) não.</summary>
        void OpenSell()
        {
            FillInventory();
            SellList(SellItem(2, 25, 30), SellItem(3, 5, 6), SellItem(5, 50, 55), SellItem(6, 80, 80), SellItem(7, 60, 60),
                SellItem(9, 10, 10), SellItem(10, 50, 55), SellItem(99, 1, 1));
            Assert.AreEqual(ShopStage.Selling, _shop.Stage);
        }

        string[] Lines => _chat.Lines.Select(l => $"{l.Kind}:{l.Text}").ToArray();

        // ---- saída esperada ----

        static string ChoiceBytes(int type) => "C500" + Le(NpcId) + $"{type:X2}";

        static string BuyBytes(params (int amount, uint id)[] entries) =>
            "C800" + Le16(4 + 6 * entries.Length) + string.Concat(entries.Select(e => Le16(e.amount) + Le(e.id)));

        static string SellBytes(params (int index, int amount)[] entries) =>
            "C900" + Le16(4 + 4 * entries.Length) + string.Concat(entries.Select(e => Le16(e.index) + Le16(e.amount)));

        void AssertOnlySent(string hex)
        {
            Assert.AreEqual(1, SentCount, "envios");
            CollectionAssert.AreEqual(Hex(hex), _rig.Client.Sent[0].Bytes);
        }

        void AssertClosed()
        {
            Assert.AreEqual(ShopStage.Closed, _shop.Stage);
            Assert.IsFalse(_shop.IsOpen);
            Assert.AreEqual(0, _shop.Cart.Count);
            Assert.IsFalse(Own.Locked, "trava solta");
        }

        void Die(uint id) => _rig.Client.Deliver(VanishPacket(id, (byte)VanishReason.Died));

        // ---- abrir (FR-1, FR-9, FR-10) ----

        [Test]
        public void Select_OpensTheChoice_AndLocks_WithoutSending()
        {
            int changes = 0;
            _shop.Changed += () => changes++;
            Select();
            Assert.AreEqual(ShopStage.Choosing, _shop.Stage);
            Assert.IsTrue(_shop.IsOpen);
            Assert.IsTrue(Own.Locked);
            Assert.Greater(changes, 0);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ChooseBuy_SendsTheChoice_AndStaysOnTheChoiceUntilTheListComes()
        {
            Select();
            Assert.IsTrue(_shop.ChooseBuy());
            AssertOnlySent(ChoiceBytes(0));
            Assert.AreEqual(ShopStage.Choosing, _shop.Stage);
        }

        [Test]
        public void ChooseSell_SendsTheChoice()
        {
            Select();
            Assert.IsTrue(_shop.ChooseSell());
            AssertOnlySent(ChoiceBytes(1));
        }

        [Test]
        public void Choose_OutsideTheChoice_SendsNothing()
        {
            Assert.IsFalse(_shop.ChooseBuy());
            Assert.IsFalse(_shop.ChooseSell());
            OpenBuy();
            Assert.IsFalse(_shop.ChooseBuy());
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void Choose_SendFails_KeepsTheChoice()
        {
            Select();
            _rig.Client.AcceptSends = false;
            Assert.IsFalse(_shop.ChooseBuy());
            Assert.AreEqual(ShopStage.Choosing, _shop.Stage);
            _rig.Client.AcceptSends = true;
            Assert.IsTrue(_shop.ChooseSell());
            AssertOnlySent(ChoiceBytes(1));
        }

        [Test]
        public void Choose_WhileLoading_SendsNothing()
        {
            _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            _rig.Client.ClearRecords();
            Select();
            Assert.IsFalse(_shop.ChooseBuy(), "antes do MAP_LOADED o servidor ignora");
            Assert.AreEqual(0, SentCount);
            Assert.AreEqual(ShopStage.Choosing, _shop.Stage);
        }

        [Test]
        public void BuyList_OpensDirectly_WithoutSelect()
        {
            BuyList(BuyItem(Potion, 50, 46, Healing));
            Assert.AreEqual(ShopStage.Buying, _shop.Stage);
            Assert.IsFalse(_shop.Selling);
            Assert.IsTrue(Own.Locked);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void SellList_OpensDirectly_WithoutSelect()
        {
            OpenSell();
            Assert.IsTrue(_shop.Selling);
            Assert.IsTrue(Own.Locked);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ListAfterTheChoice_ReplacesIt()
        {
            Select();
            _shop.ChooseBuy();
            OpenBuy();
            Assert.AreEqual(3, _shop.Offers.Count);
            Assert.IsTrue(Own.Locked);
        }

        [Test]
        public void BuyList_FillsTheOffers_WithListAndFinalPrice()
        {
            OpenBuy();
            var potion = _shop.Offers[0];
            Assert.AreEqual((Potion, 50u, 46u, true, true), (potion.ItemId, potion.Price, potion.FinalPrice, potion.Stackable, potion.Discounted));
            var knife = _shop.Offers[1];
            Assert.AreEqual((Knife, false, false), (knife.ItemId, knife.Stackable, knife.Discounted));
            Assert.IsTrue(_shop.Offers[2].Stackable, "munição empilha");
        }

        [Test]
        public void NewList_ReplacesTheOffers_AndEmptiesTheCart()
        {
            OpenBuy();
            _shop.Add(0, 3);
            Assert.AreEqual(1, _shop.Cart.Count);
            BuyList(BuyItem(Arrow, 10, 10, AmmoType));
            Assert.AreEqual(1, _shop.Offers.Count);
            Assert.AreEqual(Arrow, _shop.Offers[0].ItemId);
            Assert.AreEqual(0, _shop.Cart.Count);
            Assert.AreEqual(ShopStage.Buying, _shop.Stage);
        }

        [Test]
        public void SellList_AfterBuyList_SwitchesTheMode()
        {
            OpenBuy();
            _shop.Add(0, 3);
            OpenSell();
            Assert.IsTrue(_shop.Selling);
            Assert.AreEqual(0, _shop.Cart.Count);
        }

        [Test, Ignore("pending T7.2")]
        public void EmptyList_OpensEmpty()
        {
            BuyList();
            Assert.AreEqual(ShopStage.Buying, _shop.Stage);
            Assert.AreEqual(0, _shop.Offers.Count);
            Assert.IsFalse(_shop.Confirm());
            _shop.Cancel();
            AssertOnlySent(BuyBytes()); // FR-9: cancelar com a lista aberta envia a lista vazia (C8 00 04 00)
            AssertClosed();
        }

        // ---- lista de venda (FR-3, D14) ----

        [Test]
        public void SellList_DropsWornFavoriteAndMissingItems()
        {
            OpenSell();
            CollectionAssert.AreEqual(new ushort[] { 2, 3, 5, 10 }, _shop.SellOffers.Select(o => o.Index).ToArray());
            var potion = _shop.SellOffers[0];
            Assert.AreEqual((25u, 30u), (potion.Price, potion.FinalPrice));
        }

        [Test]
        public void IsSellable_FollowsTheInventory()
        {
            OpenSell();
            Assert.IsTrue(_shop.IsSellable(_shop.SellOffers[0]));
            Assert.IsFalse(_shop.IsSellable(new ShopSellOffer(6, 80, 80)), "vestido");
            Assert.IsFalse(_shop.IsSellable(new ShopSellOffer(7, 60, 60)), "favorito");
            Assert.IsFalse(_shop.IsSellable(new ShopSellOffer(99, 1, 1)), "sem item");
        }

        [Test]
        public void SellList_HasNoLimitOfKinds()
        {
            _rig.Client.Deliver(new INVENTORY_START(Hex("0000")));
            _rig.Client.Deliver(new INVENTORY_LIST_NORMAL(Hex("00" + string.Concat(
                Enumerable.Range(0, 20).Select(i => Normal(2 + i, (uint)(900 + i), Healing, 5))))));
            _rig.Client.Deliver(new INVENTORY_END(Hex("0000")));
            SellList(Enumerable.Range(0, 20).Select(i => SellItem(2 + i, 10, 10)).ToArray());
            Assert.AreEqual(20, _shop.SellOffers.Count);

            for (int i = 0; i < 20; i++) Assert.IsTrue(_shop.Add(i, 5), $"linha {i}");
            Assert.AreEqual(20, _shop.Cart.Count);
            Assert.AreEqual(20 * 5 * 10, _shop.Cart.Total);
        }

        // ---- compra: PlanAdd e Add (FR-4, FR-7) ----

        [Test]
        public void PlanAdd_Buy_StackableAsks_WithInitialOne_AndMaxByZeny()
        {
            OpenBuy();
            var move = _shop.PlanAdd(0, false);
            Assert.AreEqual(ShopMoveKind.Ask, move.Kind);
            Assert.AreEqual(1000 / 46, move.Max);
            Assert.AreEqual(1, move.Initial);
        }

        [Test]
        public void PlanAdd_Buy_MaxIsThirtyThousand_WithEnoughZeny()
        {
            _rig.Session.Status.Zeny = 100_000_000;
            OpenBuy();
            Assert.AreEqual(ShopCart.MaxAmount, _shop.PlanAdd(0, false).Max);
        }

        [Test]
        public void PlanAdd_Buy_StackableWithRoomOne_StillAsks()
        {
            _rig.Session.Status.Zeny = 46;
            OpenBuy();
            var move = _shop.PlanAdd(0, false);
            Assert.AreEqual(ShopMoveKind.Ask, move.Kind);
            Assert.AreEqual(1, move.Max);
        }

        [Test]
        public void PlanAdd_Buy_Equipment_IsDirectOfOne()
        {
            OpenBuy();
            var move = _shop.PlanAdd(1, false);
            Assert.AreEqual(ShopMoveKind.Direct, move.Kind);
            Assert.AreEqual(1, move.Initial);
        }

        [Test]
        public void PlanAdd_Buy_WholeStackIsIgnored_OnTheBuyList()
        {
            OpenBuy();
            Assert.AreEqual(ShopMoveKind.Ask, _shop.PlanAdd(0, true).Kind);
        }

        [Test]
        public void PlanAdd_Buy_WithoutZenyForOne_IsNone()
        {
            _rig.Session.Status.Zeny = 10;
            OpenBuy();
            Assert.AreEqual(ShopMoveKind.None, _shop.PlanAdd(0, false).Kind);
            Assert.AreEqual(ShopMoveKind.None, _shop.PlanAdd(1, false).Kind);
        }

        [Test]
        public void PlanAdd_Buy_AtTheLimitOf30000_IsNone()
        {
            _rig.Session.Status.Zeny = long.MaxValue / 4;
            OpenBuy();
            Assert.IsTrue(_shop.Add(0, ShopCart.MaxAmount));
            Assert.AreEqual(ShopMoveKind.None, _shop.PlanAdd(0, false).Kind);
        }

        [Test]
        public void PlanAdd_OutOfRange_IsNone()
        {
            OpenBuy();
            Assert.AreEqual(ShopMoveKind.None, _shop.PlanAdd(-1, false).Kind);
            Assert.AreEqual(ShopMoveKind.None, _shop.PlanAdd(3, false).Kind);
        }

        [Test]
        public void Add_Buy_AccumulatesAndTotalsWithTheFinalPrice()
        {
            OpenBuy();
            int version = _shop.Version;
            Assert.IsTrue(_shop.Add(0, 10));
            Assert.IsTrue(_shop.Add(0, 5));
            Assert.AreEqual(1, _shop.Cart.Count);
            Assert.AreEqual(15, _shop.Cart[0].Amount);
            Assert.AreEqual(15 * 46, _shop.Cart.Total, "FR-6: o final, não o da lista");
            Assert.Greater(_shop.Version, version);
        }

        [Test]
        public void Add_Buy_NeverGoesOverTheZeny()
        {
            _rig.Session.Status.Zeny = 100;
            OpenBuy();
            Assert.IsTrue(_shop.Add(0, 5));
            Assert.AreEqual(2, _shop.Cart[0].Amount);
            Assert.AreEqual(92, _shop.Cart.Total);
            Assert.IsFalse(_shop.Add(0, 1));
            Assert.IsFalse(_shop.Add(1, 1), "a faca não cabe nos 8z que sobram");
        }

        [Test]
        public void Add_Buy_ClampsAt30000()
        {
            _rig.Session.Status.Zeny = long.MaxValue / 4;
            OpenBuy();
            Assert.IsTrue(_shop.Add(0, 40000));
            Assert.AreEqual(ShopCart.MaxAmount, _shop.Cart[0].Amount);
        }

        [Test]
        public void Add_Buy_EquipmentAccumulatesInOneLine()
        {
            OpenBuy();
            Assert.IsTrue(_shop.Add(1, 1));
            Assert.IsTrue(_shop.Add(1, 1));
            Assert.AreEqual(1, _shop.Cart.Count);
            Assert.AreEqual(2, _shop.Cart[0].Amount);
        }

        // ---- venda: PlanAdd e Add (FR-4, FR-5) ----

        [Test]
        public void PlanAdd_Sell_StackAsks_WithAllAsMaxAndInitial()
        {
            OpenSell();
            var move = _shop.PlanAdd(0, false);
            Assert.AreEqual(ShopMoveKind.Ask, move.Kind);
            Assert.AreEqual(20, move.Max);
            Assert.AreEqual(20, move.Initial);
        }

        [Test]
        public void PlanAdd_Sell_WholeStack_IsDirectOfAll()
        {
            OpenSell();
            var move = _shop.PlanAdd(1, true);
            Assert.AreEqual(ShopMoveKind.Direct, move.Kind);
            Assert.AreEqual(100, move.Initial);
        }

        [Test]
        public void PlanAdd_Sell_EquipmentIsDirectOfOne_WithOrWithoutWholeStack()
        {
            OpenSell();
            var knife = _shop.SellOffers.Select((o, i) => (o, i)).First(x => x.o.Index == 5).i;
            foreach (bool whole in new[] { false, true })
            {
                var move = _shop.PlanAdd(knife, whole);
                Assert.AreEqual(ShopMoveKind.Direct, move.Kind);
                Assert.AreEqual(1, move.Initial);
            }
        }

        [Test]
        public void PlanAdd_Sell_AvailableIsInventoryMinusTheCart()
        {
            OpenSell();
            Assert.IsTrue(_shop.Add(0, 5));
            var move = _shop.PlanAdd(0, false);
            Assert.AreEqual((ShopMoveKind.Ask, 15, 15), (move.Kind, move.Max, move.Initial));

            Assert.IsTrue(_shop.Add(0, 15));
            Assert.AreEqual(ShopMoveKind.None, _shop.PlanAdd(0, false).Kind, "nada mais para vender");
            Assert.IsFalse(_shop.Add(0, 1));
        }

        [Test]
        public void PlanAdd_Sell_LastUnit_IsDirect()
        {
            OpenSell();
            _shop.Add(0, 19);
            var move = _shop.PlanAdd(0, false);
            Assert.AreEqual((ShopMoveKind.Direct, 1), (move.Kind, move.Initial));
        }

        [Test]
        public void Add_Sell_ClampsToTheInventory_AndTotalsWithTheFinalPrice()
        {
            OpenSell();
            Assert.IsTrue(_shop.Add(0, 500));
            Assert.AreEqual(20, _shop.Cart[0].Amount);
            Assert.AreEqual(20 * 30, _shop.Cart.Total);
        }

        [Test]
        public void Sell_DoesNotLookAtTheZeny()
        {
            _rig.Session.Status.Zeny = 0;
            OpenSell();
            Assert.AreEqual(ShopMoveKind.Ask, _shop.PlanAdd(0, false).Kind);
        }

        [Test]
        public void PlanAdd_Sell_ItemNoLongerSellable_IsNone()
        {
            OpenSell();
            // O item some do inventário com a loja aberta (o pacote de remoção do servidor): a linha não vale mais.
            _rig.Client.Deliver(new ITEM_DELETE(Hex(Le16(0) + Le16(5) + Le16(1))));
            var knife = _shop.SellOffers.Select((o, i) => (o, i)).First(x => x.o.Index == 5).i;
            Assert.AreEqual(ShopMoveKind.None, _shop.PlanAdd(knife, false).Kind);
        }

        // ---- devolver (D7) ----

        [Test]
        public void PlanRemove_Buy_Stackable_Asks_WithTheLineAmount()
        {
            OpenBuy();
            _shop.Add(0, 10);
            var move = _shop.PlanRemove(0, false);
            Assert.AreEqual((ShopMoveKind.Ask, 10, 10), (move.Kind, move.Max, move.Initial));
        }

        [Test]
        public void PlanRemove_OneUnit_IsDirect()
        {
            OpenBuy();
            _shop.Add(0, 1);
            var move = _shop.PlanRemove(0, false);
            Assert.AreEqual((ShopMoveKind.Direct, 1), (move.Kind, move.Initial));
        }

        [Test]
        public void PlanRemove_Equipment_GoesOneByOne()
        {
            OpenBuy();
            _shop.Add(1, 3);
            var move = _shop.PlanRemove(0, false);
            Assert.AreEqual((ShopMoveKind.Direct, 1), (move.Kind, move.Initial));
            Assert.IsTrue(_shop.Remove(0, 1));
            Assert.AreEqual(2, _shop.Cart[0].Amount);
        }

        [Test]
        public void PlanRemove_Sell_WholeStack_IsDirectOfAll_AndWithoutItAsks()
        {
            OpenSell();
            _shop.Add(0, 8);
            var whole = _shop.PlanRemove(0, true);
            Assert.AreEqual((ShopMoveKind.Direct, 8), (whole.Kind, whole.Initial));
            var ask = _shop.PlanRemove(0, false);
            Assert.AreEqual((ShopMoveKind.Ask, 8, 8), (ask.Kind, ask.Max, ask.Initial));
        }

        [Test]
        public void PlanRemove_OutOfRange_IsNone()
        {
            OpenBuy();
            Assert.AreEqual(ShopMoveKind.None, _shop.PlanRemove(0, false).Kind);
            Assert.IsFalse(_shop.Remove(0, 1));
        }

        [Test]
        public void Remove_PartAndAll_UpdatesTheTotalAndDropsTheEmptyLine()
        {
            OpenBuy();
            _shop.Add(0, 10);
            Assert.IsTrue(_shop.Remove(0, 4));
            Assert.AreEqual(6, _shop.Cart[0].Amount);
            Assert.AreEqual(6 * 46, _shop.Cart.Total);
            Assert.IsTrue(_shop.Remove(0, 6));
            Assert.AreEqual(0, _shop.Cart.Count);
            Assert.AreEqual(0, _shop.Cart.Total);
        }

        // ---- confirmar (FR-8) ----

        [Test]
        public void Confirm_Buy_SendsOneEntryPerStackableLine_AndOnePerEquipmentUnit()
        {
            _rig.Session.Status.Zeny = 100_000; // 10 poções, 3 facas e 200 flechas custam 2.760z: o zeny de SetUp (1000) cortaria as flechas (FR-7)
            OpenBuy();
            _shop.Add(0, 10);
            _shop.Add(1, 3);
            _shop.Add(2, 200);
            Assert.IsTrue(_shop.Confirm());
            AssertOnlySent(BuyBytes((10, Potion), (1, Knife), (1, Knife), (1, Knife), (200, Arrow)));
            Assert.AreEqual(ShopStage.Waiting, _shop.Stage);
            Assert.IsFalse(_shop.Selling, "ainda é compra");
            Assert.IsTrue(Own.Locked, "a trava segue até o resultado");
        }

        [Test]
        public void Confirm_Sell_SendsOneEntryPerIndex()
        {
            OpenSell();
            _shop.Add(0, 7);
            _shop.Add(1, 100);
            var knife = _shop.SellOffers.Select((o, i) => (o, i)).First(x => x.o.Index == 5).i;
            _shop.Add(knife, 1);
            Assert.IsTrue(_shop.Confirm());
            AssertOnlySent(SellBytes((2, 7), (3, 100), (5, 1)));
            Assert.AreEqual(ShopStage.Waiting, _shop.Stage);
            Assert.IsTrue(_shop.Selling, "Waiting vindo de venda");
        }

        [Test]
        public void Confirm_EmptyCart_SendsNothing()
        {
            OpenBuy();
            Assert.IsFalse(_shop.Confirm());
            Assert.AreEqual(0, SentCount);
            Assert.AreEqual(ShopStage.Buying, _shop.Stage);
        }

        [Test]
        public void Confirm_OutsideAList_SendsNothing()
        {
            Assert.IsFalse(_shop.Confirm());
            Select();
            Assert.IsFalse(_shop.Confirm());
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void Confirm_Twice_SendsOnce()
        {
            OpenBuy();
            _shop.Add(0, 1);
            Assert.IsTrue(_shop.Confirm());
            Assert.IsFalse(_shop.Confirm());
            Assert.AreEqual(1, SentCount);
        }

        [Test]
        public void Confirm_SendFails_KeepsTheCart()
        {
            OpenBuy();
            _shop.Add(0, 2);
            _rig.Client.AcceptSends = false;
            Assert.IsFalse(_shop.Confirm());
            Assert.AreEqual(ShopStage.Buying, _shop.Stage);
            Assert.AreEqual(1, _shop.Cart.Count);
        }

        [Test]
        public void Confirm_NotInGame_SendsNothing()
        {
            _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            _rig.Client.ClearRecords();
            OpenBuy();
            _shop.Add(0, 1);
            Assert.IsFalse(_shop.Confirm());
            Assert.AreEqual(0, SentCount);
            Assert.AreEqual(ShopStage.Buying, _shop.Stage);
        }

        // ---- resultado (FR-8) ----

        [Test]
        public void BuyResult_Success_Closes_AndWritesMessage54()
        {
            OpenBuy();
            _shop.Add(0, 1);
            _shop.Confirm();
            int changes = 0;
            _shop.Changed += () => changes++;
            BuyResult(0);
            AssertClosed();
            Assert.Greater(changes, 0);
            CollectionAssert.AreEqual(new[] { "Notice:m54" }, Lines);
        }

        [Test]
        public void SellResult_Success_Closes_AndWritesMessage54()
        {
            OpenSell();
            _shop.Add(0, 1);
            _shop.Confirm();
            SellResult(0);
            AssertClosed();
            CollectionAssert.AreEqual(new[] { "Notice:m54" }, Lines);
        }

        [TestCase((byte)1, 55)]
        [TestCase((byte)2, 56)]
        [TestCase((byte)3, 221)]
        [TestCase((byte)9, 3568)]
        [TestCase((byte)7, 57)]
        public void BuyResult_Failure_Closes_AndWritesTheErrorLine(byte result, int id)
        {
            OpenBuy();
            _shop.Add(0, 1);
            _shop.Confirm();
            BuyResult(result);
            AssertClosed();
            CollectionAssert.AreEqual(new[] { $"Error:m{id}" }, Lines);
        }

        [TestCase((byte)1)]
        [TestCase((byte)5)]
        public void SellResult_Failure_Closes_AndWritesMessage57(byte result)
        {
            OpenSell();
            _shop.Add(0, 1);
            _shop.Confirm();
            SellResult(result);
            AssertClosed();
            CollectionAssert.AreEqual(new[] { "Error:m57" }, Lines);
        }

        [Test]
        public void Result_WithTheShopClosed_StillWrites()
        {
            BuyResult(2);
            SellResult(0);
            AssertClosed();
            CollectionAssert.AreEqual(new[] { "Error:m56", "Notice:m54" }, Lines);
        }

        [Test]
        public void Result_ChangesNeitherInventoryNorZeny()
        {
            FillInventory();
            OpenBuy();
            _shop.Add(0, 2);
            _shop.Confirm();
            int version = _rig.Session.Inventory.Version;
            BuyResult(0);
            Assert.AreEqual(version, _rig.Session.Inventory.Version);
            Assert.AreEqual(1000, _rig.Session.Status.Zeny);
        }

        // ---- cancelar e fechar (FR-9) ----

        [Test]
        public void Cancel_FromTheChoice_SendsNothing_AndUnlocks()
        {
            Select();
            _shop.Cancel();
            Assert.AreEqual(0, SentCount);
            AssertClosed();
        }

        [Test, Ignore("pending T7.2")]
        public void Cancel_WithACart_SendsNothing_EmptiesItAndUnlocks()
        {
            OpenBuy();
            _shop.Add(0, 5);
            int changes = 0;
            _shop.Changed += () => changes++;
            _shop.Cancel();
            AssertOnlySent(BuyBytes()); // FR-9: só a lista vazia (C8 00 04 00), nunca o carrinho
            AssertClosed();
            Assert.Greater(changes, 0);
            CollectionAssert.IsEmpty(Lines, "cancelar não escreve no chat");
        }

        [Test]
        public void Cancel_WhileWaiting_IsIgnored()
        {
            OpenBuy();
            _shop.Add(0, 1);
            _shop.Confirm();
            _rig.Client.ClearRecords();
            _shop.Cancel();
            Assert.AreEqual(ShopStage.Waiting, _shop.Stage);
            Assert.IsTrue(Own.Locked);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void Cancel_Closed_DoesNothing()
        {
            int changes = 0;
            _shop.Changed += () => changes++;
            _shop.Cancel();
            Assert.AreEqual(0, changes);
            AssertClosed();
        }

        // ---- emenda FR-9: cancelar envia a lista vazia e descarta o resultado da resposta (PLAN-0029 4.2, D13; T7.1) ----

        [Test, Ignore("pending T7.2")]
        public void Cancel_Buying_SendsTheEmptyBuyList_AndUnlocks()
        {
            OpenBuy();
            _shop.Cancel();
            AssertOnlySent("C8000400");
            AssertClosed();
        }

        [Test, Ignore("pending T7.2")]
        public void Cancel_Selling_SendsTheEmptySellList_AndUnlocks()
        {
            OpenSell();
            _shop.Cancel();
            AssertOnlySent("C9000400");
            AssertClosed();
        }

        [TestCase(false, (byte)0)]
        [TestCase(false, (byte)2)]
        [TestCase(true, (byte)0)]
        [TestCase(true, (byte)1)]
        [Ignore("pending T7.2")]
        public void CancelResult_WritesNothing_AndDoesNotCloseAReopenedShop(bool selling, byte result)
        {
            Open(selling);
            _shop.Cancel();
            Open(selling); // reaberta antes de a resposta do cancelamento chegar
            Result(selling, result);
            CollectionAssert.IsEmpty(Lines, "o resultado do cancelamento não escreve");
            Assert.AreEqual(selling ? ShopStage.Selling : ShopStage.Buying, _shop.Stage, "nem fecha a loja reaberta");
            Assert.IsTrue(Own.Locked);
        }

        [Test, Ignore("pending T7.2")]
        public void CancelReopenConfirm_OnlyTheRealResultWritesAndCloses()
        {
            OpenBuy();
            _shop.Cancel();
            OpenBuy();
            BuyResult(0); // o do cancelamento
            Assert.AreEqual(ShopStage.Buying, _shop.Stage);
            _shop.Add(0, 1);
            Assert.IsTrue(_shop.Confirm());
            BuyResult(0); // o da compra
            AssertClosed();
            CollectionAssert.AreEqual(new[] { "Notice:m54" }, Lines);
        }

        [Test, Ignore("pending T7.2")]
        public void CancelReopenViaTheChoice_ThenSellAndConfirm_OnlyTheRealResultWrites()
        {
            OpenSell();
            _shop.Cancel();
            Select();
            Assert.AreEqual(ShopStage.Choosing, _shop.Stage);
            OpenSell();
            SellResult(0); // o do cancelamento
            Assert.AreEqual(ShopStage.Selling, _shop.Stage);
            _shop.Add(0, 1);
            Assert.IsTrue(_shop.Confirm());
            SellResult(5);
            AssertClosed();
            CollectionAssert.AreEqual(new[] { "Error:m57" }, Lines);
        }

        [Test, Ignore("pending T7.2")]
        public void BuyAfterCancel_Works()
        {
            OpenBuy();
            _shop.Cancel();
            BuyResult(0);
            _rig.Client.ClearRecords();
            OpenBuy();
            _shop.Add(0, 2);
            Assert.IsTrue(_shop.Confirm());
            AssertOnlySent(BuyBytes((2, Potion)));
            Assert.AreEqual(ShopStage.Waiting, _shop.Stage);
        }

        [Test, Ignore("pending T7.2")]
        public void BuyDiscard_DoesNotConsumeASellResult()
        {
            OpenBuy();
            _shop.Cancel();
            SellResult(0); // de outra venda: escreve
            CollectionAssert.AreEqual(new[] { "Notice:m54" }, Lines);
            BuyResult(0); // o do cancelamento da compra: descartado
            Assert.AreEqual(1, Lines.Length);
        }

        [Test, Ignore("pending T7.2")]
        public void SellDiscard_DoesNotConsumeABuyResult()
        {
            OpenSell();
            _shop.Cancel();
            BuyResult(2);
            CollectionAssert.AreEqual(new[] { "Error:m56" }, Lines);
            SellResult(0);
            Assert.AreEqual(1, Lines.Length);
        }

        [Test, Ignore("pending T7.2")]
        public void MapChange_ZeroesTheDiscards()
        {
            OpenBuy();
            OpenSell();
            _shop.Cancel();
            _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            _rig.Session.BeginMap(_rig.Grid);
            _rig.Flow.MapLoaded();
            if (!_wired) _shop.Close();
            SellResult(0);
            CollectionAssert.AreEqual(new[] { "Notice:m54" }, Lines, "o resultado seguinte escreve");
        }

        [Test, Ignore("pending T7.2")]
        public void OwnDeath_ZeroesTheDiscards()
        {
            OpenBuy();
            _shop.Cancel();
            OpenBuy();
            Die(OwnId);
            if (!_wired) _shop.Close();
            BuyResult(0);
            CollectionAssert.AreEqual(new[] { "Notice:m54" }, Lines);
        }

        [Test, Ignore("pending T7.2")]
        public void Reset_ZeroesTheDiscards()
        {
            OpenBuy();
            _shop.Cancel();
            _shop.Reset();
            BuyResult(0);
            CollectionAssert.AreEqual(new[] { "Notice:m54" }, Lines);
        }

        // Sem Ignore: já valem hoje (nada é enviado nem descartado) e devem seguir valendo depois da T7.2.

        [Test]
        public void Cancel_NotInGame_ClosesWithoutSending_AndCountsNoDiscard()
        {
            _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            _rig.Client.ClearRecords();
            OpenBuy();
            _shop.Cancel();
            Assert.AreEqual(0, SentCount);
            AssertClosed();
            BuyResult(0);
            CollectionAssert.AreEqual(new[] { "Notice:m54" }, Lines, "sem descarte, o resultado seguinte escreve");
        }

        [Test]
        public void Cancel_SendRefused_ClosesWithoutSending_AndCountsNoDiscard()
        {
            OpenBuy();
            _rig.Client.AcceptSends = false;
            _shop.Cancel();
            AssertClosed();
            _rig.Client.AcceptSends = true;
            Assert.AreEqual(0, SentCount);
            BuyResult(0);
            CollectionAssert.AreEqual(new[] { "Notice:m54" }, Lines, "sem descarte, o resultado seguinte escreve");
        }

        void Open(bool selling)
        {
            if (selling) OpenSell(); else OpenBuy();
        }

        void Result(bool selling, byte result)
        {
            if (selling) SellResult(result); else BuyResult(result);
        }

        [Test]
        public void Close_EndsWaiting_WithoutSending()
        {
            OpenBuy();
            _shop.Add(0, 1);
            _shop.Confirm();
            _rig.Client.ClearRecords();
            _shop.Close();
            AssertClosed();
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void Reset_ClosesWithoutSending()
        {
            OpenSell();
            _shop.Add(0, 1);
            _shop.Reset();
            AssertClosed();
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void MapChange_ClosesTheShop_WithoutSending()
        {
            OpenBuy();
            _shop.Add(0, 1);
            _rig.Client.ClearRecords();
            _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            _rig.Session.BeginMap(_rig.Grid);
            _rig.Flow.MapLoaded();
            if (!_wired) _shop.Close(); // a ligação do WorldSession é a T2.8
            AssertClosed();
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.NPC_BUY_REQUEST));
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.NPC_SHOP_CHOICE));
        }

        [Test]
        public void OwnDeath_ClosesTheShop_WithoutSending()
        {
            OpenBuy();
            _rig.Client.ClearRecords();
            Die(OwnId);
            if (!_wired) _shop.Close(); // a ligação do WorldSession é a T2.8
            AssertClosed();
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void OtherUnitDeath_KeepsTheShop()
        {
            OpenBuy();
            _rig.Client.Deliver(Stand(0x06000456, 151, 200));
            Die(0x06000456);
            Assert.AreEqual(ShopStage.Buying, _shop.Stage);
            Assert.IsTrue(Own.Locked);
        }

        // ---- trava (FR-10) ----

        [Test, Ignore("pending T7.2")]
        public void OpenShop_RefusesWalkAndTalk()
        {
            OpenBuy();
            Assert.AreEqual(WalkRequestResult.Locked, Own.RequestWalk(155, 200));
            Assert.IsFalse(_rig.Session.NpcDialog.Talk(NpcId));
            Assert.AreEqual(0, SentCount);

            _shop.Cancel();
            AssertOnlySent(BuyBytes()); // FR-9: o cancelamento envia a lista vazia, antes do andar
            Assert.AreEqual(WalkRequestResult.Sent, Own.RequestWalk(155, 200));
        }

        [Test]
        public void Lock_StaysFromTheChoiceToTheResult()
        {
            Select();
            Assert.IsTrue(Own.Locked);
            OpenBuy();
            Assert.IsTrue(Own.Locked);
            _shop.Add(0, 1);
            _shop.Confirm();
            Assert.IsTrue(Own.Locked);
            BuyResult(0);
            Assert.IsFalse(Own.Locked);
        }

        // ---- diálogo ----

        [Test]
        public void Select_ClosesTheOpenDialog_AndTheShopKeepsTheLock()
        {
            _rig.Client.Deliver(new NPC_DIALOG_TEXT(Hex(Le(NpcId) + "4F6C" + "00")));
            Assert.IsTrue(_rig.Session.NpcDialog.IsOpen);
            Select();
            Assert.IsFalse(_rig.Session.NpcDialog.IsOpen);
            Assert.AreEqual(ShopStage.Choosing, _shop.Stage);
            Assert.IsTrue(Own.Locked, "a trava da loja segue depois de a conversa fechar");
        }

        // ---- versão ----

        [Test]
        public void Version_RisesWithStateOffersAndCart()
        {
            int v0 = _shop.Version;
            Select();
            int v1 = _shop.Version;
            Assert.Greater(v1, v0);
            OpenBuy();
            int v2 = _shop.Version;
            Assert.Greater(v2, v1);
            _shop.Add(0, 1);
            int v3 = _shop.Version;
            Assert.Greater(v3, v2);
            _shop.Remove(0, 1);
            Assert.Greater(_shop.Version, v3);
        }
    }
}
