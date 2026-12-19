using System;
using System.Collections;
using System.Collections.Generic;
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
    // SPEC-0029 FR-1, FR-2, FR-4, FR-6, FR-7, FR-8, FR-9, FR-11, FR-12 (PLAN-0029 4.6, 4.8, 6; T5.4): o ShopBinder de verdade, com
    // um UiRoot e a sessão em jogo pela conexão simulada, sem servidor. Os eventos de ponteiro vão direto aos elementos
    // (em batch mode o mouse do Input System não chega ao UI Toolkit).
    public class ShopViewPlayTests : InputTestFixture
    {
        const uint NpcId = 0x06000123;
        const uint Potion = 501, Knife = 1201;
        const byte Healing = 0, Weapon = 5;
        const string PotionName = "Poção Vermelha", KnifeName = "Faca";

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

        sealed class MemoryInventoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        GameObject _go, _uiObject, _binderObject, _inventoryObject;
        UiRoot _root;
        UiWorldBinder _ui;
        UiSettings _uiSettings;
        WorldSettings _worldSettings;
        NetworkFlow _flow;
        WorldSession _session;
        FakeNetworkClient _client;
        ItemTableAsset _itemTable;
        ShopBinder _shopBinder;
        InventoryBinder _inventory;
        MemoryShopPrefs _prefs;

        public override void Setup()
        {
            base.Setup();
            _go = new GameObject("Shop UI");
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
                new ItemTableAsset.Record { Id = Potion, Name = PotionName, Icon = -1, UnidentifiedIcon = -1, Illustration = -1, UnidentifiedIllustration = -1 },
                new ItemTableAsset.Record { Id = Knife, Name = KnifeName, Icon = -1, UnidentifiedIcon = -1, Illustration = -1, UnidentifiedIllustration = -1 },
            };
            _prefs = new MemoryShopPrefs();
        }

        [UnityTearDown]
        public IEnumerator TearDownShop()
        {
            Object.Destroy(_go);
            if (_uiObject != null) Object.Destroy(_uiObject);
            if (_binderObject != null) Object.Destroy(_binderObject);
            if (_inventoryObject != null) Object.Destroy(_inventoryObject);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            Object.Destroy(_uiSettings);
            Object.Destroy(_worldSettings);
            Object.Destroy(_itemTable);
        }

        // A sessão em jogo, com o próprio personagem num mapa: sem isso os pedidos não saem.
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

        static string BuyItem(uint id, uint price, uint final, byte type) =>
            Le(id) + Le(price) + Le(final) + $"{type:X2}" + "0000" + Le(0);

        void Select() => _client.Deliver(new NPC_SHOP_SELECT(Hex(Le(NpcId))));

        // Loja de ferramentas: poção (50z, 46z com desconto) e faca (equipamento, 100z).
        void BuyList() => _client.Deliver(new NPC_BUY_LIST(Hex(BuyItem(Potion, 50, 46, Healing) + BuyItem(Knife, 100, 100, Weapon))));

        void BuyResult(byte result) => _client.Deliver(new NPC_BUY_RESULT(Hex($"{result:X2}")));

        // ---- cena ----

        // O UiWorldBinder de verdade sem World: o InGame é posto à mão. O Awake dele registra o Esc nas prioridades 5 e 10.
        UiWorldBinder NewUiWorldBinder()
        {
            _uiObject = new GameObject("Ui World Binder");
            _uiObject.SetActive(false);
            var ui = _uiObject.AddComponent<UiWorldBinder>();
            ui.Root = _root;
            _uiObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(ui, true);
            return ui;
        }

        ShopBinder StartBinder(InventoryBinder inventory = null)
        {
            _ui = NewUiWorldBinder();
            _binderObject = new GameObject("Shop Binder");
            _binderObject.SetActive(false);
            var binder = _binderObject.AddComponent<ShopBinder>();
            binder.Ui = _ui;
            binder.Root = _root;
            binder.Inventory = inventory;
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

        InventoryBinder StartInventoryBinder()
        {
            _inventoryObject = new GameObject("Inventory Binder");
            _inventoryObject.SetActive(false);
            var binder = _inventoryObject.AddComponent<InventoryBinder>();
            binder.Root = _root;
            binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Inventory/Inventory.uss");
            binder.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventoryWindow.uxml");
            binder.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventorySlot.uxml");
            binder.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionWindow.uxml");
            binder.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionLine.uxml");
            binder.IdentifyTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyWindow.uxml");
            binder.IdentifyRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyRow.uxml");
            binder.Skin = AssetDatabase.LoadAssetAtPath<InventorySkin>("Assets/Data/UI/InventorySkin.asset");
            binder.UseSources(_session, null, () => false, new MemoryInventoryPrefs(), new ItemDatabase(_itemTable));
            _inventoryObject.SetActive(true);
            _inventory = binder;
            return binder;
        }

        // O binder e a loja de compra aberta, com as duas listas na tela.
        IEnumerator OpenBuy()
        {
            Select();
            BuyList();
            yield return Frames();
            Assert.AreEqual(ShopStage.Buying, _session.Shop.Stage);
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // ---- ponteiro ----

        static void Down(VisualElement element, Vector2 at, int button = 0, int clicks = 1)
        {
            using PointerDownEvent down = PointerDownEvent.GetPooled(
                new Event { type = EventType.MouseDown, button = button, clickCount = clicks, mousePosition = at });
            down.target = element;
            element.SendEvent(down);
        }

        static void Up(VisualElement element, Vector2 at, int button = 0, int clicks = 1)
        {
            using PointerUpEvent up = PointerUpEvent.GetPooled(
                new Event { type = EventType.MouseUp, button = button, clickCount = clicks, mousePosition = at });
            up.target = element;
            element.SendEvent(up);
        }

        static IEnumerator Click(VisualElement element, int button = 0, int times = 1)
        {
            Vector2 at = element.worldBound.center;
            for (int i = 1; i <= times; i++)
            {
                Down(element, at, button, i);
                Up(element, at, button, i);
            }
            yield return Frames();
        }

        // Aperta na origem, passa do limiar e solta no ponto do painel; no arrasto quem recebe o ponteiro é o fantasma.
        IEnumerator Drag(VisualElement source, Vector2 to)
        {
            Down(source, source.worldBound.center);
            using (PointerMoveEvent move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = to }))
            {
                move.target = source;
                source.SendEvent(move);
            }
            yield return Frames();
            VisualElement ghost = _root.Overlay.Q("icon-drag-ghost");
            Up(ghost != null && ghost.resolvedStyle.display == DisplayStyle.Flex ? ghost : source, to);
            yield return Frames();
        }

        Button DialogButton(string text) => _root.ModalLayer.Query<Button>().Where(b => b.text == text).First();
        TextField AmountField => _root.ModalLayer.Q<TextField>();

        static Button DealButton(ShopListView deal, string name) => deal.Window.Q<Button>(name);

        void AssertNothingSent() => Assert.AreEqual(0, _client.Sent.Count, "nada enviado");

        // ---- T4.6: capturas para a comparação com o cliente original (evidence/ours-*.png) ----

        [UnityTest]
        public IEnumerator Capture_Choice()
        {
            StartBinder();
            yield return Frames();
            Select();
            yield return Frames(8);
            yield return ShopCapture.Save("ours-choice.png");
        }

        [UnityTest]
        public IEnumerator Capture_Buy()
        {
            StartBinder();
            yield return Frames();
            string offers = "";
            for (int i = 0; i < 12; i++) offers += i % 2 == 0 ? BuyItem(Potion, (uint)(1000 + i), (uint)(1000 + i), Healing) : BuyItem(Knife, 100, 100, Weapon);
            Select();
            _client.Deliver(new NPC_BUY_LIST(Hex(offers)));
            yield return Frames(8);
            // Lista com barra de rolagem (12 itens) e carrinho vazio com os slots vazios (T4.8).
            yield return ShopCapture.Save("ours-buy.png");
        }

        // ---- FR-1: a escolha ----

        [UnityTest]
        public IEnumerator Choice_ShowsThreeButtons_BuyAndSellSendTheChoice()
        {
            StartBinder();
            yield return Frames();
            Select();
            yield return Frames();

            ShopChoiceView choice = _shopBinder.Choice;
            Assert.IsNotNull(choice, "a escolha nasceu");
            Assert.IsTrue(choice.Visible);
            Assert.IsNotNull(choice.BuyButton);
            Assert.IsNotNull(choice.SellButton);
            Assert.IsNotNull(choice.CancelButton);
            AssertNothingSent();

            yield return Click(choice.BuyButton);
            Assert.AreEqual(1, _client.Sent.Count, "Comprar envia a escolha");
            Assert.AreEqual(0xC5, _client.Sent[0].Bytes[0]);
        }

        [UnityTest]
        public IEnumerator Choice_SellButtonSendsTheChoice()
        {
            StartBinder();
            yield return Frames();
            Select();
            yield return Frames();

            yield return Click(_shopBinder.Choice.SellButton);
            Assert.AreEqual(1, _client.Sent.Count, "Vender envia a escolha");
            Assert.AreEqual(0xC5, _client.Sent[0].Bytes[0]);
        }

        [UnityTest]
        public IEnumerator Choice_CancelAndEscape_CloseWithoutSending()
        {
            StartBinder();
            yield return Frames();
            Select();
            yield return Frames();

            yield return Click(_shopBinder.Choice.CancelButton);
            Assert.AreEqual(ShopStage.Closed, _session.Shop.Stage, "Cancelar fecha");
            Assert.IsFalse(_shopBinder.Choice.Visible);
            AssertNothingSent();

            Select();
            yield return Frames();
            Assert.IsTrue(_shopBinder.Choice.Visible);
            Assert.IsTrue(_ui.Escape.Dispatch(), "o Esc é consumido pela escolha");
            yield return Frames();
            Assert.AreEqual(ShopStage.Closed, _session.Shop.Stage, "Esc fecha");
            Assert.IsFalse(_shopBinder.Choice.Visible);
            AssertNothingSent();
        }

        // ---- FR-2: as duas janelas da compra ----

        [UnityTest]
        public IEnumerator Buy_OpensTwoWindows_WithIconNameAndPrice()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();

            Assert.IsTrue(_shopBinder.BuyList.Window.IsOpen, "lista da loja");
            Assert.IsTrue(_shopBinder.BuyDeal.Window.IsOpen, "carrinho");
            Assert.IsFalse(_shopBinder.SellList.Window.IsOpen);
            Assert.IsFalse(_shopBinder.SellDeal.Window.IsOpen);
            Assert.IsFalse(_shopBinder.Choice.Visible, "a escolha sai");

            ShopListView list = _shopBinder.BuyList;
            Assert.AreEqual(2, list.ActiveRows);
            Assert.IsNotNull(list.RowAt(0).Icon, "ícone");
            Assert.AreEqual(PotionName, list.RowAt(0).Name.text);
            Assert.AreEqual(KnifeName, list.RowAt(1).Name.text);
            // FR-6: com desconto, "preço → final"; sem, só o preço.
            Assert.AreEqual(ShopFormat.Price(50, 46), list.RowAt(0).Price.text);
            StringAssert.Contains("→", list.RowAt(0).Price.text);
            Assert.AreEqual(ShopFormat.Price(100, 100), list.RowAt(1).Price.text);
            Assert.AreEqual(0, _shopBinder.BuyDeal.ActiveRows, "carrinho vazio");
        }

        // ---- FR-4, FR-6, FR-7: duplo clique, caixa de quantidade e total ----

        [UnityTest]
        public IEnumerator DoubleClick_Equipment_MovesOneWithoutAsking()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();

            yield return Click(_shopBinder.BuyList.RowAt(1).Root, times: 2);
            Assert.IsFalse(_root.Dialogs.IsOpen, "equipamento não pergunta");
            Assert.AreEqual(1, _session.Shop.Cart.Count);
            Assert.AreEqual(1, _session.Shop.Cart.AmountOf(Knife));
            Assert.AreEqual(KnifeName, _shopBinder.BuyDeal.RowAt(0).Name.text);
        }

        [UnityTest]
        public IEnumerator DoubleClick_Stackable_AsksWithOne_AndTheTotalUsesTheFinalPrice()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();

            yield return Click(_shopBinder.BuyList.RowAt(0).Root, times: 2);
            Assert.IsTrue(_root.Dialogs.IsOpen, "caixa de quantidade");
            Assert.AreEqual("1", AmountField.value, "Initial = 1 na compra");
            Assert.AreEqual(0, _session.Shop.Cart.Count, "ainda nada no carrinho");

            AmountField.value = "3";
            yield return Click(DialogButton("OK"));
            Assert.IsFalse(_root.Dialogs.IsOpen);
            Assert.AreEqual(3, _session.Shop.Cart.AmountOf(Potion));
            Assert.AreEqual(3 * 46L, _session.Shop.Cart.Total, "preço final, não o de lista");
            Assert.AreEqual(ShopFormat.Total(138), _shopBinder.BuyDeal.TotalLabel.text);
            Assert.AreEqual("Zeny: " + ShopFormat.Zeny(1000), _shopBinder.BuyDeal.ZenyLabel.text);
            Assert.AreEqual("3", _shopBinder.BuyDeal.RowAt(0).Qty.text);
        }

        [UnityTest]
        public IEnumerator Amount_AboveTheZeny_IsClampedToWhatFits()
        {
            _session.Status.Zeny = 100;
            StartBinder();
            yield return Frames();
            yield return OpenBuy();

            yield return Click(_shopBinder.BuyList.RowAt(0).Root, times: 2);
            AmountField.value = "5";
            yield return Click(DialogButton("OK"));
            Assert.AreEqual(2, _session.Shop.Cart.AmountOf(Potion), "100z / 46z = 2: não passa do zeny");
            Assert.AreEqual(92L, _session.Shop.Cart.Total);
            Assert.LessOrEqual(_session.Shop.Cart.Total, 100L);
        }

        // ---- FR-4: arrasto ----

        [UnityTest]
        public IEnumerator Drag_ToTheOtherWindow_MovesTheLine_AndBack()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();

            Vector2 deal = _shopBinder.BuyDeal.Window.worldBound.center;
            yield return Drag(_shopBinder.BuyList.RowAt(1).Root, deal);
            Assert.AreEqual(1, _session.Shop.Cart.AmountOf(Knife), "arrastar para o carrinho move");

            Vector2 list = _shopBinder.BuyList.Window.worldBound.center;
            yield return Drag(_shopBinder.BuyDeal.RowAt(0).Root, list);
            Assert.AreEqual(0, _session.Shop.Cart.Count, "arrastar de volta tira do carrinho");
        }

        // ---- FR-8: OK envia ----

        [UnityTest]
        public IEnumerator Ok_SendsTheRequest_AndTheResultClosesTheShop()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();
            yield return Click(_shopBinder.BuyList.RowAt(1).Root, times: 2);
            AssertNothingSent();

            yield return Click(DealButton(_shopBinder.BuyDeal, "shop-ok"));
            Assert.AreEqual(1, _client.Sent.Count, "OK envia o pedido");
            Assert.AreEqual(0xC8, _client.Sent[0].Bytes[0]);
            Assert.AreEqual(ShopStage.Waiting, _session.Shop.Stage);

            BuyResult(0);
            yield return Frames();
            Assert.AreEqual(ShopStage.Closed, _session.Shop.Stage);
            Assert.IsFalse(_shopBinder.BuyList.Window.IsOpen);
            Assert.IsFalse(_shopBinder.BuyDeal.Window.IsOpen);
        }

        // ---- FR-9: Cancelar, X e Esc ----

        // Emenda FR-9 (T7.1): cada cancelamento envia a lista vazia (C8 00 04 00); o resultado da resposta não escreve no chat.
        [UnityTest, Ignore("pending T7.2")]
        public IEnumerator Cancel_CloseButtonAndEscape_CloseEverythingWithoutSending()
        {
            StartBinder();
            yield return Frames();

            yield return OpenBuy();
            yield return Click(_shopBinder.BuyList.RowAt(1).Root, times: 2);
            yield return Click(DealButton(_shopBinder.BuyDeal, "shop-deal-cancel"));
            AssertClosedWithoutSending();

            // X de uma janela (o Closed do gerenciador, o mesmo do botão).
            yield return OpenBuy();
            _root.Windows.Close(_shopBinder.BuyList.Window);
            yield return Frames();
            AssertClosedWithoutSending();

            // Esc: fecha a janela da frente, que cancela a loja.
            yield return OpenBuy();
            Assert.IsTrue(_ui.Escape.Dispatch(), "o Esc fecha a janela da frente");
            yield return Frames();
            AssertClosedWithoutSending();
        }

        // Fechada, com só a lista vazia de compra enviada; o resultado do servidor que responde a ela não escreve no chat.
        void AssertClosedWithoutSending()
        {
            Assert.AreEqual(ShopStage.Closed, _session.Shop.Stage);
            Assert.IsFalse(_shopBinder.BuyList.Window.IsOpen, "lista fechada");
            Assert.IsFalse(_shopBinder.BuyDeal.Window.IsOpen, "carrinho fechado");
            Assert.AreEqual(1, _client.Sent.Count, "só a lista vazia");
            CollectionAssert.AreEqual(new byte[] { 0xC8, 0x00, 0x04, 0x00 }, _client.Sent[0].Bytes);
            _client.ClearRecords();
            BuyResult(0);
            foreach (var tab in _session.Chat.Log.Tabs) Assert.AreEqual(0, tab.Lines.Count, "o resultado do cancelamento não escreve");
            Assert.AreEqual(ShopStage.Closed, _session.Shop.Stage);
        }

        // ---- FR-11: botão direito abre a descrição ----

        [UnityTest]
        public IEnumerator RightClick_OpensTheDescription()
        {
            InventoryBinder inventory = StartInventoryBinder();
            StartBinder(inventory);
            yield return Frames();
            yield return OpenBuy();
            Assert.IsNull(inventory.Description, "descrição ainda não criada");

            yield return Click(_shopBinder.BuyList.RowAt(0).Root, button: 1);
            Assert.IsNotNull(inventory.Description, "a descrição nasceu");
            Assert.IsTrue(inventory.Description.Window.IsOpen);
            Assert.AreEqual(0, _session.Shop.Cart.Count, "o botão direito não move");
        }

        // ---- FR-12: a alça muda só a altura da própria janela (as quatro são independentes) e é lembrada por janela ----

        IEnumerator DragHandle(ShopListView view, float dy)
        {
            VisualElement handle = view.Window.Q("resize");
            Vector2 from = handle.worldBound.center;
            Down(handle, from);
            using (PointerMoveEvent move = PointerMoveEvent.GetPooled(
                new Event { type = EventType.MouseDrag, mousePosition = from + new Vector2(0f, dy) }))
            {
                move.target = handle;
                handle.SendEvent(move);
            }
            Up(handle, from + new Vector2(0f, dy));
            yield return Frames();
        }

        [UnityTest]
        public IEnumerator Handle_ResizesOnlyItsOwnWindow_AndIsRemembered()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();

            ShopListView list = _shopBinder.BuyList;
            Assert.AreEqual(ShopWindowModel.DefaultRows, _shopBinder.Model.RowsOf(ShopListView.BuyListId));

            yield return DragHandle(list, 2f * ShopListView.RowHeight);

            int rows = ShopWindowModel.DefaultRows + 2;
            Assert.AreEqual(rows, _shopBinder.Model.RowsOf(ShopListView.BuyListId), "a alça muda a altura");
            Assert.AreEqual(rows, _prefs.GetRows(ShopListView.BuyListId), "gravada nas preferências, por janela");
            Assert.AreEqual(rows, new ShopWindowModel(_prefs).RowsOf(ShopListView.BuyListId), "lembrada por outra instância");
            Assert.AreEqual(rows * ShopListView.RowHeight, list.List.style.height.value.value, 0.01f);
            Assert.AreEqual(ShopWindowModel.DefaultRows * ShopListView.RowHeight, _shopBinder.BuyDeal.List.style.height.value.value, 0.01f,
                "o carrinho não muda");

            // A lista de venda tem a própria altura: continua no padrão.
            _session.Shop.Cancel();
            yield return Frames();
            Select();
            _client.Deliver(new NPC_SELL_LIST(Hex("")));
            yield return Frames();
            Assert.AreEqual(ShopStage.Selling, _session.Shop.Stage);
            Assert.AreEqual(ShopWindowModel.DefaultRows * ShopListView.RowHeight, _shopBinder.SellList.List.style.height.value.value, 0.01f);
            Assert.AreEqual(ShopWindowModel.DefaultRows, _shopBinder.Model.RowsOf(ShopListView.SellListId));
        }

        // T4.8, FR-12: o carrinho também tem alça e altura própria, sem mexer na lista.
        [UnityTest]
        public IEnumerator CartHandle_ResizesOnlyTheCart_AndIsRemembered()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();

            Assert.IsNotNull(_shopBinder.BuyDeal.Window.Q("resize"), "o carrinho tem alça");
            yield return DragHandle(_shopBinder.BuyDeal, -2f * ShopListView.RowHeight);

            int rows = ShopWindowModel.DefaultRows - 2;
            Assert.AreEqual(rows, _shopBinder.Model.RowsOf(ShopListView.BuyDealId));
            Assert.AreEqual(rows, _prefs.GetRows(ShopListView.BuyDealId), "gravada por janela");
            Assert.AreEqual(rows * ShopListView.RowHeight, _shopBinder.BuyDeal.List.style.height.value.value, 0.01f);
            Assert.AreEqual(ShopWindowModel.DefaultRows * ShopListView.RowHeight, _shopBinder.BuyList.List.style.height.value.value, 0.01f,
                "a lista não muda");
            Assert.AreEqual(rows, VisibleRows(_shopBinder.BuyDeal), "os slots vazios acompanham a altura");
        }

        static int VisibleRows(ShopListView view)
        {
            int n = 0;
            foreach (VisualElement child in view.List.contentContainer.Children())
                if (child.resolvedStyle.display != DisplayStyle.None) n++;
            return n;
        }

        // T4.8, FR-2: carrinho sem itens mostra slots vazios até preencher a altura; eles não são do carrinho.
        [UnityTest]
        public IEnumerator EmptyCart_ShowsEmptySlotsUpToTheHeight_WithoutGestures()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();

            ShopListView deal = _shopBinder.BuyDeal;
            Assert.AreEqual(ShopWindowModel.DefaultRows, VisibleRows(deal), "um slot vazio por linha da altura");
            Assert.AreEqual(0, deal.ActiveRows, "nenhum conta como item");
            Assert.IsFalse(deal.RowAt(0).Active);
            Assert.IsTrue(deal.RowAt(0).Slot.resolvedStyle.backgroundImage.sprite != null
                || deal.RowAt(0).Slot.resolvedStyle.backgroundImage.texture != null, "com o fundo do slot");
            Assert.AreEqual(DisplayStyle.None, deal.RowAt(0).Name.resolvedStyle.display, "sem nome");

            // Um item entra: ocupa a primeira linha, o resto continua vazio.
            yield return Click(_shopBinder.BuyList.RowAt(1).Root, times: 2);
            Assert.AreEqual(1, deal.ActiveRows);
            Assert.AreEqual(ShopWindowModel.DefaultRows, VisibleRows(deal));
            Assert.AreEqual(1, _session.Shop.Cart.Count, "só o item está no carrinho");

            // A lista (não carrinho) nunca mostra slot vazio.
            Assert.AreEqual(2, VisibleRows(_shopBinder.BuyList));
        }

        // T4.8, FR-2: toda linha de item traz o fundo de slot do inventário.
        [UnityTest]
        public IEnumerator Rows_HaveTheInventorySlotBackground()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();

            UiSkin skin = _root.Skin;
            Assert.IsNotNull(skin.Slot);
            ShopListView.Row row = _shopBinder.BuyList.RowAt(0);
            Assert.AreSame(skin.Slot, row.Slot.resolvedStyle.backgroundImage.sprite, "o mesmo sprite do UiSkin/inventário");
        }

        // ---- FR-2: a barra de rolagem só existe quando há o que rolar ----

        [UnityTest]
        public IEnumerator Scroller_IsHidden_WithNothingToScroll_AndVisibleWhenOverflowing()
        {
            StartBinder();
            yield return Frames();
            yield return OpenBuy();
            Scroller scroller = _shopBinder.BuyDeal.List.verticalScroller;
            Assert.AreEqual(DisplayStyle.None, scroller.resolvedStyle.display, "carrinho vazio: sem barra");
            Scroller listScroller = _shopBinder.BuyList.List.verticalScroller;
            Assert.AreEqual(DisplayStyle.None, listScroller.resolvedStyle.display, "2 itens em 5 linhas: sem barra");

            _session.Shop.Cancel();
            yield return Frames();
            string offers = "";
            for (int i = 0; i < 12; i++) offers += i % 2 == 0 ? BuyItem(Potion, (uint)(1000 + i), (uint)(1000 + i), Healing) : BuyItem(Knife, 100, 100, Weapon);
            Select();
            _client.Deliver(new NPC_BUY_LIST(Hex(offers)));
            yield return Frames(8);
            Assert.AreNotEqual(DisplayStyle.None, _shopBinder.BuyList.List.verticalScroller.resolvedStyle.display, "12 itens: a barra aparece");
            Assert.AreEqual(13f, _shopBinder.BuyList.List.verticalScroller.resolvedStyle.width, 0.5f);
        }

        [UnityTest]
        public IEnumerator Capture_Quantity()
        {
            StartBinder();
            yield return Frames();
            string offers = BuyItem(Potion, 1000, 1000, Healing);
            Select();
            _client.Deliver(new NPC_BUY_LIST(Hex(offers)));
            yield return Frames();
            yield return Click(_shopBinder.BuyList.RowAt(0).Root, times: 2);
            yield return Frames(8);
            Assert.IsTrue(_root.Dialogs.IsOpen);
            yield return ShopCapture.Save("ours-quantity.png", new Rect(720, 470, 480, 140));
        }
    }
}
