using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.ClientData;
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
    // SPEC-0026 FR-11 a FR-13 e FR-18 (PLAN-0026 4.6, 6): o que se faz arrastando um item do inventário, com o InventoryBinder e
    // o HotbarBinder de verdade no mesmo UiRoot e a sessão simulada (sem servidor). Em batch mode o mouse do Input System não
    // chega ao UI Toolkit: os eventos de ponteiro vão direto ao elemento e o arrasto segue pelo UiIconDrag até o destino.
    public class InventoryDragPlayTests : InputTestFixture
    {
        const uint Potion = 501, Knife = 1201;
        const ushort PotionIndex = 2, KnifeIndex = 3;
        const byte Healing = 0, Weapon = 5;
        const int BarSlot = 2;

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        sealed class MemoryInventoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        sealed class MemoryHotbarPrefs : IHotbarPrefs
        {
            public int Tab { get; set; }
            public int Rows { get; set; } = 1;
            public HotbarHidden Hidden { get; set; }
        }

        // As chaves do WindowPositionStore do UiRoot: o que o responsável tiver guardado volta no fim.
        static readonly string[] PositionIds = { InventoryView.WindowId, HotbarView.BarsId, HotbarView.ExtrasId };

        readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        readonly List<Object> _created = new List<Object>();
        readonly List<GameObject> _objects = new List<GameObject>();   // os dos binders
        GameObject _go;
        UiRoot _root;
        FakeNetworkClient _client;
        FakeClock _local;
        NetworkFlow _flow;
        ServerClock _clock;
        WorldSession _session;
        InventoryBinder _inventory;
        HotbarBinder _hotbar;

        public override void Setup()
        {
            base.Setup();
            _savedPositions.Clear();
            foreach (string id in PositionIds)
            {
                string key = "Uninarok.UI.Window." + id;
                if (PlayerPrefs.HasKey(key)) _savedPositions[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }

            _go = new GameObject("Inventory Drag UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _go.AddComponent<UiRoot>();
            _root.settings = Make<UiSettings>();
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _go.SetActive(true);

            BuildSession();
        }

        [UnityTearDown]
        public IEnumerator TearDownDrag()
        {
            // Primeiro os binders, que leem a sessão a cada frame.
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            foreach (string id in PositionIds)
            {
                string key = "Uninarok.UI.Window." + id;
                if (_savedPositions.TryGetValue(key, out string value)) PlayerPrefs.SetString(key, value);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        // ---- montagem ----

        T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(asset);
            _created.Add(asset);
            return asset;
        }

        // A sessão em jogo, com o próprio personagem num mapa: sem isso os pedidos não saem.
        void BuildSession()
        {
            _client = new FakeNetworkClient();
            _local = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, _local, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _clock = new ServerClock(_local);
            _session = new WorldSession(_client, _flow, _clock, Make<WorldSettings>());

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

        // A janela aberta, pelo InventoryBinder de verdade e com as fontes dos testes.
        IEnumerator OpenInventory()
        {
            ItemTableAsset table = Make<ItemTableAsset>(t => t.Records = new[]
            {
                new ItemTableAsset.Record { Id = Potion, Name = "Poção Vermelha", Icon = -1, UnidentifiedIcon = -1 },
                new ItemTableAsset.Record { Id = Knife, Name = "Faca", Icon = -1, UnidentifiedIcon = -1 },
            });

            _inventory = TestObject("Inventory Binder").AddComponent<InventoryBinder>();
            _inventory.Root = _root;
            _inventory.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Inventory/Inventory.uss");
            _inventory.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventoryWindow.uxml");
            _inventory.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/InventorySlot.uxml");
            _inventory.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionWindow.uxml");
            _inventory.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionLine.uxml");
            _inventory.IdentifyTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyWindow.uxml");
            _inventory.IdentifyRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Inventory/IdentifyRow.uxml");
            _inventory.Skin = AssetDatabase.LoadAssetAtPath<InventorySkin>("Assets/Data/UI/InventorySkin.asset");
            _inventory.UseSources(_session, null, () => true, new MemoryInventoryPrefs(), new ItemDatabase(table));
            _inventory.gameObject.SetActive(true);
            yield return Frames();
            _inventory.Toggle();
            yield return Frames();
        }

        // A barra de atalhos de verdade, já com a lista do servidor (vazia): sem ela nenhum slot é gravado.
        IEnumerator StartHotbar()
        {
            var empty = new StringBuilder("00").Append(Le16(0)).Append('0', HOTKEY_LIST.Entries * 14);
            _client.Deliver(new HOTKEY_LIST(Hex(empty.ToString())));

            var ui = TestObject("Ui Binder").AddComponent<UiWorldBinder>();
            ui.Root = _root;
            ui.gameObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(ui, true);

            var actions = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(actions);

            var hotbar = TestObject("Hotbar Binder").AddComponent<HotbarBinder>();
            hotbar.Ui = ui;
            hotbar.Root = _root;
            hotbar.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hotbar/Hotbar.uss");
            hotbar.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/Hotbar.uxml");
            hotbar.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/HotbarSlot.uxml");
            hotbar.Skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>("Assets/Data/UI/HotbarSkin.asset");
            hotbar.UseSources(_session, null, _clock, actions, new MemoryHotbarPrefs());
            hotbar.gameObject.SetActive(true);
            yield return Frames(5);
            _hotbar = hotbar;
        }

        GameObject TestObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _objects.Add(go);
            return go;
        }

        // ---- pacotes (a carga, sem o id) ----

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        void Pickup(int index, uint id, int amount, byte type = Healing) =>
            _client.Deliver(new ITEM_PICKUP_ACK(Hex(Le16(index) + Le16(amount) + Le(id) + "01" + "00" + new string('0', 32) + Le(0) +
                                                    $"{type:X2}" + "00" + new string('0', 62) + "00" + "0000" + "00" + "00")));

        // A resposta do servidor ao largar: a quantidade sai do índice.
        void Dropped(int index, int amount) => _client.Deliver(new DROP_ITEM_ACK(Hex(Le16(index) + Le16(amount))));

        // A resposta do servidor ao favorito: 0 favorito, 1 normal.
        void FavoriteAck(int index, byte type) => _client.Deliver(new ITEM_FAVORITE_ACK(Hex(Le16(index) + $"{type:X2}")));

        // Pedidos inteiros, com o id: 0x0363 (largar) e 0x0907 (favorito).
        static byte[] DropRequest(int index, int amount) => Hex("6303" + Le16(index) + Le16(amount));
        static byte[] FavoriteRequest(int index, byte type) => Hex("0709" + Le16(index) + $"{type:X2}");

        void AssertSent(params byte[][] expected)
        {
            Assert.AreEqual(expected.Length, _client.Sent.Count, "pacotes enviados");
            for (int i = 0; i < expected.Length; i++) CollectionAssert.AreEqual(expected[i], _client.Sent[i].Bytes);
            _client.ClearRecords();
        }

        // ---- ponteiro e quadros ----

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        static void Down(VisualElement element, Vector2 at)
        {
            using PointerDownEvent down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = at });
            down.target = element;
            element.SendEvent(down);
        }

        static void Up(VisualElement element, Vector2 at)
        {
            using PointerUpEvent up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = at });
            up.target = element;
            element.SendEvent(up);
        }

        static IEnumerator Click(VisualElement element)
        {
            Vector2 at = element.worldBound.center;
            Down(element, at);
            Up(element, at);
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
            Up(ghost.resolvedStyle.display == DisplayStyle.Flex ? ghost : source, to);
            yield return Frames();
        }

        // ---- leitura ----

        InventoryView View => _inventory.View;
        InventoryWindowModel Model => _inventory.Model;
        // Um ponto do painel sem nenhum elemento da interface.
        Vector2 Outside => _root.HudLayer.layout.size - new Vector2(10f, 10f);
        Button DialogButton(string text) => _root.ModalLayer.Query<Button>().Where(b => b.text == text).First();
        TextField AmountField => _root.ModalLayer.Q<TextField>();
        VisualElement Tab(InventoryTab tab) => View.TabHeader(tab);

        int Amount(ushort index) => _session.Inventory.TryGet(index, out var item) ? item.Amount : 0;

        // A aba atual mostra só estes índices, nesta ordem.
        void AssertTab(InventoryTab tab, params ushort[] indices)
        {
            Assert.AreEqual(tab, Model.Tab, "aba");
            Assert.AreEqual(indices.Length, Model.Count, tab + ": itens");
            for (int i = 0; i < indices.Length; i++) Assert.AreEqual(indices[i], Model.IndexAt(i), tab + ": índice");
        }

        // ---- chão (FR-11, FR-12) ----

        [UnityTest]
        public IEnumerator DragToGround_AsksAmount_PrefilledWithTheTotal_AndDropsTheTypedOne()
        {
            Pickup(PotionIndex, Potion, 20);
            yield return OpenInventory();

            yield return Drag(View.SlotAt(0), Outside);
            Assert.IsTrue(_root.Dialogs.IsOpen, "caixa de quantidade");
            Assert.AreEqual("20", AmountField.value, "preenchida com o total");
            AssertSent();

            AmountField.value = "5";
            yield return Click(DialogButton("OK"));
            Assert.IsFalse(_root.Dialogs.IsOpen);
            AssertSent(DropRequest(PotionIndex, 5));

            Dropped(PotionIndex, 5);
            yield return Frames();
            Assert.AreEqual("15", View.SlotAt(0).AmountLabel.text);
        }

        [UnityTest]
        public IEnumerator DragToGround_AmountAboveTheTotal_DropsTheTotal()
        {
            Pickup(PotionIndex, Potion, 20);
            yield return OpenInventory();

            yield return Drag(View.SlotAt(0), Outside);
            AmountField.value = "999";
            yield return Click(DialogButton("OK"));

            AssertSent(DropRequest(PotionIndex, 20));
        }

        [UnityTest]
        public IEnumerator DragToGround_CancelledAmount_DropsNothing()
        {
            Pickup(PotionIndex, Potion, 20);
            yield return OpenInventory();

            yield return Drag(View.SlotAt(0), Outside);
            AmountField.value = "5";
            yield return Click(DialogButton("Cancelar"));

            Assert.IsFalse(_root.Dialogs.IsOpen);
            AssertSent();
            Assert.AreEqual(20, Amount(PotionIndex));
        }

        // A pilha e a unidade (que sairia sem caixa); destravado, o mesmo arrasto volta a largar.
        [UnityTest]
        public IEnumerator DragToGround_WithTheDropLock_DoesNothing()
        {
            Pickup(PotionIndex, Potion, 20);
            Pickup(4, Potion, 1);
            yield return OpenInventory();
            yield return Click(View.LockButton);
            Assert.IsTrue(Model.DropLocked, "trava ligada pelo botão do rodapé");

            yield return Drag(View.SlotAt(0), Outside);
            yield return Drag(View.SlotAt(1), Outside);
            Assert.IsFalse(_root.Dialogs.IsOpen);
            AssertSent();

            yield return Click(View.LockButton);
            yield return Drag(View.SlotAt(1), Outside);
            AssertSent(DropRequest(4, 1));
        }

        // ---- favorito (FR-13) ----

        // A aba onde se solta só tira de Fav: quem decide para onde o item volta é o tipo dele.
        [UnityTest]
        public IEnumerator DragToFav_AndBack_ReturnsTheItemToTheTabOfItsType()
        {
            Pickup(PotionIndex, Potion, 20);
            Pickup(KnifeIndex, Knife, 1, Weapon);
            yield return OpenInventory();

            yield return Drag(View.SlotAt(0), Tab(InventoryTab.Fav).worldBound.center);
            AssertSent(FavoriteRequest(PotionIndex, 0));
            FavoriteAck(PotionIndex, 0);
            yield return Frames();
            AssertTab(InventoryTab.Item);

            yield return Click(Tab(InventoryTab.Equip));
            yield return Drag(View.SlotAt(0), Tab(InventoryTab.Fav).worldBound.center);
            AssertSent(FavoriteRequest(KnifeIndex, 0));
            FavoriteAck(KnifeIndex, 0);
            yield return Frames();
            AssertTab(InventoryTab.Equip);

            yield return Click(Tab(InventoryTab.Fav));
            AssertTab(InventoryTab.Fav, PotionIndex, KnifeIndex);

            // A poção solta em Etc volta para Item.
            yield return Drag(View.SlotAt(0), Tab(InventoryTab.Etc).worldBound.center);
            AssertSent(FavoriteRequest(PotionIndex, 1));
            FavoriteAck(PotionIndex, 1);
            yield return Frames();
            AssertTab(InventoryTab.Fav, KnifeIndex);

            // A faca solta em Item volta para Equip.
            yield return Drag(View.SlotAt(0), Tab(InventoryTab.Item).worldBound.center);
            AssertSent(FavoriteRequest(KnifeIndex, 1));
            FavoriteAck(KnifeIndex, 1);
            yield return Frames();
            AssertTab(InventoryTab.Fav);

            yield return Click(Tab(InventoryTab.Etc));
            AssertTab(InventoryTab.Etc);
            yield return Click(Tab(InventoryTab.Item));
            AssertTab(InventoryTab.Item, PotionIndex);
            Assert.AreEqual("20", View.SlotAt(0).AmountLabel.text);
            yield return Click(Tab(InventoryTab.Equip));
            AssertTab(InventoryTab.Equip, KnifeIndex);
        }

        // ---- barra de atalhos (FR-18) ----

        [UnityTest]
        public IEnumerator DragAConsumable_ToTheBar_StoresItInTheSlot()
        {
            Pickup(PotionIndex, Potion, 20);
            yield return StartHotbar();
            yield return OpenInventory();

            yield return Drag(View.SlotAt(0), _hotbar.View.SlotAt(BarSlot).worldBound.center);

            HotkeyEntry entry = _session.Hotkeys.Get(0, BarSlot);
            Assert.AreEqual(HotkeyEntry.TypeItem, entry.Type, "tipo");
            Assert.AreEqual(Potion, entry.Id, "id");
            // 0x0B21: aba 0, o slot, item, id e quantidade 0 (o total vem do inventário).
            AssertSent(Hex("210B" + Le16(0) + Le16(BarSlot) + $"{HotkeyEntry.TypeItem:X2}" + Le(Potion) + Le16(0)));
            Assert.AreEqual("20", _hotbar.View.SlotAt(BarSlot).LevelLabel.text, "o slot mostra o total");
            Assert.AreEqual(20, Amount(PotionIndex), "o item continua no inventário");
            Assert.IsFalse(_root.Dialogs.IsOpen, "não é um descarte");
        }
    }
}
