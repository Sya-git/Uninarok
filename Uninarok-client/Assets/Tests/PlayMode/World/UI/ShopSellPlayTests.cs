using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Unity.Collections;
using Uninarok.ClientData;
using Uninarok.Map;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0029 FR-3, FR-4, FR-5 (PLAN-0029 6; T5.5): a venda no ShopBinder de verdade, com a sessão em jogo pela conexão
    // simulada. Item vestido e favorito fora da lista, pergunta de quantidade, caixa "vender tudo" lembrada, Alt + botão
    // direito e o limite de 30000 na compra. Os eventos de ponteiro vão direto aos elementos (como no ShopViewPlayTests).
    public class ShopSellPlayTests : InputTestFixture
    {
        const uint NpcId = 0x06000123;
        const uint Potion = 501, Knife = 1201, Armor = 2301, Sword = 1101, Magnifier = 611;
        const byte Healing = 0, Usable = 2, ArmorType = 4, WeaponType = 5;
        const uint Hand = 0x0002, Body = 0x0010;
        const int Identified = 1, NormalFavorite = 2, EquipFavorite = 4;
        // Índices do inventário: 2 poções x20, 5 faca, 6 armadura vestida, 7 espada favorita, 9 lupas favoritas.
        const ushort PotionIndex = 2, KnifeIndex = 5, ArmorIndex = 6, SwordIndex = 7, MagnifierIndex = 9;

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        sealed class MemoryShopPrefs : IShopPrefs
        {
            public readonly System.Collections.Generic.Dictionary<string, int> Rows = new System.Collections.Generic.Dictionary<string, int>();
            public int GetRows(string windowId) => Rows.TryGetValue(windowId, out int rows) ? rows : ShopWindowModel.DefaultRows;
            public void SetRows(string windowId, int rows) => Rows[windowId] = rows;
            public bool SellWholeStack { get; set; }
        }

        GameObject _go, _uiObject, _binderObject;
        UiRoot _root;
        UiWorldBinder _ui;
        UiSettings _uiSettings;
        WorldSettings _worldSettings;
        NetworkFlow _flow;
        WorldSession _session;
        FakeNetworkClient _client;
        ItemTableAsset _itemTable;
        ShopBinder _shopBinder;
        MemoryShopPrefs _prefs;

        public override void Setup()
        {
            base.Setup();
            _go = new GameObject("Shop Sell UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _go.AddComponent<UiRoot>();
            _uiSettings = ScriptableObject.CreateInstance<UiSettings>();
            _root.settings = _uiSettings;
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _go.SetActive(true);

            EnterWorld();
            _session.Status.Zeny = 1000;

            _itemTable = ScriptableObject.CreateInstance<ItemTableAsset>();
            _itemTable.Records = new[]
            {
                Record(Potion, "Poção Vermelha"), Record(Knife, "Faca"), Record(Armor, "Armadura"),
                Record(Sword, "Espada"), Record(Magnifier, "Lupa"),
            };
            _prefs = new MemoryShopPrefs();
        }

        static ItemTableAsset.Record Record(uint id, string name) =>
            new ItemTableAsset.Record { Id = id, Name = name, Icon = -1, UnidentifiedIcon = -1, Illustration = -1, UnidentifiedIllustration = -1 };

        [UnityTearDown]
        public IEnumerator TearDownShop()
        {
            Object.Destroy(_go);
            if (_uiObject != null) Object.Destroy(_uiObject);
            if (_binderObject != null) Object.Destroy(_binderObject);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            Object.Destroy(_uiSettings);
            Object.Destroy(_worldSettings);
            Object.Destroy(_itemTable);
        }

        void EnterWorld()
        {
            _client = new FakeNetworkClient();
            var clock = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _worldSettings = ScriptableObject.CreateInstance<WorldSettings>();
            _session = new WorldSession(_client, _flow, new ServerClock(clock), _worldSettings);

            _flow.StartLogin("u", "p");
            _client.RaiseConnected(ConnectionRole.Login);
            _client.Deliver(TestPackets.AcceptLogin(TestPackets.ServerEntry(new byte[] { 10, 0, 0, 1 }, 6121, "First")));
            _flow.SelectServer(0);
            _client.RaiseConnected(ConnectionRole.Character);
            _client.Deliver(TestPackets.CharacterData(Character()));
            _client.Deliver(TestPackets.PinLoginState(0));
            _flow.SelectCharacter(0);
            _client.Deliver(TestPackets.MapAccepted(140593, "prontera.gat", new byte[] { 10, 0, 0, 2 }, 6122));
            _client.RaiseConnected(ConnectionRole.Map);
            _client.Deliver(TestPackets.AuthenticationAccepted());
            _session.BeginMap(new OpenGrid());
            _flow.MapLoaded();
            _client.ClearRecords();
        }

        static byte[] Character()
        {
            var c = new CharInfo
            {
                CharId = 140593, Hp = 40, MaxHp = 40, DefaultWalkSpeed = 150, Class = 4, Hair = 5,
                Name = new FixedString32Bytes("One"), MapName = new FixedString32Bytes("prontera.gat"), Sex = AccountSex.SEX_MALE,
            };
            var b = new byte[CharInfo.WireSize];
            var w = new PacketWriter(b);
            c.Write(ref w);
            return b;
        }

        // ---- pacotes (a carga, sem o id nem o tamanho) ----

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";
        static string Cards() => Le(0) + Le(0) + Le(0) + Le(0);

        static string Normal(int index, uint id, byte type, int amount, int flags = Identified) =>
            Le16(index) + Le(id) + $"{type:X2}" + Le16(amount) + Le(0) + Cards() + Le(0) + $"{flags:X2}";

        static string Equip(int index, uint id, byte type, uint location, uint wornAt = 0, int flags = Identified) =>
            Le16(index) + Le(id) + $"{type:X2}" + Le(location) + Le(wornAt) + Cards() + new string('0', 68) + "00" + "00" + $"{flags:X2}";

        static string SellItem(int index, uint price, uint final) => Le16(index) + Le(price) + Le(final);

        void Select() => _client.Deliver(new NPC_SHOP_SELECT(Hex(Le(NpcId))));

        void FillInventory()
        {
            _client.Deliver(new INVENTORY_START(Hex("0000")));
            _client.Deliver(new INVENTORY_LIST_NORMAL(Hex("00" + string.Concat(
                Normal(PotionIndex, Potion, Healing, 20), Normal(MagnifierIndex, Magnifier, Usable, 2, Identified | NormalFavorite)))));
            _client.Deliver(new INVENTORY_LIST_EQUIP(Hex("00" + string.Concat(
                Equip(KnifeIndex, Knife, WeaponType, Hand), Equip(ArmorIndex, Armor, ArmorType, Body, Body),
                Equip(SwordIndex, Sword, WeaponType, Hand, flags: Identified | EquipFavorite)))));
            _client.Deliver(new INVENTORY_END(Hex("0000")));
            _client.ClearRecords();
        }

        // ---- cena ----

        ShopBinder StartBinder()
        {
            _uiObject = new GameObject("Ui World Binder");
            _uiObject.SetActive(false);
            _ui = _uiObject.AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _uiObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(_ui, true);

            _binderObject = new GameObject("Shop Binder");
            _binderObject.SetActive(false);
            var binder = _binderObject.AddComponent<ShopBinder>();
            binder.Ui = _ui;
            binder.Root = _root;
            binder.Skin = AssetDatabase.LoadAssetAtPath<ShopSkin>("Assets/Data/UI/ShopSkin.asset");
            binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Shop/Shop.uss");
            binder.ChoiceTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Shop/ShopChoice.uxml");
            binder.ListTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Shop/ShopListWindow.uxml");
            binder.DealTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Shop/ShopDealWindow.uxml");
            binder.RowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Shop/ShopRow.uxml");
            binder.UseSources(_session, new ItemDatabase(_itemTable), _prefs);
            _binderObject.SetActive(true);
            _shopBinder = binder;
            return binder;
        }

        // A loja de venda aberta direto pelo 0x00C7, com todos os itens do inventário na lista do servidor.
        IEnumerator OpenSell()
        {
            StartBinder();
            yield return Frames();
            FillInventory();
            Select();
            _client.Deliver(new NPC_SELL_LIST(Hex(string.Concat(
                SellItem(PotionIndex, 25, 25), SellItem(KnifeIndex, 50, 50), SellItem(ArmorIndex, 80, 80),
                SellItem(SwordIndex, 60, 60), SellItem(MagnifierIndex, 10, 10)))));
            yield return Frames();
            Assert.AreEqual(ShopStage.Selling, _session.Shop.Stage);
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // ---- ponteiro ----

        static void Down(VisualElement element, int button = 0, int clicks = 1, EventModifiers modifiers = EventModifiers.None)
        {
            using PointerDownEvent down = PointerDownEvent.GetPooled(new Event
            {
                type = EventType.MouseDown, button = button, clickCount = clicks, modifiers = modifiers,
                mousePosition = element.worldBound.center,
            });
            down.target = element;
            element.SendEvent(down);
        }

        static void Up(VisualElement element, int button = 0, int clicks = 1, EventModifiers modifiers = EventModifiers.None)
        {
            using PointerUpEvent up = PointerUpEvent.GetPooled(new Event
            {
                type = EventType.MouseUp, button = button, clickCount = clicks, modifiers = modifiers,
                mousePosition = element.worldBound.center,
            });
            up.target = element;
            element.SendEvent(up);
        }

        static IEnumerator Click(VisualElement element, int button = 0, int times = 1, EventModifiers modifiers = EventModifiers.None)
        {
            for (int i = 1; i <= times; i++)
            {
                Down(element, button, i, modifiers);
                Up(element, button, i, modifiers);
            }
            yield return Frames();
        }

        Button DialogButton(string text) => _root.ModalLayer.Query<Button>().Where(b => b.text == text).First();
        TextField AmountField => _root.ModalLayer.Q<TextField>();

        VisualElement SellRow(uint itemId)
        {
            ShopListView list = _shopBinder.SellList;
            for (int i = 0; i < list.ActiveRows; i++)
                if (list.RowAt(i).ItemId == itemId) return list.RowAt(i).Root;
            Assert.Fail("linha do item " + itemId + " não está na lista de venda");
            return null;
        }

        void AssertNoDialog() => Assert.IsFalse(_root.Dialogs.IsOpen, "sem caixa de quantidade");

        // ---- FR-3: item vestido e favorito não aparecem ----

        [UnityTest]
        public IEnumerator SellList_HidesWornAndFavoriteItems()
        {
            yield return OpenSell();

            ShopListView list = _shopBinder.SellList;
            Assert.AreEqual(2, list.ActiveRows, "só a poção e a faca");
            Assert.AreEqual(Potion, list.RowAt(0).ItemId);
            Assert.AreEqual(Knife, list.RowAt(1).ItemId);
            Assert.AreEqual(2, _session.Shop.SellOffers.Count, "o modelo já deixa de fora o vestido e os favoritos");
        }

        // ---- FR-4: a pilha pergunta a quantidade ----

        [UnityTest]
        public IEnumerator Stack_AsksTheAmount_WithAllAsInitial()
        {
            yield return OpenSell();

            yield return Click(SellRow(Potion), times: 2);
            Assert.IsTrue(_root.Dialogs.IsOpen, "caixa de quantidade");
            Assert.AreEqual("20", AmountField.value, "Initial = tudo na venda");
            Assert.AreEqual(0, _session.Shop.Cart.Count);

            AmountField.value = "5";
            yield return Click(DialogButton("OK"));
            AssertNoDialog();
            Assert.AreEqual(5, _session.Shop.Cart.AmountOf(PotionIndex));
            Assert.AreEqual(5 * 25L, _session.Shop.Cart.Total);
            Assert.AreEqual("5", _shopBinder.SellDeal.RowAt(0).Qty.text);
        }

        // ---- FR-4: o equipamento vai de 1 em 1 ----

        [UnityTest]
        public IEnumerator Equipment_MovesOneByOne_WithoutAsking()
        {
            yield return OpenSell();

            yield return Click(SellRow(Knife), times: 2);
            AssertNoDialog();
            Assert.AreEqual(1, _session.Shop.Cart.AmountOf(KnifeIndex));
            Assert.AreEqual(1, _shopBinder.SellList.ActiveRows, "a faca saiu da lista; só a poção ficou");
        }

        // T4.6: captura para a comparação com o cliente original (evidence/ours-sell.png).
        [UnityTest]
        public IEnumerator Capture_Sell()
        {
            yield return OpenSell();
            yield return Click(_shopBinder.SellList.RowAt(1).Root, times: 2);
            yield return Frames(8);
            yield return ShopCapture.Save("ours-sell.png");
        }

        // ---- FR-5: a caixa "vender tudo" ----

        [UnityTest]
        public IEnumerator SellAllBox_MovesTheStackWithoutAsking_AndIsRemembered()
        {
            yield return OpenSell();
            Toggle box = _shopBinder.SellList.SellAll;
            Assert.IsNotNull(box, "a caixa existe na lista do jogador");
            Assert.IsFalse(box.value);

            box.value = true;
            yield return Frames();
            Assert.IsTrue(_shopBinder.Model.SellWholeStack);
            Assert.IsTrue(_prefs.SellWholeStack, "gravada nas preferências");
            Assert.IsTrue(new ShopWindowModel(_prefs).SellWholeStack, "lembrada por outra instância");

            yield return Click(SellRow(Potion), times: 2);
            AssertNoDialog();
            Assert.AreEqual(20, _session.Shop.Cart.AmountOf(PotionIndex), "a pilha inteira");
            Assert.AreEqual(1, _shopBinder.SellDeal.ActiveRows);
        }

        [UnityTest]
        public IEnumerator AltRightClick_MovesTheWholeStack_WithTheOptionOffOrOn()
        {
            yield return OpenSell();
            Assert.IsFalse(_shopBinder.Model.SellWholeStack);

            // Opção desligada: o Alt + direito move tudo sem perguntar.
            yield return Click(SellRow(Potion), button: 1, modifiers: EventModifiers.Alt);
            AssertNoDialog();
            Assert.AreEqual(20, _session.Shop.Cart.AmountOf(PotionIndex));

            // Devolve a pilha e repete com a opção ligada.
            _session.Shop.Remove(0, 20);
            yield return Frames();
            Assert.AreEqual(0, _session.Shop.Cart.Count);
            _shopBinder.SellList.SellAll.value = true;
            yield return Frames();

            yield return Click(SellRow(Potion), button: 1, modifiers: EventModifiers.Alt);
            AssertNoDialog();
            Assert.AreEqual(20, _session.Shop.Cart.AmountOf(PotionIndex));
        }

        // ---- FR-4: o limite de 30000 na compra ----

        [UnityTest]
        public IEnumerator Buy_Typing30001_BecomesTheLimit()
        {
            _session.Status.Zeny = 5_000_000;
            StartBinder();
            yield return Frames();
            Select();
            // Poção: 50z (46z com desconto). Tipo 0 = empilhável.
            _client.Deliver(new NPC_BUY_LIST(Hex(Le(Potion) + Le(50) + Le(46) + "00" + "0000" + Le(0))));
            yield return Frames();
            Assert.AreEqual(ShopStage.Buying, _session.Shop.Stage);

            yield return Click(_shopBinder.BuyList.RowAt(0).Root, times: 2);
            Assert.IsTrue(_root.Dialogs.IsOpen);
            AmountField.value = "30001";
            yield return Click(DialogButton("OK"));
            AssertNoDialog();
            Assert.AreEqual(30000, _session.Shop.Cart.AmountOf(Potion), "30001 vira 30000");
        }
    }
}
