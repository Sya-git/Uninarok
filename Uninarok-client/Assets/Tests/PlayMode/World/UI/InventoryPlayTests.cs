using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0026 FR-1, FR-3, FR-5, FR-8 a FR-13, FR-15 (PLAN-0026 4.6, 4.7, 6): a janela de inventário com um UiRoot de verdade e a sessão
    // sem servidor.
    public class InventoryPlayTests : InputTestFixture
    {
        const uint Potion = 501, Knife = 1201;
        const ushort PotionIndex = 2, KnifeIndex = 3;
        const byte Healing = 0, Weapon = 5;

        sealed class MemoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        GameObject _go;
        UiRoot _root;
        UiSettings _uiSettings;
        WorldSettings _worldSettings;
        NetworkFlow _flow;
        WorldSession _session;
        ItemTableAsset _itemTable;
        InventoryView _view;
        InventoryWindowModel _model;
        GameObject _binderObject;
        InputActionAsset _actions;
        readonly List<string> _events = new List<string>();

        public override void Setup()
        {
            base.Setup();
            _go = new GameObject("Inventory UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _go.AddComponent<UiRoot>();
            _uiSettings = ScriptableObject.CreateInstance<UiSettings>();
            _root.settings = _uiSettings;
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _go.SetActive(true);

            var client = new FakeNetworkClient();
            var clock = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(client, clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _worldSettings = ScriptableObject.CreateInstance<WorldSettings>();
            _session = new WorldSession(client, _flow, new ServerClock(clock), _worldSettings);

            _itemTable = ScriptableObject.CreateInstance<ItemTableAsset>();
            _itemTable.Records = new[]
            {
                new ItemTableAsset.Record { Id = Potion, Name = "Poção Vermelha", Icon = -1, UnidentifiedIcon = -1 },
                new ItemTableAsset.Record
                {
                    Id = Knife, Name = "Faca", UnidentifiedName = "Adaga", Slots = 3, Icon = -1, UnidentifiedIcon = -1,
                },
            };
            _events.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDownInventory()
        {
            Object.Destroy(_go);
            if (_binderObject != null) Object.Destroy(_binderObject);
            if (_actions != null) Object.Destroy(_actions);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            Object.Destroy(_uiSettings);
            Object.Destroy(_worldSettings);
            Object.Destroy(_itemTable);
        }

        // O InventoryBinder de verdade, com a ação do asset do jogo e as fontes dos testes.
        InventoryBinder StartBinder()
        {
            _actions = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _actions.FindActionMap("World").Enable();

            _binderObject = new GameObject("Inventory Binder");
            _binderObject.SetActive(false);
            var binder = _binderObject.AddComponent<InventoryBinder>();
            binder.Root = _root;
            binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Inventory.uss");
            binder.Skin = AssetDatabase.LoadAssetAtPath<InventorySkin>("Assets/Data/UI/InventorySkin.asset");
            binder.UseSources(_session, _actions.FindAction("World/InventoryWindow"), () => true, new MemoryPrefs(),
                new ItemDatabase(_itemTable));
            _binderObject.SetActive(true);
            return binder;
        }

        // No InputTestFixture só há um quadro de input quando o teste pede: sem isto a tecla seguiria "apertada neste quadro".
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

        InventoryView NewView(ItemDatabase items)
        {
            var view = new InventoryView(_root, AssetDatabase.LoadAssetAtPath<InventorySkin>("Assets/Data/UI/InventorySkin.asset"),
                AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Inventory.uss"), null, items);
            _root.Windows.Add(view.Window, new Vector2(10f, 10f));
            return view;
        }

        // A janela aberta, com os eventos anotados em _events.
        IEnumerator OpenView()
        {
            _view = NewView(new ItemDatabase(_itemTable));
            _view.Activated += index => _events.Add("use " + index);
            _view.DescriptionRequested += index => _events.Add("description " + index);
            _view.IdentifyRequested += index => _events.Add("identify " + index);
            _view.DroppedOnGround += index => _events.Add("ground " + index);
            _view.FavoriteRequested += (index, favorite) => _events.Add("favorite " + index + " " + favorite);
            _model = new InventoryWindowModel(new MemoryPrefs());
            _view.Bind(_model, _session.Inventory, _session.Status);
            _root.Windows.Open(_view.Window);
            yield return Frames();
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: os eventos vão direto ao elemento.
        static void Down(VisualElement element, Vector2 at, int button = 0, int clicks = 1,
            EventModifiers modifiers = EventModifiers.None)
        {
            var mouse = new Event
            {
                type = EventType.MouseDown, button = button, clickCount = clicks, mousePosition = at, modifiers = modifiers,
            };
            using PointerDownEvent down = PointerDownEvent.GetPooled(mouse);
            down.target = element;
            element.SendEvent(down);
        }

        static void Move(VisualElement element, Vector2 at, EventType type = EventType.MouseMove)
        {
            var mouse = new Event { type = type, button = 0, mousePosition = at };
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

        static IEnumerator Click(VisualElement element, int button = 0, int times = 1,
            EventModifiers modifiers = EventModifiers.None)
        {
            Vector2 at = element.worldBound.center;
            for (int i = 1; i <= times; i++)
            {
                Down(element, at, button, i, modifiers);
                Up(element, at, button, i);
            }
            yield return Frames();
        }

        VisualElement Ghost => _root.Overlay.Q("icon-drag-ghost");

        // Arrasta com o botão esquerdo até o ponto do painel; depois do limiar quem recebe o ponteiro é o fantasma.
        IEnumerator Drag(VisualElement source, Vector2 to)
        {
            Down(source, source.worldBound.center);
            Move(source, to, EventType.MouseDrag);
            yield return Frames();
            VisualElement receiver = Ghost.resolvedStyle.display == DisplayStyle.Flex ? Ghost : source;
            Up(receiver, to);
            yield return Frames();
        }

        bool TooltipShown => _view.Tooltip.resolvedStyle.display == DisplayStyle.Flex;

        // FR-8: nome e, em empilhável, quantidade; refino e encaixes no nome; slot vazio e janela fechada não mostram.
        [UnityTest]
        public IEnumerator Tooltip_ShowsFullName_AndAmountOfStacks()
        {
            _session.Inventory.Store(new InventoryItem(PotionIndex, Potion, Healing, 20));
            _session.Inventory.Store(new InventoryItem(KnifeIndex, Knife, Weapon, 1, refine: 7, location: 2));
            yield return OpenView();

            Move(_view.SlotAt(0), _view.SlotAt(0).worldBound.center);
            yield return Frames();
            Assert.IsTrue(TooltipShown);
            Assert.AreEqual("Poção Vermelha: 20", _view.Tooltip.text);

            Move(_view.SlotAt(1), _view.SlotAt(1).worldBound.center);
            yield return Frames();
            Assert.IsFalse(TooltipShown, "slot vazio");

            _model.SelectTab(InventoryTab.Equip);
            _view.Refresh();
            yield return Frames();
            Move(_view.SlotAt(0), _view.SlotAt(0).worldBound.center);
            yield return Frames();
            Assert.IsTrue(TooltipShown);
            Assert.AreEqual("+7 Faca [3]", _view.Tooltip.text);

            _root.Windows.Close(_view.Window);
            yield return Frames();
            Assert.IsFalse(TooltipShown, "janela fechada");
        }

        // FR-9, FR-10: duplo clique usa ou equipa; botão direito pede a descrição; um clique só não faz nada.
        [UnityTest]
        public IEnumerator DoubleClick_Activates_AndRightClickAsksDescription()
        {
            _session.Inventory.Store(new InventoryItem(PotionIndex, Potion, Healing, 20));
            yield return OpenView();

            yield return Click(_view.SlotAt(0));
            Assert.IsEmpty(_events);

            yield return Frames(40);
            yield return Click(_view.SlotAt(0), times: 2);
            CollectionAssert.AreEqual(new[] { "use 2" }, _events);

            _events.Clear();
            yield return Click(_view.SlotAt(0), button: 1);
            yield return Click(_view.SlotAt(1), button: 1);
            yield return Click(_view.SlotAt(1), times: 2);
            CollectionAssert.AreEqual(new[] { "description 2" }, _events);
        }

        // FR-15: Ctrl + botão direito identifica só o que não é identificado.
        [UnityTest]
        public IEnumerator CtrlRightClick_AsksIdentify_OnlyWhenUnidentified()
        {
            _session.Inventory.Store(new InventoryItem(KnifeIndex, Knife, Weapon, 1, identified: false, location: 2));
            _session.Inventory.Store(new InventoryItem(4, Knife, Weapon, 1, location: 2));
            yield return OpenView();
            _model.SelectTab(InventoryTab.Equip);
            _view.Refresh();
            yield return Frames();

            yield return Click(_view.SlotAt(0), button: 1, modifiers: EventModifiers.Control);
            yield return Click(_view.SlotAt(1), button: 1, modifiers: EventModifiers.Control);
            yield return Click(_view.SlotAt(0), button: 1);

            CollectionAssert.AreEqual(new[] { "identify 3", "description 4", "description 3" }, _events);
        }

        // FR-11, FR-13: a aba Fav favorita, as outras desfavoritam, e fora da interface larga no chão.
        [UnityTest]
        public IEnumerator Drag_ToTabsChangesFavorite_AndOutsideDropsOnGround()
        {
            _session.Inventory.Store(new InventoryItem(PotionIndex, Potion, Healing, 20));
            _session.Inventory.Store(new InventoryItem(KnifeIndex, Knife, Weapon, 1, favorite: true, location: 2));
            yield return OpenView();
            Vector2 outside = _root.HudLayer.layout.size - new Vector2(10f, 10f);
            VisualElement fav = _view.TabHeader(InventoryTab.Fav), etc = _view.TabHeader(InventoryTab.Etc);

            yield return Drag(_view.SlotAt(0), fav.worldBound.center);
            CollectionAssert.AreEqual(new[] { "favorite 2 True" }, _events);

            _events.Clear();
            yield return Drag(_view.SlotAt(0), etc.worldBound.center);      // não favorito: a aba recusa
            yield return Drag(_view.SlotAt(0), _view.WeightLabel.worldBound.center);   // outra parte da interface
            yield return Drag(_view.SlotAt(1), outside);                    // slot vazio
            Assert.IsEmpty(_events);

            yield return Drag(_view.SlotAt(0), outside);
            CollectionAssert.AreEqual(new[] { "ground 2" }, _events);
            Assert.AreEqual(InventoryTab.Item, _model.Tab, "arrastar não troca de aba");

            _model.SelectTab(InventoryTab.Fav);
            _view.Refresh();
            yield return Frames();
            _events.Clear();
            yield return Drag(_view.SlotAt(0), fav.worldBound.center);      // já favorito
            yield return Drag(_view.SlotAt(0), etc.worldBound.center);
            CollectionAssert.AreEqual(new[] { "favorite 3 False" }, _events);
        }

        // FR-1: os dois atalhos abrem e fecham; o E sozinho não.
        [UnityTest]
        public IEnumerator AltE_AndCtrlE_OpenAndCloseTheWindow()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            InventoryBinder binder = StartBinder();
            yield return Frames();

            yield return Tap(keyboard.eKey);
            Assert.IsNull(binder.View, "E sem modificador");

            foreach (ButtonControl modifier in new ButtonControl[] { keyboard.leftAltKey, keyboard.leftCtrlKey })
            {
                yield return Tap(keyboard.eKey, modifier);
                Assert.IsTrue(binder.View.Window.IsOpen, modifier.name + "+E abre");
                yield return Tap(keyboard.eKey, modifier);
                Assert.IsFalse(binder.View.Window.IsOpen, modifier.name + "+E fecha");
            }
        }

        // FR-11, FR-12: pilha pergunta a quantidade; com a trava ligada, arrastar para fora não faz nada.
        [UnityTest]
        public IEnumerator DropOutside_AsksAmount_UnlessLocked()
        {
            _session.Inventory.Store(new InventoryItem(PotionIndex, Potion, Healing, 20));
            InventoryBinder binder = StartBinder();
            yield return Frames();
            binder.Toggle();
            yield return Frames();
            Vector2 outside = _root.HudLayer.layout.size - new Vector2(10f, 10f);

            yield return Drag(binder.View.SlotAt(0), outside);
            Assert.IsTrue(_root.Dialogs.IsOpen, "caixa de quantidade");
            _root.Dialogs.TryEscape();
            yield return Frames();

            binder.Model.ToggleDropLock();
            yield return Drag(binder.View.SlotAt(0), outside);
            Assert.IsFalse(_root.Dialogs.IsOpen, "travado");
        }

        // FR-3, FR-5: 20 poções num slot só, e a grade com o número de slots da fórmula.
        [UnityTest]
        public IEnumerator Grid_ShowsStackAmount_AndKeepsWholeRows()
        {
            OwnInventory inventory = _session.Inventory;
            inventory.Store(new InventoryItem(2, Potion, Healing, 20));
            inventory.Store(new InventoryItem(3, Knife, Weapon, 1));

            InventoryView view = NewView(null);
            var model = new InventoryWindowModel(new MemoryPrefs());
            view.Bind(model, inventory, _session.Status);
            _root.Windows.Open(view.Window);
            yield return null;

            Assert.AreEqual(7 * 4, view.SlotCount, "grade cheia");
            Assert.AreEqual("20", view.SlotAt(0).AmountLabel.text);
            Assert.AreEqual(string.Empty, view.SlotAt(1).AmountLabel.text, "a faca é da aba Equip");
            Assert.AreEqual(4 * 32f, view.Grid.layout.height, 0.5f);
            Assert.AreEqual(7 * 32f, view.Grid.layout.width, 0.5f);
            Assert.AreEqual(view.SlotAt(0).worldBound.yMin, view.SlotAt(6).worldBound.yMin, 0.5f, "7 por linha");
            Assert.Greater(view.SlotAt(7).worldBound.yMin, view.SlotAt(0).worldBound.yMin);

            // 30 itens na aba Item com 7 colunas: 5 linhas, uma fora da vista.
            for (ushort index = 4; index < 33; index++) inventory.Store(new InventoryItem(index, Potion, Healing, 1));
            model.Resize(7, 3);
            model.SelectTab(InventoryTab.Equip);
            view.Refresh();
            Assert.AreEqual(7 * 3, view.SlotCount);
            Assert.AreEqual(string.Empty, view.SlotAt(0).AmountLabel.text, "equipamento não mostra quantidade");
            model.SelectTab(InventoryTab.Item);
            view.Refresh();
            Assert.AreEqual(5 * 7, view.SlotCount, "linhas inteiras para os itens que não cabem");
        }
    }
}
