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
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Data;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0027 FR-12 a FR-14 (PLAN-0027 4.7, 6): a janela Bônus de Equip com um UiRoot de verdade. Os casos da vista usam
    // imagens sintéticas; o do botão passa pelo EquipmentBinder, com a sessão em jogo pela conexão simulada, sem servidor.
    public class EquipBonusViewPlayTests : InputTestFixture
    {
        const string OnClass = "tab--on", OffClass = "tab--off";
        const string ResizeHandle = "equipbonus-resize";
        const string Title = "Bônus de Equip";
        const int BackgroundWidth = 300, BackgroundHeight = 400;

        static readonly string[] SavedKeys =
        {
            "Uninarok.UI.Window.equipment", "Uninarok.UI.Window." + EquipBonusView.WindowId,
        };
        static readonly string[] SavedSizeKeys = { "Uninarok.EquipBonus.Width", "Uninarok.EquipBonus.Height" };

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        sealed class MemoryBonusPrefs : IEquipBonusPrefs
        {
            public int Width { get; set; }
            public int Height { get; set; }
        }

        sealed class MemoryEquipmentPrefs : IEquipmentPrefs
        {
            public int Tab { get; set; }
            public bool Collapsed { get; set; }
        }

        GameObject _go;
        GameObject _binderGo;
        UiRoot _root;
        WorldSession _session;
        NetworkFlow _flow;
        EquipBonusView _view;
        EquipBonusSkin _skin;
        readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        readonly Dictionary<string, int> _savedSizes = new Dictionary<string, int>();
        readonly List<Object> _created = new List<Object>();

        public override void Setup()
        {
            base.Setup();
            _savedPositions.Clear();
            _savedSizes.Clear();
            foreach (string key in SavedKeys)
            {
                if (PlayerPrefs.HasKey(key)) _savedPositions[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            foreach (string key in SavedSizeKeys)
            {
                if (PlayerPrefs.HasKey(key)) _savedSizes[key] = PlayerPrefs.GetInt(key);
                PlayerPrefs.DeleteKey(key);
            }
            BuildUi();
        }

        [UnityTearDown]
        public IEnumerator TearDownBonus()
        {
            // Primeiro o binder, que lê a sessão a cada frame.
            if (_binderGo != null) Object.Destroy(_binderGo);
            _view?.Dispose();
            _view = null;
            Object.Destroy(_go);
            yield return null;
            _session?.Dispose();
            _session = null;
            _flow?.Dispose();
            _flow = null;
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            _skin = null;
            foreach (string key in SavedKeys) PlayerPrefs.DeleteKey(key);
            foreach (string key in SavedSizeKeys) PlayerPrefs.DeleteKey(key);
            foreach (KeyValuePair<string, string> saved in _savedPositions) PlayerPrefs.SetString(saved.Key, saved.Value);
            foreach (KeyValuePair<string, int> saved in _savedSizes) PlayerPrefs.SetInt(saved.Key, saved.Value);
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

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        void BuildUi()
        {
            _go = new GameObject("Equip Bonus UI");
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

        Sprite MakeSprite(int width, int height)
        {
            var texture = new Texture2D(width, height);
            _created.Add(texture);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.zero);
            _created.Add(sprite);
            return sprite;
        }

        EquipBonusSkin Skin() => _skin != null ? _skin : _skin = MakeSkin(BackgroundWidth, BackgroundHeight, 20, 40);

        // Cada aba com a sua imagem, para o teste saber qual foi aplicada.
        EquipBonusSkin MakeSkin(int width, int height, int tabWidth, int tabHeight)
        {
            var skin = Make<EquipBonusSkin>();
            skin.Background = MakeSprite(width, height);
            for (int i = 0; i < EquipBonusView.TabCount; i++)
            {
                skin.TabOn[i] = MakeSprite(tabWidth, tabHeight);
                skin.TabOff[i] = MakeSprite(tabWidth, tabHeight);
            }
            return skin;
        }

        // A vista sozinha, aberta.
        IEnumerator OpenView(IEquipBonusPrefs prefs = null)
        {
            _view = new EquipBonusView(_root, Skin(), _root.skin, Load<StyleSheet>("Assets/UI/Equipment/Equipment.uss"),
                Load<VisualTreeAsset>("Assets/UI/Equipment/EquipBonusWindow.uxml"), prefs ?? new MemoryBonusPrefs());
            // Como o Window do EquipmentView: a vista só monta a janela, quem a põe no gerenciador é o dono.
            if (_view.Window.parent == null) _root.Windows.Add(_view.Window, new Vector2(10f, 10f));
            _root.Windows.Open(_view.Window);
            yield return Frames();
        }

        // ---- ponteiro ----

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: os eventos vão direto ao elemento.
        static void Down(VisualElement element, Vector2 at)
        {
            var mouse = new Event { type = EventType.MouseDown, button = 0, clickCount = 1, mousePosition = at };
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

        static void Up(VisualElement element, Vector2 at)
        {
            var mouse = new Event { type = EventType.MouseUp, button = 0, clickCount = 1, mousePosition = at };
            using PointerUpEvent up = PointerUpEvent.GetPooled(mouse);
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

        static IEnumerator DragBy(VisualElement element, Vector2 delta)
        {
            Vector2 from = element.worldBound.center;
            Down(element, from);
            Move(element, from + delta);
            Up(element, from + delta);
            yield return Frames();
        }

        VisualElement Tab(int index) => _view.Window.Q("tab-" + index);

        Vector2 WindowSize => _view.Window.layout.size;

        void AssertSelected(int selected)
        {
            Assert.AreEqual(selected, _view.SelectedTab);
            for (int i = 0; i < EquipBonusView.TabCount; i++)
            {
                VisualElement tab = Tab(i);
                bool on = i == selected;
                Assert.AreEqual(on, tab.ClassListContains(OnClass), "tab-" + i + " " + OnClass);
                Assert.AreEqual(!on, tab.ClassListContains(OffClass), "tab-" + i + " " + OffClass);
                Assert.AreSame(on ? _skin.TabOn[i] : _skin.TabOff[i], tab.resolvedStyle.backgroundImage.sprite, "imagem de tab-" + i);
            }
        }

        // ---- abas (T6.5) ----

        // FR-13, FR-14: oito abas em coluna, a primeira (Tud) ligada; a janela não minimiza.
        [UnityTest]
        public IEnumerator Window_HasEightVerticalTabs_AndTheFirstStartsOn()
        {
            yield return OpenView();

            Assert.AreEqual(EquipBonusView.WindowId, _view.Window.Id);
            Assert.AreEqual(Title, _view.Window.Q<Label>("window-title").text);
            Assert.IsFalse(_view.Window.ShowMinimize);
            Assert.IsNull(Tab(EquipBonusView.TabCount));
            for (int i = 0; i < EquipBonusView.TabCount; i++)
            {
                Assert.IsNotNull(Tab(i), "tab-" + i);
                if (i == 0) continue;
                Assert.AreEqual(Tab(0).worldBound.x, Tab(i).worldBound.x, 0.5f, "mesma coluna");
                Assert.Greater(Tab(i).worldBound.y, Tab(i - 1).worldBound.y, "uma abaixo da outra");
            }
            AssertSelected(0);
        }

        // FR-14: clicar liga a escolhida e desliga a anterior.
        [UnityTest]
        public IEnumerator ClickingATab_TurnsItOn_AndThePreviousOff()
        {
            yield return OpenView();

            yield return Click(Tab(3));
            AssertSelected(3);
            yield return Click(Tab(7));
            AssertSelected(7);
            yield return Click(Tab(7));
            AssertSelected(7);

            _view.SelectTab(0);
            yield return Frames();
            AssertSelected(0);
        }

        // ---- lista (T6.5) ----

        // FR-13: a lista é rolável e está sempre vazia, em qualquer aba.
        [UnityTest]
        public IEnumerator List_IsAlwaysEmpty()
        {
            yield return OpenView();
            ListView list = _view.Window.Q<ListView>();
            Assert.IsNotNull(list);
            Assert.IsNotNull(list.Q<ScrollView>());
            Assert.IsInstanceOf<Label>(list.makeItem());

            for (int i = 0; i < EquipBonusView.TabCount; i++)
            {
                _view.SelectTab(i);
                yield return Frames();
                Assert.IsNotNull(list.itemsSource, "tab-" + i);
                Assert.AreEqual(0, list.itemsSource.Count, "tab-" + i);
            }
        }

        // ---- redimensionar e lembrar (T6.5) ----

        // FR-13: pela alça do canto, em passos de 1 px, presa entre o mínimo e o máximo.
        [UnityTest]
        public IEnumerator Resize_ByTheCorner_RespectsMinimumAndMaximum()
        {
            var prefs = new MemoryBonusPrefs();
            yield return OpenView(prefs);
            VisualElement handle = _view.Window.Q(ResizeHandle);
            Assert.IsNotNull(handle);
            Vector2 initial = WindowSize;
            Assert.AreEqual(BackgroundWidth, initial.x, 0.5f, "sem valor lembrado: o tamanho do fundo");
            Assert.AreEqual(BackgroundHeight, initial.y, 0.5f);

            yield return DragBy(handle, new Vector2(23f, 17f));
            Assert.AreEqual(initial.x + 23f, WindowSize.x, 0.5f);
            Assert.AreEqual(initial.y + 17f, WindowSize.y, 0.5f);
            Assert.AreEqual(((int)initial.x + 23, (int)initial.y + 17), (prefs.Width, prefs.Height));

            yield return DragBy(handle, new Vector2(-5000f, -5000f));
            Vector2 minimum = WindowSize;
            Assert.Greater(minimum.x, 0f);
            Assert.Greater(minimum.y, 0f);
            Assert.LessOrEqual(minimum.x, initial.x);
            Assert.LessOrEqual(minimum.y, initial.y);
            yield return DragBy(handle, new Vector2(-50f, -50f));
            Assert.AreEqual(minimum, WindowSize, "não passa do mínimo");

            yield return DragBy(handle, new Vector2(5000f, 5000f));
            Vector2 maximum = WindowSize;
            Assert.Greater(maximum.x, initial.x);
            Assert.Greater(maximum.y, initial.y);
            Assert.Less(maximum.x, initial.x + 5000f, "há um máximo");
            Assert.Less(maximum.y, initial.y + 5000f);
            yield return DragBy(handle, new Vector2(50f, 50f));
            Assert.AreEqual(maximum, WindowSize, "não passa do máximo");
            Assert.AreEqual(((int)maximum.x, (int)maximum.y), (prefs.Width, prefs.Height));
        }

        // FR-13: tamanho (preferências) e posição (base de janelas) valem na janela recriada.
        [UnityTest]
        public IEnumerator SizeAndPosition_AreRememberedByANewView()
        {
            var prefs = new MemoryBonusPrefs();
            yield return OpenView(prefs);
            yield return DragBy(_view.Window.Q(ResizeHandle), new Vector2(31f, 19f));
            Vector2 start = _view.Window.layout.position;
            yield return DragBy(_view.Window.Q("window-title-bar"), new Vector2(40f, 30f));
            Vector2 position = _view.Window.layout.position;
            Vector2 size = WindowSize;
            Assert.AreNotEqual(start, position, "a janela andou");

            // Como reabrir o jogo: outro UiRoot (o id da janela não se repete num mesmo gerenciador) e outra vista.
            _view.Dispose();
            _view = null;
            Object.Destroy(_go);
            yield return Frames();
            BuildUi();
            yield return OpenView(prefs);

            Assert.AreEqual(size.x, WindowSize.x, 0.5f);
            Assert.AreEqual(size.y, WindowSize.y, 0.5f);
            Assert.AreEqual(position.x, _view.Window.layout.position.x, 0.5f);
            Assert.AreEqual(position.y, _view.Window.layout.position.y, 0.5f);
        }

        // FR-13, FR-14 (PLAN-0027 D18): com as medidas do original (fundo 280x200, abas 18x34), a janela abre com altura para as
        // oito abas em tamanho original, e essa é a altura mínima.
        [UnityTest]
        public IEnumerator RealProportions_AreTallEnoughForTheTabsAtNativeSize()
        {
            _skin = MakeSkin(280, 200, 18, 34);
            yield return OpenView();
            float height = _view.Window.Q("window-title-bar").layout.height + EquipBonusView.TabCount * 34f;

            Assert.AreEqual(280f, WindowSize.x, 0.5f);
            Assert.AreEqual(height, WindowSize.y, 0.5f);
            for (int i = 0; i < EquipBonusView.TabCount; i++)
                Assert.AreEqual(34f, Tab(i).layout.height, 0.5f, "tab-" + i);

            yield return DragBy(_view.Window.Q(ResizeHandle), new Vector2(0f, -5000f));
            Assert.AreEqual(height, WindowSize.y, 0.5f, "a altura mínima");
        }

        // ---- botão (T6.6) ----

        // FR-12: o botão do rodapé de Equipamentos, com o tooltip Bônus de Equip, abre e fecha a janela.
        [Ignore("pending T6.6")]
        [UnityTest]
        public IEnumerator FooterButton_OpensAndClosesTheWindow()
        {
            EquipmentBinder binder = StartBinder();
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();
            Button button = binder.View.BonusButton;
            Assert.AreEqual(Title, button.tooltip);
            Assert.IsEmpty(OpenBonusWindows());

            yield return Click(button);
            Assert.AreEqual(1, OpenBonusWindows().Count);

            yield return Click(button);
            Assert.IsEmpty(OpenBonusWindows());
            Assert.IsTrue(binder.View.Window.IsOpen, "Equipamentos continua aberta");
        }

        List<UiWindow> OpenBonusWindows() => _root.HudLayer.panel.visualTree.Query<UiWindow>()
            .Where(w => w.IsOpen && w.Id == EquipBonusView.WindowId).ToList();

        EquipmentBinder StartBinder()
        {
            BuildSession();
            _binderGo = new GameObject("Equipment Binder");
            _binderGo.SetActive(false);
            var binder = _binderGo.AddComponent<EquipmentBinder>();
            binder.Root = _root;
            binder.Style = Load<StyleSheet>("Assets/UI/Equipment/Equipment.uss");
            binder.Skin = Load<EquipmentSkin>("Assets/Data/UI/EquipmentSkin.asset");
            binder.BonusSkin = Skin();
            binder.WindowTree = Load<VisualTreeAsset>("Assets/UI/Equipment/EquipmentWindow.uxml");
            binder.BonusTree = Load<VisualTreeAsset>("Assets/UI/Equipment/EquipBonusWindow.uxml");
            binder.UseSources(_session, null, () => true, new MemoryEquipmentPrefs(),
                new ItemDatabase(Make<ItemTableAsset>(t => t.Records = Array.Empty<ItemTableAsset.Record>())));
            _binderGo.SetActive(true);
            return binder;
        }

        // A sessão em jogo, com o próprio personagem num mapa.
        void BuildSession()
        {
            var client = new FakeNetworkClient();
            var clock = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(client, clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _session = new WorldSession(client, _flow, new ServerClock(clock), Make<WorldSettings>());

            _flow.StartLogin("u", "p");
            client.RaiseConnected(ConnectionRole.Login);
            client.Deliver(TestPackets.AcceptLogin(TestPackets.ServerEntry(new byte[] { 10, 0, 0, 1 }, 6121, "First")));
            _flow.SelectServer(0);
            client.RaiseConnected(ConnectionRole.Character);
            client.Deliver(TestPackets.CharacterData(Character()));
            client.Deliver(TestPackets.PinLoginState(0));
            _flow.SelectCharacter(0);
            client.Deliver(TestPackets.MapAccepted(140593, "prontera.gat", new byte[] { 10, 0, 0, 2 }, 6122));
            client.RaiseConnected(ConnectionRole.Map);
            client.Deliver(TestPackets.AuthenticationAccepted());
            _session.BeginMap(new OpenGrid());
            _flow.MapLoaded();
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
    }
}
