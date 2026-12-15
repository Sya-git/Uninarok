using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Unity.Collections;
using Uninarok.ClientData;
using Uninarok.Map;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.Units.Editor;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0027 FR-1 a FR-7, FR-10, FR-11 (PLAN-0027 4.6, 6): a janela Equipamentos com um UiRoot de verdade e a sessão em jogo
    // pela conexão simulada, sem servidor. Os primeiros casos usam a vista sozinha; os últimos, o EquipmentBinder.
    public class EquipmentViewPlayTests : InputTestFixture
    {
        const uint Knife = 1201, Bow = 1701, Hat = 5001, CostumeHat = 19500, Ring = 2601;
        const ushort KnifeIndex = 3, RingIndex = 4;
        const byte ArmorType = 4, WeaponType = 5;
        const string TargetClass = "equip-slot--target", TabClass = "equip-tab";
        const string PositionKey = "Uninarok.UI.Window.equipment";

        static uint Mask(EquipSlot slot) => EquipSlots.Mask(slot);
        static uint BothHands => Mask(EquipSlot.HandRight) | Mask(EquipSlot.HandLeft);
        static uint Accessory => Mask(EquipSlot.AccLeft) | Mask(EquipSlot.AccRight);

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        sealed class MemoryPrefs : IEquipmentPrefs
        {
            public int Tab { get; set; }
            public bool Collapsed { get; set; }
        }

        sealed class MemoryInventoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        GameObject _go;
        UiRoot _root;
        WorldSession _session;
        NetworkFlow _flow;
        FakeNetworkClient _client;
        InputActionAsset _actions;
        EquipmentView _view;
        EquipmentWindowModel _model;
        EquipmentPortrait _portrait;
        ItemTableAsset _itemTable;
        string _savedPosition;
        readonly List<string> _events = new List<string>();
        readonly List<Object> _created = new List<Object>();
        readonly List<GameObject> _objects = new List<GameObject>();

        public override void Setup()
        {
            base.Setup();
            _savedPosition = PlayerPrefs.HasKey(PositionKey) ? PlayerPrefs.GetString(PositionKey) : null;
            PlayerPrefs.DeleteKey(PositionKey);

            BuildUi();
            BuildSession();
            _itemTable = Make<ItemTableAsset>(t => t.Records = new[]
            {
                Record(Knife, "Faca", 3), Record(Bow, "Arco"), Record(Hat, "Chapéu"), Record(CostumeHat, "Chapéu de Visual"),
                Record(Ring, "Anel"),
            });
            _events.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDownEquipment()
        {
            // Primeiro os binders, que leem a sessão a cada frame.
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return null;
            _portrait?.Dispose();
            _portrait = null;
            _view = null;
            _session.Dispose();
            _flow.Dispose();
            if (_actions != null) Object.Destroy(_actions);
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            if (_savedPosition != null) PlayerPrefs.SetString(PositionKey, _savedPosition);
            else PlayerPrefs.DeleteKey(PositionKey);
            PlayerPrefs.Save();
        }

        // ---- montagem ----

        static ItemTableAsset.Record Record(uint id, string name, byte slots = 0) =>
            new ItemTableAsset.Record { Id = id, Name = name, Slots = slots, Icon = -1, UnidentifiedIcon = -1 };

        T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(asset);
            _created.Add(asset);
            return asset;
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        void BuildUi()
        {
            _go = new GameObject("Equipment UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = Load<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _go.AddComponent<UiRoot>();
            _root.settings = Make<UiSettings>();
            _root.skin = Load<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = Load<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = Load<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = Load<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _go.SetActive(true);
        }

        // A sessão em jogo, com o próprio personagem num mapa: sem isso os pedidos não saem.
        void BuildSession()
        {
            _client = new FakeNetworkClient();
            var clock = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _session = new WorldSession(_client, _flow, new ServerClock(clock), Make<WorldSettings>());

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

        void Store(ushort index, uint id, uint location, uint wornAt = 0, byte type = ArmorType, byte refine = 0) =>
            _session.Inventory.Store(new InventoryItem(index, id, type, 1, refine: refine, location: location, wornAt: wornAt));

        // A vista sozinha, aberta, com os eventos anotados em _events.
        IEnumerator OpenView(MemoryPrefs prefs = null, EquipmentSkin skin = null)
        {
            _view = new EquipmentView(_root, skin != null ? skin : Load<EquipmentSkin>("Assets/Data/UI/EquipmentSkin.asset"),
                Load<StyleSheet>("Assets/UI/Equipment/Equipment.uss"),
                Load<VisualTreeAsset>("Assets/UI/Equipment/EquipmentWindow.uxml"), null, new ItemDatabase(_itemTable));
            _root.Windows.Add(_view.Window, new Vector2(10f, 10f));
            _model = new EquipmentWindowModel(prefs ?? new MemoryPrefs());
            _view.Bind(_model, _session.Inventory, _session.Attributes);
            _root.Windows.Open(_view.Window);
            yield return Frames();
        }

        // Os eventos de interação: assinados à parte, para os casos de exibição não dependerem deles.
        void RecordRequests()
        {
            _view.UnequipRequested += index => _events.Add("unequip " + index);
            _view.DescriptionRequested += index => _events.Add("description " + index);
            _view.EquipRequested += (index, slot) => _events.Add("equip " + index + " " + slot);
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

        void EquipAck(int index, uint location, int result) =>
            _client.Deliver(new EQUIP_ITEM_ACK(Hex(Le16(index) + Le(location) + Le16(0) + $"{result:X2}")));

        void UnequipAck(int index, uint location, int result) =>
            _client.Deliver(new UNEQUIP_ITEM_ACK(Hex(Le16(index) + Le(location) + $"{result:X2}")));

        void AssertSent(params byte[][] expected)
        {
            Assert.AreEqual(expected.Length, _client.Sent.Count, "pacotes enviados");
            for (int i = 0; i < expected.Length; i++) CollectionAssert.AreEqual(expected[i], _client.Sent[i].Bytes);
            _client.ClearRecords();
        }

        // ---- ponteiro ----

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: os eventos vão direto ao elemento.
        static void Down(VisualElement element, Vector2 at, int button = 0, int clicks = 1)
        {
            var mouse = new Event { type = EventType.MouseDown, button = button, clickCount = clicks, mousePosition = at };
            using PointerDownEvent down = PointerDownEvent.GetPooled(mouse);
            down.target = element;
            element.SendEvent(down);
        }

        static void Move(VisualElement element, Vector2 at)
        {
            var mouse = new Event { type = EventType.MouseDrag, button = 0, mousePosition = at };
            using PointerMoveEvent move = PointerMoveEvent.GetPooled(mouse);
            move.target = element;
            element.SendEvent(move);
        }

        static void Up(VisualElement element, Vector2 at, int button = 0, int clicks = 1)
        {
            var mouse = new Event { type = EventType.MouseUp, button = button, clickCount = clicks, mousePosition = at };
            using PointerUpEvent up = PointerUpEvent.GetPooled(mouse);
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

        VisualElement Ghost => _root.Overlay.Q("icon-drag-ghost");

        // Uma origem de arrasto igual à de um slot do inventário: o mesmo UiIconDrag e o mesmo payload.
        VisualElement DragSource(ushort index, uint itemId)
        {
            var source = new VisualElement { name = "drag-source-" + index };
            source.style.position = Position.Absolute;
            source.style.right = 10f;
            source.style.bottom = 10f;
            source.style.width = 24f;
            source.style.height = 24f;
            _root.HudLayer.Add(source);
            var payload = new ItemDragPayload { Index = index, ItemId = itemId };
            _root.Drag.MakeDraggable(source, () => (null, payload));
            return source;
        }

        // Começa o arrasto e para sobre o ponto, sem soltar.
        IEnumerator StartDrag(VisualElement source, Vector2 to)
        {
            Down(source, source.worldBound.center);
            Move(source, to);
            yield return Frames();
            _view?.Refresh();
            yield return Frames();
        }

        IEnumerator DropAt(Vector2 at)
        {
            Up(Ghost, at);
            yield return Frames();
            _view?.Refresh();
            yield return Frames();
        }

        IEnumerator Drag(VisualElement source, Vector2 to)
        {
            yield return StartDrag(source, to);
            yield return DropAt(to);
        }

        static bool IsShown(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        static string NameIn(EquipmentView view, EquipSlot slot) => view.SlotAt(slot).NameLabel.text;

        // ---- exibição (T4.4) ----

        // FR-2: refino e encaixes no nome, na mão direita.
        [UnityTest]
        public IEnumerator Knife_Plus7WithThreeSlots_ShowsInTheRightHandOnly()
        {
            Store(KnifeIndex, Knife, Mask(EquipSlot.HandRight), Mask(EquipSlot.HandRight), WeaponType, refine: 7);
            yield return OpenView();

            Assert.AreEqual("+7 Faca [3]", NameIn(_view, EquipSlot.HandRight));
            for (int i = 0; i < EquipSlots.Count; i++)
            {
                if ((EquipSlot)i != EquipSlot.HandRight) Assert.IsEmpty(NameIn(_view, (EquipSlot)i), ((EquipSlot)i).ToString());
            }
        }

        // FR-4: o arco aparece nas duas mãos.
        [UnityTest]
        public IEnumerator TwoHandedItem_ShowsInBothHands()
        {
            Store(KnifeIndex, Bow, BothHands, BothHands, WeaponType);
            yield return OpenView();

            Assert.AreEqual("Arco", NameIn(_view, EquipSlot.HandRight));
            Assert.AreEqual("Arco", NameIn(_view, EquipSlot.HandLeft));
        }

        // FR-1, FR-2, FR-3: só duas abas, e um EquipSlotView de cada slot.
        [UnityTest]
        public IEnumerator Window_HasOnlyTheTwoTabs_AndOneViewPerSlot()
        {
            yield return OpenView();

            Assert.AreEqual(2, _view.Window.Query(className: TabClass).ToList().Count, "abas");
            Assert.AreNotSame(_view.TabHeader(0), _view.TabHeader(1));
            Assert.AreEqual(0, _view.Window.Query<TextElement>().Where(t => t.text == "Título" || t.text == "Dano").ToList().Count);

            List<EquipSlotView> slots = _view.Window.Query<EquipSlotView>().ToList();
            Assert.AreEqual(EquipSlots.Count, slots.Count);
            for (int i = 0; i < EquipSlots.Count; i++) Assert.AreEqual((EquipSlot)i, _view.SlotAt((EquipSlot)i).Slot);
        }

        // FR-3: o chapéu de visual aparece só na aba Especial.
        [UnityTest]
        public IEnumerator CostumeHat_ShowsOnlyOnTheSpecialTab()
        {
            Store(KnifeIndex, CostumeHat, Mask(EquipSlot.CostumeHeadTop), Mask(EquipSlot.CostumeHeadTop));
            yield return OpenView();

            Assert.IsFalse(IsShown(_view.SlotAt(EquipSlot.CostumeHeadTop)), "aba Equip");
            Assert.IsEmpty(NameIn(_view, EquipSlot.HeadTop));

            yield return Click(_view.TabHeader(1));
            Assert.AreEqual(1, _model.Tab);
            Assert.IsTrue(IsShown(_view.SlotAt(EquipSlot.CostumeHeadTop)));
            Assert.IsFalse(IsShown(_view.SlotAt(EquipSlot.HeadTop)));
            Assert.AreEqual("Chapéu de Visual", NameIn(_view, EquipSlot.CostumeHeadTop));
        }

        // FR-1, FR-3: o fundo é o da aba.
        [UnityTest]
        public IEnumerator Background_FollowsTheTab()
        {
            var texture = new Texture2D(8, 8);
            _created.Add(texture);
            Sprite equip = Sprite.Create(texture, new Rect(0, 0, 8, 8), Vector2.zero);
            Sprite special = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.zero);
            _created.Add(equip);
            _created.Add(special);
            yield return OpenView(skin: Make<EquipmentSkin>(s => { s.Background = equip; s.SpecialBackground = special; }));

            Assert.AreSame(equip, _view.Background.resolvedStyle.backgroundImage.sprite);
            yield return Click(_view.TabHeader(1));
            Assert.AreSame(special, _view.Background.resolvedStyle.backgroundImage.sprite);
            yield return Click(_view.TabHeader(0));
            Assert.AreSame(equip, _view.Background.resolvedStyle.backgroundImage.sprite);
        }

        // FR-1: minimizar deixa o título; restaurar volta.
        [UnityTest]
        public IEnumerator Minimize_HidesTheContent_AndRestores()
        {
            yield return OpenView();
            Button minimize = _view.Window.Q<Button>("window-minimize");

            yield return Click(minimize);
            Assert.IsTrue(_model.Collapsed);
            Assert.IsTrue(_view.Window.Collapsed);
            Assert.AreEqual(DisplayStyle.None, _view.Window.Content.resolvedStyle.display);

            yield return Click(minimize);
            Assert.IsFalse(_model.Collapsed);
            Assert.AreEqual(DisplayStyle.Flex, _view.Window.Content.resolvedStyle.display);
        }

        // FR-11: a vista abre no estado lembrado.
        [UnityTest]
        public IEnumerator RememberedTabAndMinimized_AreApplied()
        {
            yield return OpenView(new MemoryPrefs { Tab = 1, Collapsed = true });

            Assert.IsTrue(_view.Window.Collapsed);
            yield return Click(_view.Window.Q<Button>("window-minimize"));
            Assert.IsTrue(IsShown(_view.SlotAt(EquipSlot.CostumeHeadTop)));
            Assert.IsFalse(IsShown(_view.SlotAt(EquipSlot.HeadTop)));
        }

        // FR-7: o que o servidor confirma aparece sem reabrir.
        [UnityTest]
        public IEnumerator ServerConfirmation_UpdatesTheSlot()
        {
            Store(KnifeIndex, Knife, Mask(EquipSlot.HandRight), type: WeaponType);
            yield return OpenView();
            Assert.IsEmpty(NameIn(_view, EquipSlot.HandRight));

            EquipAck(KnifeIndex, Mask(EquipSlot.HandRight), 0);
            _view.Refresh();
            Assert.AreEqual("Faca [3]", NameIn(_view, EquipSlot.HandRight));

            UnequipAck(KnifeIndex, Mask(EquipSlot.HandRight), 0);
            _view.Refresh();
            Assert.IsEmpty(NameIn(_view, EquipSlot.HandRight));
        }

        // FR-10, FR-12: a caixa nasce desmarcada e segue o servidor sem devolver o pedido; o botão do rodapé avisa o clique.
        [UnityTest]
        public IEnumerator Footer_ShowEquipStartsUnchecked_AndBonusButtonRaisesBonusClicked()
        {
            yield return OpenView();
            _view.ShowEquipChanged += value => _events.Add("show " + value);
            _view.BonusClicked += () => _events.Add("bonus");
            Assert.IsFalse(_view.ShowEquipToggle.value);

            _client.Deliver(new CONFIG_NOTIFY(Hex("01")));
            _view.Refresh();
            yield return Frames();
            Assert.IsTrue(_view.ShowEquipToggle.value, "o que o servidor disse");
            Assert.IsEmpty(_events, "sem eco para o servidor");

            _view.ShowEquipToggle.value = false;
            yield return Frames();
            CollectionAssert.AreEqual(new[] { "show False" }, _events);

            _events.Clear();
            Assert.AreEqual("Bônus de Equip", _view.BonusButton.tooltip);
            yield return Click(_view.BonusButton);
            CollectionAssert.AreEqual(new[] { "bonus" }, _events);
        }

        // FR-12: o UI Toolkit em execução não desenha o tooltip; o texto aparece junto do ponteiro e some com o rodapé.
        [UnityTest]
        public IEnumerator BonusButtonTooltip_ShowsOnHover_AndHidesWithTheFooter()
        {
            yield return OpenView();
            Assert.IsFalse(IsShown(_view.Tooltip));

            Move(_view.BonusButton, _view.BonusButton.worldBound.center);
            yield return Frames();
            Assert.IsTrue(IsShown(_view.Tooltip));
            Assert.AreEqual("Bônus de Equip", _view.Tooltip.text);

            yield return Click(_view.Window.Q<Button>("window-minimize"));
            Assert.IsFalse(IsShown(_view.Tooltip));
        }

        // ---- interação (T4.5) ----

        // FR-6: duplo clique desequipa; um clique só e slot vazio não pedem nada.
        [Ignore("pending T4.5")]
        [UnityTest]
        public IEnumerator DoubleClick_AsksUnequip()
        {
            Store(KnifeIndex, Knife, Mask(EquipSlot.HandRight), Mask(EquipSlot.HandRight), WeaponType);
            yield return OpenView();
            RecordRequests();

            yield return Click(_view.SlotAt(EquipSlot.HandRight));
            yield return Click(_view.SlotAt(EquipSlot.HandLeft), times: 2);
            Assert.IsEmpty(_events);

            yield return Frames(40);
            yield return Click(_view.SlotAt(EquipSlot.HandRight), times: 2);
            CollectionAssert.AreEqual(new[] { "unequip 3" }, _events);
        }

        // FR-6: botão direito pede a descrição.
        [Ignore("pending T4.5")]
        [UnityTest]
        public IEnumerator RightClick_AsksDescription()
        {
            Store(KnifeIndex, Knife, Mask(EquipSlot.HandRight), Mask(EquipSlot.HandRight), WeaponType);
            yield return OpenView();
            RecordRequests();

            yield return Click(_view.SlotAt(EquipSlot.HandLeft), button: 1);
            yield return Click(_view.SlotAt(EquipSlot.HandRight), button: 1);
            CollectionAssert.AreEqual(new[] { "description 3" }, _events);
        }

        // FR-6: soltar num slot que serve pede para vestir naquele slot.
        [Ignore("pending T4.5")]
        [UnityTest]
        public IEnumerator DropFromInventory_AsksEquipAtThatSlot()
        {
            Store(RingIndex, Ring, Accessory);
            yield return OpenView();
            RecordRequests();
            VisualElement source = DragSource(RingIndex, Ring);
            yield return Frames();

            yield return Drag(source, _view.SlotAt(EquipSlot.AccRight).worldBound.center);
            yield return Drag(source, _view.SlotAt(EquipSlot.AccLeft).worldBound.center);
            CollectionAssert.AreEqual(new[] { "equip 4 AccRight", "equip 4 AccLeft" }, _events);
        }

        // FR-6: com o arrasto em andamento, os slots em que o item cabe ficam destacados; o destaque some ao soltar.
        [Ignore("pending T4.5")]
        [UnityTest]
        public IEnumerator Drag_HighlightsTheSlotsThatAccept_UntilReleased()
        {
            Store(RingIndex, Ring, Accessory);
            yield return OpenView();
            VisualElement source = DragSource(RingIndex, Ring);
            yield return Frames();
            Vector2 over = _view.SlotAt(EquipSlot.HeadTop).worldBound.center;

            yield return StartDrag(source, over);
            for (int i = 0; i < EquipSlots.Count; i++)
            {
                var slot = (EquipSlot)i;
                Assert.AreEqual(slot == EquipSlot.AccLeft || slot == EquipSlot.AccRight,
                    _view.SlotAt(slot).ClassListContains(TargetClass), slot.ToString());
            }

            yield return DropAt(over);
            Assert.AreEqual(0, _view.Window.Query(className: TargetClass).ToList().Count, "depois de soltar");

            // Solto fora da janela (cancelado) também apaga.
            Vector2 outside = _root.HudLayer.layout.size - new Vector2(60f, 60f);
            yield return Drag(source, outside);
            Assert.AreEqual(0, _view.Window.Query(className: TargetClass).ToList().Count, "cancelado");
        }

        // FR-6, FR-7: slot que não serve não pede nada, e a recusa do servidor não muda o slot.
        [Ignore("pending T4.5")]
        [UnityTest]
        public IEnumerator Refusal_ChangesNothing()
        {
            Store(RingIndex, Ring, Accessory);
            yield return OpenView();
            RecordRequests();
            VisualElement source = DragSource(RingIndex, Ring);
            yield return Frames();

            yield return Drag(source, _view.SlotAt(EquipSlot.HeadTop).worldBound.center);
            Assert.IsEmpty(_events, "o anel não cabe na cabeça");

            yield return Drag(source, _view.SlotAt(EquipSlot.AccLeft).worldBound.center);
            EquipAck(RingIndex, Mask(EquipSlot.AccLeft), 1);
            _view.Refresh();
            yield return Frames();
            Assert.IsEmpty(NameIn(_view, EquipSlot.AccLeft));
        }

        // ---- binder (T4.6) ----

        EquipmentBinder StartBinder(IEquipmentPrefs prefs = null, InventoryBinder inventory = null, Func<bool> hotkeys = null,
            EquipmentPortrait portrait = null)
        {
            if (_actions == null)
            {
                _actions = Object.Instantiate(Load<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
                _actions.FindActionMap("World").Enable();
            }

            var go = new GameObject("Equipment Binder");
            go.SetActive(false);
            _objects.Add(go);
            var binder = go.AddComponent<EquipmentBinder>();
            binder.Root = _root;
            binder.Inventory = inventory;
            binder.Style = Load<StyleSheet>("Assets/UI/Equipment/Equipment.uss");
            binder.Skin = Load<EquipmentSkin>("Assets/Data/UI/EquipmentSkin.asset");
            binder.WindowTree = Load<VisualTreeAsset>("Assets/UI/Equipment/EquipmentWindow.uxml");
            binder.UseSources(_session, _actions.FindAction("World/EquipmentWindow"), hotkeys ?? (() => true),
                prefs ?? new MemoryPrefs(), new ItemDatabase(_itemTable));
            if (portrait != null) binder.UsePortrait(portrait);
            go.SetActive(true);
            return binder;
        }

        InventoryBinder StartInventoryBinder()
        {
            var go = new GameObject("Inventory Binder");
            go.SetActive(false);
            _objects.Add(go);
            var binder = go.AddComponent<InventoryBinder>();
            binder.Root = _root;
            binder.Style = Load<StyleSheet>("Assets/UI/Inventory/Inventory.uss");
            binder.DescriptionTree = Load<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionWindow.uxml");
            binder.DescriptionLineTree = Load<VisualTreeAsset>("Assets/UI/Inventory/ItemDescriptionLine.uxml");
            binder.Skin = Load<InventorySkin>("Assets/Data/UI/InventorySkin.asset");
            binder.UseSources(_session, null, () => true, new MemoryInventoryPrefs(), new ItemDatabase(_itemTable));
            go.SetActive(true);
            return binder;
        }

        List<UiWindow> OpenWindows() => _root.HudLayer.panel.visualTree.Query<UiWindow>().Where(w => w.IsOpen).ToList();

        // FR-1: abre e fecha.
        [Ignore("pending T4.6")]
        [UnityTest]
        public IEnumerator ToggleWindow_OpensAndCloses()
        {
            EquipmentBinder binder = StartBinder();
            yield return Frames();

            binder.ToggleWindow();
            yield return Frames();
            Assert.IsTrue(binder.View.Window.IsOpen);
            Assert.AreEqual("equipment", binder.View.Window.Id);

            binder.ToggleWindow();
            yield return Frames();
            Assert.IsFalse(binder.View.Window.IsOpen);
        }

        // FR-6, FR-10: os pedidos da vista vão ao servidor.
        [Ignore("pending T4.6")]
        [UnityTest]
        public IEnumerator ViewRequests_AreSentToTheServer()
        {
            Store(KnifeIndex, Knife, Mask(EquipSlot.HandRight), Mask(EquipSlot.HandRight), WeaponType);
            Store(RingIndex, Ring, Accessory);
            EquipmentBinder binder = StartBinder();
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();
            _view = binder.View;

            yield return Click(_view.SlotAt(EquipSlot.HandRight), times: 2);
            AssertSent(Hex("AB00" + Le16(KnifeIndex)));

            VisualElement source = DragSource(RingIndex, Ring);
            yield return Frames();
            yield return Drag(source, _view.SlotAt(EquipSlot.AccRight).worldBound.center);
            AssertSent(Hex("9809" + Le16(RingIndex) + Le(Mask(EquipSlot.AccRight))));

            _view.ShowEquipToggle.value = true;
            yield return Frames();
            AssertSent(Hex("D802" + Le(0) + Le(1)));
            Assert.IsTrue(_view.ShowEquipToggle.value);
        }

        // FR-6: a descrição do item vestido é a janela do inventário.
        [Ignore("pending T4.6")]
        [UnityTest]
        public IEnumerator RightClick_OpensTheItemDescription()
        {
            Store(KnifeIndex, Knife, Mask(EquipSlot.HandRight), Mask(EquipSlot.HandRight), WeaponType);
            InventoryBinder inventory = StartInventoryBinder();
            EquipmentBinder binder = StartBinder(inventory: inventory);
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();

            yield return Click(binder.View.SlotAt(EquipSlot.HandRight), button: 1);
            Assert.IsNotNull(inventory.Description);
            Assert.IsTrue(inventory.Description.Window.IsOpen);
        }

        // FR-11: aba e minimizado valem na janela recriada.
        [Ignore("pending T4.6")]
        [UnityTest]
        public IEnumerator TabAndMinimized_AreRememberedByANewBinder()
        {
            var prefs = new MemoryPrefs();
            EquipmentBinder binder = StartBinder(prefs);
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();
            yield return Click(binder.View.TabHeader(1));
            yield return Click(binder.View.Window.Q<Button>("window-minimize"));
            Assert.AreEqual((1, true), (prefs.Tab, prefs.Collapsed));

            // Como reabrir o jogo: outro UiRoot (o id da janela não se repete num mesmo gerenciador) e outro binder.
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return Frames();
            BuildUi();
            binder = StartBinder(prefs);
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();

            Assert.AreEqual((1, true), (binder.Model.Tab, binder.Model.Collapsed));
            Assert.IsTrue(binder.View.Window.Collapsed);
        }

        // FR-5: o retrato existe só com a janela aberta e acompanha a troca de chapéu.
        [Category("NeedsData")]
        [Ignore("pending T4.6")]
        [UnityTest]
        public IEnumerator Portrait_FollowsTheOwnLook_WhileTheWindowIsOpen()
        {
            var source = AssetDatabaseUnitAssetSource.Create();
            if (source == null || source.Tables == null) Assert.Ignore("o catálogo e as tabelas de composição não estão importados");
            _portrait = new EquipmentPortrait(new UnitLoader(source), null, LayerMask.NameToLayer("UiPortrait"));
            UpsertOwn(headTop: 0);
            EquipmentBinder binder = StartBinder(portrait: _portrait);
            yield return Frames();
            Assert.IsFalse(_portrait.IsOpen, "janela fechada");

            binder.ToggleWindow();
            yield return Frames();
            Assert.IsTrue(_portrait.IsOpen);
            Assert.AreEqual(0, _portrait.View.Look.HeadTop);

            UpsertOwn(headTop: 16);
            yield return Frames();
            Assert.AreEqual(16, _portrait.View.Look.HeadTop);

            binder.ToggleWindow();
            yield return Frames();
            Assert.IsFalse(_portrait.IsOpen);
        }

        void UpsertOwn(ushort headTop)
        {
            var look = new EntityLook { Job = (short)PlayerJob.JOB_NOVICE, HairStyle = 1, HeadTop = headTop };
            _session.Model.Upsert(_session.Model.OwnId, EntityKind.Player, in look, 150, 10, 10, UninarokDirection.South,
                HeadDirection.Straight, EntityState.Standing);
        }

        // ---- tecla (T7.2) ----

        // No InputTestFixture só há um quadro de input quando o teste pede.
        static IEnumerator InputFrame()
        {
            InputSystem.Update();
            yield return null;
        }

        IEnumerator Tap(ButtonControl key, ButtonControl modifier = null)
        {
            if (modifier != null)
            {
                Press(modifier);
                yield return InputFrame();
            }
            Press(key);
            yield return null;
            yield return InputFrame();
            Release(key);
            yield return InputFrame();
            if (modifier == null) yield break;
            Release(modifier);
            yield return InputFrame();
        }

        // FR-1: Alt+Q abre e fecha só Equipamentos; Q sozinho e atalhos não permitidos não abrem.
        [Ignore("pending T7.2")]
        [UnityTest]
        public IEnumerator AltQ_OpensAndClosesOnlyTheEquipmentWindow()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            bool allowed = true;
            EquipmentBinder binder = StartBinder(hotkeys: () => allowed);
            yield return Frames();

            yield return Tap(keyboard.qKey);
            Assert.IsEmpty(OpenWindows(), "Q sem modificador");

            allowed = false;
            yield return Tap(keyboard.qKey, keyboard.leftAltKey);
            Assert.IsEmpty(OpenWindows(), "atalhos não permitidos");

            allowed = true;
            yield return Tap(keyboard.qKey, keyboard.leftAltKey);
            CollectionAssert.AreEqual(new[] { binder.View.Window }, OpenWindows());

            yield return Tap(keyboard.qKey, keyboard.leftAltKey);
            Assert.IsEmpty(OpenWindows());
        }
    }
}
