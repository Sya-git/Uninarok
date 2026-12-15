using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0026 FR-4 a FR-7, FR-10, FR-11, FR-13, FR-15, FR-16 (PLAN-0026 4.2, 4.11, 6): o inventário próprio pela conexão
    // simulada, sem cena. Escritos antes do código (T2.1).
    public class OwnInventoryTests
    {
        const uint Potion = 501, Arrow = 1750, Card = 4001, Knife = 1201, Armor = 2301, Sword = 1101, Magnifier = 611;
        const uint Hand = 0x0002, Body = 0x0010, Ammo = 0x8000;
        const byte Healing = 0, Usable = 2, ArmorType = 4, WeaponType = 5, CardType = 6, AmmoType = 10;
        const int Identified = 1, NormalFavorite = 2, Damaged = 2, EquipFavorite = 4;
        const int Identify = 40; // MC_IDENTIFY

        Rig _rig;
        readonly List<string> _warnings = new List<string>();
        readonly List<string> _logs = new List<string>();

        OwnInventory Inventory => _rig.Session.Inventory;
        uint Own => _rig.Flow.Context.AccountId;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character(null));
            _warnings.Clear();
            _logs.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count);
            _rig.Dispose();
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning) _warnings.Add(message);
            if (type == LogType.Log) _logs.Add(message);
        }

        // ---- pacotes (a carga, sem o id) ----

        static string Cards(uint card0) => Le(card0) + Le(0) + Le(0) + Le(0);

        internal static string Normal(int index, uint id, byte type, int amount, uint location = 0, int flags = Identified, uint card0 = 0) =>
            Le16(index) + Le(id) + $"{type:X2}" + Le16(amount) + Le(location) + Cards(card0) + Le(0) + $"{flags:X2}";

        internal static string Equip(int index, uint id, byte type, uint location, uint wornAt = 0, int flags = Identified, int refine = 0, uint card0 = 0) =>
            Le16(index) + Le(id) + $"{type:X2}" + Le(location) + Le(wornAt) + Cards(card0) + new string('0', 68) + $"{refine:X2}" + "00" + $"{flags:X2}";

        void Begin(int invType = 0) => _rig.Client.Deliver(new INVENTORY_START(Hex($"{invType:X2}" + "00")));
        void End(int invType = 0) => _rig.Client.Deliver(new INVENTORY_END(Hex($"{invType:X2}" + "00")));
        void ListNormal(int invType, params string[] records) => _rig.Client.Deliver(new INVENTORY_LIST_NORMAL(Hex($"{invType:X2}" + string.Concat(records))));
        void ListEquip(int invType, params string[] records) => _rig.Client.Deliver(new INVENTORY_LIST_EQUIP(Hex($"{invType:X2}" + string.Concat(records))));

        // O inventário dos testes: 2 poções, 3 flechas, 4 carta, 5 e 10 facas, 6 armadura vestida, 7 espada não identificada,
        // 8 armadura danificada, 9 lupas.
        void Fill()
        {
            Begin();
            ListNormal(0, Normal(2, Potion, Healing, 20), Normal(3, Arrow, AmmoType, 100, Ammo), Normal(4, Card, CardType, 1),
                Normal(9, Magnifier, Usable, 2));
            ListEquip(0, Equip(5, Knife, WeaponType, Hand), Equip(6, Armor, ArmorType, Body, Body), Equip(7, Sword, WeaponType, Hand, flags: 0),
                Equip(8, Armor, ArmorType, Body, flags: Identified | Damaged), Equip(10, Knife, WeaponType, Hand));
            End();
            _rig.Client.ClearRecords();
        }

        void Pickup(int index, uint id, int amount, byte type = Healing, byte result = 0, uint location = 0) =>
            _rig.Client.Deliver(new ITEM_PICKUP_ACK(Hex(Le16(index) + Le16(amount) + Le(id) + "01" + "00" + Cards(0) + Le(location) + $"{type:X2}" +
                                                        $"{result:X2}" + new string('0', 62) + "00" + "0000" + "00" + "00")));

        void DropAck(int index, int amount) => _rig.Client.Deliver(new DROP_ITEM_ACK(Hex(Le16(index) + Le16(amount))));
        void Delete(int index, int amount) => _rig.Client.Deliver(new ITEM_DELETE(Hex(Le16(0) + Le16(index) + Le16(amount))));

        void UseAck(int index, uint id, uint account, int amount, int result) =>
            _rig.Client.Deliver(new USE_ITEM_ACK(Hex(Le16(index) + Le(id) + Le(account) + Le16(amount) + $"{result:X2}")));

        void EquipAck(int index, uint location, int result) =>
            _rig.Client.Deliver(new EQUIP_ITEM_ACK(Hex(Le16(index) + Le(location) + Le16(0) + $"{result:X2}")));

        void UnequipAck(int index, uint location, int result) =>
            _rig.Client.Deliver(new UNEQUIP_ITEM_ACK(Hex(Le16(index) + Le(location) + $"{result:X2}")));

        void FavoriteAck(int index, int type) => _rig.Client.Deliver(new ITEM_FAVORITE_ACK(Hex(Le16(index) + $"{type:X2}")));
        void IdentifyAck(int index, int result) => _rig.Client.Deliver(new IDENTIFY_ACK(Hex(Le16(index) + $"{result:X2}")));

        void ItemSkill(int skill, int level) =>
            _rig.Client.Deliver(new ITEM_SKILL(Hex(Le16(skill) + Le(4) + Le16(level) + Le16(0) + Le16(0) + new string('0', 48) + "00")));

        void IdentifyListPacket(params int[] indices)
        {
            string payload = "";
            foreach (int i in indices) payload += Le16(i);
            _rig.Client.Deliver(new IDENTIFY_LIST(Hex(payload)));
        }

        InventoryItem Item(ushort index)
        {
            Assert.IsTrue(Inventory.TryGet(index, out var item), $"sem item no índice {index}");
            return item;
        }

        void AssertSent(params byte[][] expected)
        {
            var sent = _rig.Client.Sent;
            Assert.AreEqual(expected.Length, sent.Count, "pacotes enviados");
            for (int i = 0; i < expected.Length; i++) CollectionAssert.AreEqual(expected[i], sent[i].Bytes);
        }

        byte[] UseBytes(int index) => Hex("3904" + Le16(index) + Le(Own));
        static byte[] EquipBytes(int index, uint location) => Hex("9809" + Le16(index) + Le(location));
        static byte[] DropBytes(int index, int amount) => Hex("6303" + Le16(index) + Le16(amount));
        static byte[] FavoriteBytes(int index, int type) => Hex("0709" + Le16(index) + $"{type:X2}");
        static byte[] IdentifyBytes(int index) => Hex("350A" + Le16(index));
        static byte[] SelectBytes(int index) => Hex("7801" + Le16(index));

        void Disconnect() => _rig.Client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "bye"));
        void ChangeMap() => _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));

        // ---- tipos de item (T2.2) ----

        [TestCase((byte)0, InventoryTab.Item)]
        [TestCase((byte)2, InventoryTab.Item)]
        [TestCase((byte)11, InventoryTab.Item)]
        [TestCase((byte)12, InventoryTab.Item)]
        [TestCase((byte)18, InventoryTab.Item)]
        [TestCase((byte)4, InventoryTab.Equip)]
        [TestCase((byte)5, InventoryTab.Equip)]
        [TestCase((byte)1, InventoryTab.Etc)]
        [TestCase((byte)3, InventoryTab.Etc)]
        [TestCase((byte)6, InventoryTab.Etc)]
        [TestCase((byte)10, InventoryTab.Etc)]
        [TestCase((byte)7, InventoryTab.Etc)]
        [TestCase((byte)200, InventoryTab.Etc)]
        public void Tab_FollowsTheWireType_AndFavoriteGoesToFav(byte type, InventoryTab tab)
        {
            Assert.AreEqual(tab, new InventoryItem(2, 1, type, 1).Tab);
            Assert.AreEqual(InventoryTab.Fav, new InventoryItem(2, 1, type, 1, favorite: true).Tab);
        }

        [TestCase((byte)0, true, false)]
        [TestCase((byte)2, true, false)]
        [TestCase((byte)11, true, false)]
        [TestCase((byte)12, true, false)]
        [TestCase((byte)18, true, false)]
        [TestCase((byte)4, false, true)]
        [TestCase((byte)5, false, true)]
        [TestCase((byte)10, false, true)]
        [TestCase((byte)3, false, false)]
        [TestCase((byte)6, false, false)]
        public void UsableAndEquippable_FollowTheWireType(byte type, bool usable, bool equippable)
        {
            var item = new InventoryItem(2, 1, type, 1);
            Assert.AreEqual((usable, equippable), (item.Usable, item.Equippable));
        }

        [Test]
        public void Listed_HidesWornItems_ExceptAmmunition()
        {
            Assert.IsTrue(new InventoryItem(2, Knife, WeaponType, 1, location: Hand).Listed);
            Assert.IsFalse(new InventoryItem(2, Knife, WeaponType, 1, location: Hand, wornAt: Hand).Listed);
            Assert.IsFalse(new InventoryItem(2, Armor, ArmorType, 1, favorite: true, location: Body, wornAt: Body).Listed);
            Assert.IsTrue(new InventoryItem(2, Arrow, AmmoType, 100, location: Ammo, wornAt: Ammo).Listed);
        }

        [Test]
        public void Entries_AreKeptByIndex_AndCountedByItem()
        {
            Inventory.Store(new InventoryItem(2, Knife, WeaponType, 1));
            Inventory.Store(new InventoryItem(201, Knife, WeaponType, 1, location: Hand, wornAt: Hand));
            Inventory.Store(new InventoryItem(3, Potion, Healing, 20));

            Assert.AreEqual(3, Inventory.Count);
            Assert.AreEqual(2, Inventory.CountOf(Knife), "vestido conta (FR-19)");
            Assert.AreEqual(20, Inventory.CountOf(Potion));
            Assert.AreEqual(0, Inventory.CountOf(Card));
            Assert.AreEqual((Potion, 20), (Item(3).ItemId, (int)Item(3).Amount));
            Assert.AreEqual(201, Item(201).Index);
            Assert.IsFalse(Inventory.TryGet(4, out _));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(202)]
        [TestCase(0xFFFF)]
        public void Index_OutOfRange_IsIgnored_WithOneWarning(int index)
        {
            Inventory.Store(new InventoryItem((ushort)index, Potion, Healing, 1));

            Assert.AreEqual(1, _warnings.Count);
            Assert.AreEqual(0, Inventory.Count);
            Assert.IsFalse(Inventory.TryGet((ushort)index, out _));
        }

        // ---- estado pelos eventos do servidor (T2.3) ----

        [Test]
        public void List_BetweenStartAndEnd_RaisesTheVersionOnce()
        {
            int version = Inventory.Version;
            Begin();
            ListNormal(0, Normal(2, Potion, Healing, 20), Normal(3, Arrow, AmmoType, 100, Ammo, Identified | NormalFavorite));
            ListEquip(0, Equip(5, Knife, WeaponType, Hand, Hand, Identified | Damaged | EquipFavorite, 7, 4001));
            Assert.AreEqual(version, Inventory.Version, "sem estado parcial na tela");
            End();

            Assert.AreEqual(version + 1, Inventory.Version);
            Assert.AreEqual(3, Inventory.Count);
            var potion = Item(2);
            Assert.AreEqual((Potion, Healing, 20, true, false), (potion.ItemId, potion.Type, (int)potion.Amount, potion.Identified, potion.Favorite));
            var arrow = Item(3);
            Assert.AreEqual((Ammo, true), (arrow.Location, arrow.Favorite));
            var knife = Item(5);
            Assert.AreEqual((1, Hand, Hand, 7), ((int)knife.Amount, knife.Location, knife.WornAt, (int)knife.Refine));
            Assert.AreEqual((true, true, true, 4001u), (knife.Identified, knife.Damaged, knife.Favorite, knife.Cards.Card0));
        }

        [Test]
        public void List_SentAgain_ReplacesTheOldOne()
        {
            Fill();
            Begin();
            ListNormal(0, Normal(2, Potion, Healing, 3));
            End();

            Assert.AreEqual(1, Inventory.Count);
            Assert.AreEqual(3, Item(2).Amount);
        }

        [Test]
        public void List_OutsideListMode_RaisesTheVersion()
        {
            int version = Inventory.Version;
            ListNormal(0, Normal(2, Potion, Healing, 20));

            Assert.Greater(Inventory.Version, version);
            Assert.AreEqual(20, Item(2).Amount);
        }

        [Test]
        public void List_OfTheCart_IsIgnored()
        {
            Fill();
            int version = Inventory.Version;

            Begin(1);
            ListNormal(1, Normal(2, Card, CardType, 5));
            ListEquip(1, Equip(20, Knife, WeaponType, Hand));
            End(1);

            Assert.AreEqual(version, Inventory.Version);
            Assert.AreEqual(9, Inventory.Count);
            Assert.AreEqual(Potion, Item(2).ItemId);
        }

        [Test]
        public void Pickup_AddsAndSums_AndRaisesAdded_OnlyOnSuccess()
        {
            var added = new List<ushort>();
            Inventory.Added += added.Add;
            int version = Inventory.Version;

            Pickup(2, Potion, 3);
            Assert.Greater(Inventory.Version, version);
            Pickup(2, Potion, 4);
            Assert.AreEqual(7, Item(2).Amount);
            Pickup(5, Knife, 1, WeaponType, location: Hand);
            Assert.AreEqual((Knife, Hand), (Item(5).ItemId, Item(5).Location));
            CollectionAssert.AreEqual(new ushort[] { 2, 2, 5 }, added);

            version = Inventory.Version;
            Pickup(6, Potion, 1, result: 2);
            Assert.AreEqual(version, Inventory.Version, "a falha não muda nada");
            Assert.IsFalse(Inventory.TryGet(6, out _));
            Assert.AreEqual(3, added.Count);
        }

        [Test]
        public void Pickup_OfAnotherItem_ReplacesTheEntry()
        {
            Pickup(2, Potion, 3);
            Pickup(2, Card, 1, CardType);

            Assert.AreEqual((Card, 1), (Item(2).ItemId, (int)Item(2).Amount));
        }

        [Test]
        public void DropAndDelete_Subtract_AndRemoveAtZero()
        {
            Fill();
            int version = Inventory.Version;

            DropAck(2, 5);
            Assert.AreEqual(15, Item(2).Amount);
            Assert.Greater(Inventory.Version, version);
            Delete(2, 14);
            Assert.AreEqual(1, Item(2).Amount);
            Delete(2, 1);
            Assert.IsFalse(Inventory.TryGet(2, out _));
            DropAck(5, 1);
            Assert.IsFalse(Inventory.TryGet(5, out _));

            version = Inventory.Version;
            DropAck(3, 0); // recusa do drop
            DropAck(50, 1); // índice vazio
            Assert.AreEqual(version, Inventory.Version);
            Assert.AreEqual(100, Item(3).Amount);
        }

        [Test]
        public void UseAck_SetsTheRemainingAmount_OfTheOwnAccountOnly()
        {
            Fill();
            int version = Inventory.Version;

            UseAck(2, Potion, Own + 1, 1, 1);
            UseAck(2, Potion, Own, 0, 0); // recusa
            Assert.AreEqual(version, Inventory.Version);
            Assert.AreEqual(20, Item(2).Amount);

            UseAck(2, Potion, Own, 19, 1);
            Assert.AreEqual(19, Item(2).Amount);
            Assert.Greater(Inventory.Version, version);
            UseAck(2, Potion, Own, 0, 1);
            Assert.IsFalse(Inventory.TryGet(2, out _));
        }

        [Test]
        public void EquipAndUnequip_UpdateWornAt_OnSuccessOnly()
        {
            Fill();
            int version = Inventory.Version;

            EquipAck(5, Hand, 1);
            UnequipAck(6, Body, 1);
            Assert.AreEqual(version, Inventory.Version, "recusas não mudam nada");
            Assert.AreEqual((0u, Body), (Item(5).WornAt, Item(6).WornAt));

            EquipAck(5, Hand, 0);
            Assert.AreEqual(Hand, Item(5).WornAt);
            Assert.Greater(Inventory.Version, version);
            UnequipAck(6, Body, 0);
            Assert.AreEqual(0u, Item(6).WornAt);
        }

        [Test]
        public void FavoriteAck_SetsTheFlag()
        {
            Fill();
            int version = Inventory.Version;

            FavoriteAck(2, 0);
            Assert.IsTrue(Item(2).Favorite);
            Assert.Greater(Inventory.Version, version);
            FavoriteAck(2, 1);
            Assert.IsFalse(Item(2).Favorite);
        }

        [Test]
        public void ExpansionAndOverweight_SetLimitAndPercent_AlsoWhileLoading()
        {
            Assert.AreEqual((100, 0), (Inventory.Limit, Inventory.OverweightPercent));
            ChangeMap(); // H2: o cliente já está em LoadingMap

            _rig.Client.Deliver(new INVENTORY_EXPANSION_INFO(Hex(Le16(20))));
            _rig.Client.Deliver(new OVERWEIGHT_PERCENT_INFO(Hex(Le(70))));

            Assert.AreEqual((120, 70), (Inventory.Limit, Inventory.OverweightPercent));
        }

        [Test]
        public void Reset_OnLeavingTheGame_ForgetsEverything()
        {
            Fill();
            _rig.Client.Deliver(new INVENTORY_EXPANSION_INFO(Hex(Le16(20))));
            _rig.Client.Deliver(new OVERWEIGHT_PERCENT_INFO(Hex(Le(70))));
            int version = Inventory.Version;

            Disconnect();

            Assert.AreEqual((0, 100, 0), (Inventory.Count, Inventory.Limit, Inventory.OverweightPercent));
            Assert.IsFalse(Inventory.TryGet(2, out _));
            Assert.AreNotEqual(version, Inventory.Version);
        }

        [Test]
        public void MapChange_KeepsTheInventory()
        {
            Fill();

            ChangeMap();
            _rig.Session.BeginMap(_rig.Grid);
            _rig.Flow.MapLoaded();

            Assert.AreEqual(9, Inventory.Count);
            Assert.AreEqual(20, Item(2).Amount);
        }

        // ---- entradas hostis e bordas do estado (T2.3) ----

        [Test]
        public void Amounts_FromTheServer_NeitherOverflowNorUnderflow()
        {
            Pickup(2, Potion, 60000);
            Pickup(2, Potion, 60000);
            Assert.AreEqual(ushort.MaxValue, Item(2).Amount);

            Delete(2, ushort.MaxValue);
            Pickup(3, Potion, 1);
            DropAck(3, 500);
            Assert.AreEqual(0, Inventory.Count);
        }

        [Test]
        public void Pickup_OutOfRange_DoesNotRaiseAdded_NorTheVersion()
        {
            int added = 0;
            Inventory.Added += _ => added++;
            int version = Inventory.Version;

            Pickup(202, Potion, 1);

            Assert.AreEqual((0, version, 1), (added, Inventory.Version, _warnings.Count));
        }

        [Test]
        public void Pickup_OfMoreWornAmmunition_KeepsItWorn()
        {
            Fill();
            EquipAck(3, Ammo, 0);

            Pickup(3, Arrow, 5, AmmoType, location: Ammo);

            Assert.AreEqual((105, Ammo), ((int)Item(3).Amount, Item(3).WornAt));
        }

        [Test]
        public void CartEnd_InsideTheInventoryList_DoesNotEndIt()
        {
            int version = Inventory.Version;
            Begin();
            End(1);
            ListNormal(0, Normal(2, Potion, Healing, 20));
            Assert.AreEqual(version, Inventory.Version);
            End();

            Assert.AreEqual(version + 1, Inventory.Version);
        }

        [TestCase(-5, 100u, 100, 100)]
        [TestCase(1000, 0xFFFFFFFFu, 200, 100)]
        public void ServerLimits_AreKeptInRange(int expansion, uint percent, int limit, int overweight)
        {
            _rig.Client.Deliver(new INVENTORY_EXPANSION_INFO(Hex(Le16(expansion))));
            _rig.Client.Deliver(new OVERWEIGHT_PERCENT_INFO(Hex(Le(percent))));

            Assert.AreEqual((limit, overweight), (Inventory.Limit, Inventory.OverweightPercent));
        }

        // ---- pedidos (T2.4) ----

        [Test]
        public void Use_SendsUseItem_AndChangesNothing()
        {
            Fill();
            int version = Inventory.Version;

            Assert.IsTrue(Inventory.Use(2));

            AssertSent(UseBytes(2));
            Assert.AreEqual(version, Inventory.Version);
            Assert.AreEqual(20, Item(2).Amount);
        }

        [Test]
        public void Use_OfTheMagnifier_SendsUseItem()
        {
            Fill();

            Assert.IsTrue(Inventory.Activate(9));

            AssertSent(UseBytes(9));
        }

        [Test]
        public void Equip_SendsTheLocation_OfEquipmentAndAmmunition()
        {
            Fill();

            Assert.IsTrue(Inventory.Equip(5));
            Assert.IsTrue(Inventory.Activate(3));

            AssertSent(EquipBytes(5, Hand), EquipBytes(3, Ammo));
            Assert.AreEqual(0u, Item(5).WornAt, "só o servidor veste");
        }

        [TestCase(2, TestName = "Equip_NotEquippable_SendsNothing")]
        [TestCase(6, TestName = "Equip_Worn_SendsNothing")]
        [TestCase(7, TestName = "Equip_Unidentified_SendsNothing")]
        [TestCase(8, TestName = "Equip_Damaged_SendsNothing")]
        [TestCase(50, TestName = "Equip_EmptyIndex_SendsNothing")]
        public void Equip_Refused(int index)
        {
            Fill();

            Assert.IsFalse(Inventory.Equip((ushort)index));

            AssertSent();
        }

        [Test]
        public void UseAndActivate_OfSomethingElse_SendNothing()
        {
            Fill();

            Assert.IsFalse(Inventory.Use(5), "equipamento não é usado");
            Assert.IsFalse(Inventory.Use(50));
            Assert.IsFalse(Inventory.Activate(4), "carta");
            Assert.IsFalse(Inventory.Activate(7), "não identificado não veste");

            AssertSent();
        }

        [Test]
        public void ActivateItem_PicksTheLowestIndexThatServes()
        {
            Fill();
            Pickup(11, Potion, 1);
            _rig.Client.ClearRecords();

            Assert.IsTrue(Inventory.ActivateItem(Potion));
            Assert.IsTrue(Inventory.ActivateItem(Knife));
            AssertSent(UseBytes(2), EquipBytes(5, Hand));

            EquipAck(5, Hand, 0);
            _rig.Client.ClearRecords();
            Assert.IsTrue(Inventory.ActivateItem(Knife), "a primeira já está vestida");
            AssertSent(EquipBytes(10, Hand));
        }

        [Test]
        public void ActivateItem_WithNothingThatServes_SendsNothing()
        {
            Fill();

            Assert.IsFalse(Inventory.ActivateItem(999));
            Assert.IsFalse(Inventory.ActivateItem(Card));
            Assert.IsFalse(Inventory.ActivateItem(Sword), "só a não identificada");

            AssertSent();
        }

        [Test]
        public void Drop_SendsTheDrop_WithinTheAmount()
        {
            Fill();

            Assert.IsFalse(Inventory.Drop(2, 0));
            Assert.IsFalse(Inventory.Drop(2, 21));
            Assert.IsFalse(Inventory.Drop(50, 1));
            AssertSent();

            Assert.IsTrue(Inventory.Drop(2, 5));
            AssertSent(DropBytes(2, 5));
            Assert.AreEqual(20, Item(2).Amount);
        }

        [Test]
        public void SetFavorite_SendsTheTab()
        {
            Fill();

            Assert.IsTrue(Inventory.SetFavorite(2, true));
            Assert.IsTrue(Inventory.SetFavorite(2, false));
            Assert.IsFalse(Inventory.SetFavorite(50, true));

            AssertSent(FavoriteBytes(2, 0), FavoriteBytes(2, 1));
            Assert.IsFalse(Item(2).Favorite, "só o servidor favorita");
        }

        [Test]
        public void Identify_SendsOneClick_OnlyForUnidentified()
        {
            Fill();

            Assert.IsFalse(Inventory.Identify(5));
            Assert.IsFalse(Inventory.Identify(50));
            AssertSent();

            Assert.IsTrue(Inventory.Identify(7));
            AssertSent(IdentifyBytes(7));
        }

        [Test]
        public void Requests_OutOfGame_SendNothing()
        {
            Fill();
            ChangeMap();
            _rig.Client.ClearRecords();

            Assert.IsFalse(Inventory.Use(2));
            Assert.IsFalse(Inventory.Equip(5));
            Assert.IsFalse(Inventory.Activate(2));
            Assert.IsFalse(Inventory.ActivateItem(Potion));
            Assert.IsFalse(Inventory.Drop(2, 1));
            Assert.IsFalse(Inventory.SetFavorite(2, true));
            Assert.IsFalse(Inventory.Identify(7));

            AssertSent();
        }

        [Test]
        public void Requests_WhileLocked_AreStillSent()
        {
            Fill();
            _rig.Session.Own.SetLock(ActionLock.NpcDialog, true); // SPEC-0028: quem recusa é o servidor
            _rig.Client.ClearRecords();

            Assert.IsTrue(Inventory.Use(2));
            Assert.IsTrue(Inventory.Equip(5));
            Assert.IsTrue(Inventory.Drop(2, 1));

            AssertSent(UseBytes(2), EquipBytes(5, Hand), DropBytes(2, 1));
        }

        // ---- identificação (T2.6) ----

        [Test]
        public void ItemSkill_Identify_AsksForTheSkillOnSelf()
        {
            Fill();

            ItemSkill(Identify, 1);

            AssertSent(SkillTestKit.UseOnIdBytes(1, Identify, Own));
        }

        [Test]
        public void ItemSkill_OfAnotherSkill_SendsNothing_AndLogsOnce()
        {
            _logs.Clear();

            ItemSkill(28, 1);

            AssertSent();
            Assert.AreEqual(1, _logs.Count);
        }

        [Test]
        public void IdentifyList_IsPublished_AndReplaced()
        {
            Fill();
            int changes = 0;
            Inventory.IdentifyChanged += () => changes++;
            Assert.IsNull(Inventory.IdentifyList);

            IdentifyListPacket(7, 12);
            CollectionAssert.AreEqual(new ushort[] { 7, 12 }, Inventory.IdentifyList);
            Assert.AreEqual(1, changes);

            IdentifyListPacket(7);
            CollectionAssert.AreEqual(new ushort[] { 7 }, Inventory.IdentifyList);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void ChooseIdentify_SendsAnIndexOfTheList_AndEndsIt()
        {
            Fill();
            Assert.IsFalse(Inventory.ChooseIdentify(7), "sem lista");
            IdentifyListPacket(7);
            int changes = 0;
            Inventory.IdentifyChanged += () => changes++;

            Assert.IsFalse(Inventory.ChooseIdentify(5), "fora da lista");
            AssertSent();
            Assert.IsNotNull(Inventory.IdentifyList);

            Assert.IsTrue(Inventory.ChooseIdentify(7));
            AssertSent(SelectBytes(7));
            Assert.IsNull(Inventory.IdentifyList);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void CancelIdentify_SendsMinusOne_AndEndsTheList()
        {
            Fill();
            IdentifyListPacket(7);
            int changes = 0;
            Inventory.IdentifyChanged += () => changes++;

            Inventory.CancelIdentify();

            AssertSent(SelectBytes(-1));
            Assert.IsNull(Inventory.IdentifyList);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void CancelIdentify_OutOfGame_SendsNothing()
        {
            Fill();
            IdentifyListPacket(7);
            ChangeMap();
            _rig.Client.ClearRecords();

            Inventory.CancelIdentify();

            AssertSent();
            Assert.IsNull(Inventory.IdentifyList);
        }

        // D15: a troca de mapa não chama CloseAll; quem descarta a lista é o fim do mapa, sem envio.
        [Test]
        public void MapChange_DiscardsTheIdentifyList_WithoutSending()
        {
            Fill();
            IdentifyListPacket(7);
            int changes = 0;
            Inventory.IdentifyChanged += () => changes++;

            ChangeMap();

            Assert.IsNull(Inventory.IdentifyList);
            Assert.AreEqual(1, changes);
            AssertSent();
        }

        // O BeginMap passa pelo EndMap sem mundo: a lista que chega durante o carregamento é do mapa novo e fica.
        [Test]
        public void IdentifyList_ArrivingWhileTheMapLoads_SurvivesBeginMap()
        {
            Fill();
            ChangeMap();
            IdentifyListPacket(7);

            _rig.Session.BeginMap(_rig.Grid);
            _rig.Flow.MapLoaded();

            CollectionAssert.AreEqual(new ushort[] { 7 }, Inventory.IdentifyList);
        }

        [Test]
        public void CancelIdentify_WhileTheMapLoads_EndsTheList_WithoutSending()
        {
            Fill();
            ChangeMap();
            IdentifyListPacket(7);
            _rig.Client.ClearRecords();

            Inventory.CancelIdentify();

            AssertSent();
            Assert.IsNull(Inventory.IdentifyList);
        }

        [Test]
        public void IdentifyAck_MarksTheItem_OnSuccessOnly()
        {
            Fill();
            int version = Inventory.Version;
            _warnings.Clear();

            IdentifyAck(0xFFFF, 1); // resposta do cancelamento (H8)
            IdentifyAck(7, 1);
            Assert.AreEqual(version, Inventory.Version);
            Assert.IsFalse(Item(7).Identified);
            Assert.AreEqual(0, _warnings.Count);

            IdentifyAck(7, 0);
            Assert.IsTrue(Item(7).Identified);
            Assert.Greater(Inventory.Version, version);
        }

        [Test]
        public void Reset_ForgetsTheIdentifyList()
        {
            Fill();
            IdentifyListPacket(7);

            Disconnect();

            Assert.IsNull(Inventory.IdentifyList);
        }

        // ---- SPEC-0027 FR-2, FR-4, FR-6, FR-7 (PLAN-0027 4.2, 6): retirar, vestir no slot escolhido e munição ----

        const uint Ring = 2601, TwoHanded = 1301;
        const uint Hands = 0x0022, AccLeft = 0x0008, AccRight = 0x0080, Accessory = AccLeft | AccRight;

        void ArrowEquip(int index) => _rig.Client.Deliver(new ARROW_EQUIP(Hex(Le16(index))));

        static byte[] UnequipBytes(int index) => Hex("AB00" + Le16(index));

        [Test, Ignore("pending T2.2")]
        public void Unequip_SendsTheIndex_AndChangesNothing()
        {
            Fill();
            int version = Inventory.Version;

            Assert.IsTrue(Inventory.Unequip(6));

            AssertSent(UnequipBytes(6));
            Assert.AreEqual((version, Body), (Inventory.Version, Item(6).WornAt), "só o servidor retira");
        }

        [Ignore("pending T2.2")]
        [TestCase(5, TestName = "Unequip_NotWorn_SendsNothing")]
        [TestCase(50, TestName = "Unequip_EmptyIndex_SendsNothing")]
        [TestCase(202, TestName = "Unequip_OutOfRange_SendsNothing")]
        public void Unequip_Refused(int index)
        {
            Fill();
            int version = Inventory.Version;

            Assert.IsFalse(Inventory.Unequip((ushort)index));

            AssertSent();
            Assert.AreEqual(version, Inventory.Version);
        }

        [Test, Ignore("pending T2.2")]
        public void Unequip_And_EquipAtLocation_OutOfGame_SendNothing()
        {
            Fill();
            ChangeMap();
            _rig.Client.ClearRecords();

            Assert.IsFalse(Inventory.Unequip(6));
            Assert.IsFalse(Inventory.Equip(5, Hand));

            AssertSent();
        }

        [Test, Ignore("pending T2.2")]
        public void EquipAtLocation_SendsTheChosenSlot_AndChangesNothing()
        {
            Fill();
            Pickup(11, Ring, 1, ArmorType, location: Accessory);
            _rig.Client.ClearRecords();
            int version = Inventory.Version;

            Assert.IsTrue(Inventory.Equip(11, AccLeft));
            Assert.IsTrue(Inventory.Equip(11, AccRight));
            Assert.IsTrue(Inventory.Equip(5, Hand));

            AssertSent(EquipBytes(11, AccLeft), EquipBytes(11, AccRight), EquipBytes(5, Hand));
            Assert.AreEqual((version, 0u), (Inventory.Version, Item(11).WornAt), "só o servidor veste");
        }

        // FR-4: a arma de duas mãos vai com os dois bits e o ack veste nos dois.
        [Test, Ignore("pending T2.2")]
        public void EquipAtLocation_TwoHanded_WearsBothSlots()
        {
            Pickup(2, TwoHanded, 1, WeaponType, location: Hands);
            _rig.Client.ClearRecords();

            Assert.IsTrue(Inventory.Equip(2, Hands));
            AssertSent(EquipBytes(2, Hands));

            EquipAck(2, Hands, 0);
            Assert.AreEqual(Hands, Item(2).WornAt);
        }

        [Ignore("pending T2.2")]
        [TestCase(5, Body, TestName = "EquipAtLocation_OtherSlot_SendsNothing")]
        [TestCase(5, Hands, TestName = "EquipAtLocation_MoreThanTheItem_SendsNothing")]
        [TestCase(2, Hand, TestName = "EquipAtLocation_NotEquippable_SendsNothing")]
        [TestCase(6, Body, TestName = "EquipAtLocation_Worn_SendsNothing")]
        [TestCase(7, Hand, TestName = "EquipAtLocation_Unidentified_SendsNothing")]
        [TestCase(8, Body, TestName = "EquipAtLocation_Damaged_SendsNothing")]
        [TestCase(50, Hand, TestName = "EquipAtLocation_EmptyIndex_SendsNothing")]
        public void EquipAtLocation_Refused(int index, uint location)
        {
            Fill();
            int version = Inventory.Version;

            Assert.IsFalse(Inventory.Equip((ushort)index, location));

            AssertSent();
            Assert.AreEqual(version, Inventory.Version);
        }

        // E2: a munição vestida só chega pelo 0x013C.
        [Test, Ignore("pending T2.2")]
        public void ArrowEquip_WearsTheAmmunition_AndRemovesThePreviousOne()
        {
            Fill();
            Pickup(11, Arrow + 1, 50, AmmoType, location: Ammo);
            int version = Inventory.Version;

            ArrowEquip(3);
            Assert.AreEqual((Ammo, 0u), (Item(3).WornAt, Item(11).WornAt));
            Assert.Greater(Inventory.Version, version);

            version = Inventory.Version;
            ArrowEquip(11);
            Assert.AreEqual((0u, Ammo), (Item(3).WornAt, Item(11).WornAt));
            Assert.AreEqual((100, 50), ((int)Item(3).Amount, (int)Item(11).Amount));
            Assert.AreEqual(Body, Item(6).WornAt, "o resto do equipamento fica");
            Assert.Greater(Inventory.Version, version);
        }

        [Ignore("pending T2.2")]
        [TestCase(50, TestName = "ArrowEquip_EmptyIndex_ChangesNothing")]
        [TestCase(202, TestName = "ArrowEquip_OutOfRange_ChangesNothing")]
        public void ArrowEquip_UnknownIndex(int index)
        {
            Fill();
            ArrowEquip(3);
            int version = Inventory.Version;

            ArrowEquip(index);

            Assert.AreEqual((version, Ammo), (Inventory.Version, Item(3).WornAt));
        }
    }
}
