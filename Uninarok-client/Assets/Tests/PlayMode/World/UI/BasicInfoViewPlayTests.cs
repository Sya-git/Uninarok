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
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0025 FR-1 a FR-6 (PLAN-0025 4.4, 4.5, 6): a janela de informações básicas com o BasicInfoBinder, um UiRoot de verdade
    // e a sessão em jogo pela conexão simulada, sem servidor. As preferências são as do PlayerPrefs, para que "lembrado" valha de
    // verdade; o que o computador tinha é devolvido no fim.
    public class BasicInfoViewPlayTests : InputTestFixture
    {
        const string PositionKey = "Uninarok.UI.Window." + BasicInfoView.PositionId;
        const string FullTitle = "Informações básicas";
        const ushort VarHp = 5, VarMaxHp = 6, VarSp = 7, VarMaxSp = 8, VarBaseLevel = 11, VarWeight = 24, VarMaxWeight = 25,
            VarJobLevel = 55, VarZeny = 20, VarBaseExp = 1, VarJobExp = 2, VarNextBaseExp = 22, VarNextJobExp = 23;
        const int NoviceMessage = 861; // msgstringtable: Noviça (masculino)

        static readonly string[] PrefKeys = { PlayerPrefsBasicInfoPrefs.CompactKey, PlayerPrefsBasicInfoPrefs.MenuOpenKey };

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        GameObject _go;
        UiRoot _root;
        WorldSession _session;
        NetworkFlow _flow;
        FakeNetworkClient _client;
        InputActionAsset _actions;
        ClientMessageTable _messages;
        BasicInfoSkin _skin;
        bool _inGame, _hotkeys;
        string _savedPosition;
        readonly Dictionary<string, object> _savedPrefs = new Dictionary<string, object>();
        readonly List<Object> _created = new List<Object>();
        readonly List<GameObject> _objects = new List<GameObject>();

        public override void Setup()
        {
            base.Setup();
            SaveOwnerPrefs();
            _inGame = _hotkeys = true;
            _actions = null;
            _skin = Load<BasicInfoSkin>("Assets/Data/UI/BasicInfoSkin.asset");
            _messages = ScriptableObject.CreateInstance<ClientMessageTable>();
            _messages.Keys = new string[NoviceMessage + 1];
            _messages.Texts = new string[NoviceMessage + 1];
            _messages.Texts[NoviceMessage] = "Noviça";
            _created.Add(_messages);

            BuildUi();
            BuildSession();
        }

        [UnityTearDown]
        public IEnumerator TearDownBasicInfo()
        {
            // Primeiro o binder, que lê a sessão a cada frame.
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return null;
            _session.Dispose();
            _flow.Dispose();
            if (_actions != null) Object.Destroy(_actions);
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            RestoreOwnerPrefs();
        }

        // ---- preferências do dono ----

        // Guarda o que havia (inteiro nas preferências, texto na posição) e começa sem nada, como na primeira vez.
        void SaveOwnerPrefs()
        {
            _savedPrefs.Clear();
            foreach (string key in PrefKeys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    string text = PlayerPrefs.GetString(key);
                    _savedPrefs[key] = text.Length > 0 ? (object)text : PlayerPrefs.GetInt(key);
                }
                PlayerPrefs.DeleteKey(key);
            }
            _savedPosition = PlayerPrefs.HasKey(PositionKey) ? PlayerPrefs.GetString(PositionKey) : null;
            PlayerPrefs.DeleteKey(PositionKey);
        }

        void RestoreOwnerPrefs()
        {
            foreach (string key in PrefKeys)
            {
                PlayerPrefs.DeleteKey(key);
                if (!_savedPrefs.TryGetValue(key, out object value)) continue;
                if (value is string text) PlayerPrefs.SetString(key, text);
                else PlayerPrefs.SetInt(key, (int)value);
            }
            if (_savedPosition != null) PlayerPrefs.SetString(PositionKey, _savedPosition);
            else PlayerPrefs.DeleteKey(PositionKey);
            PlayerPrefs.Save();
        }

        // ---- montagem ----

        T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        void BuildUi()
        {
            _go = new GameObject("BasicInfo UI");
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

        // A sessão em jogo, com o próprio personagem num mapa.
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
                CharId = 140593, Hp = 40, MaxHp = 40, DefaultWalkSpeed = 150, Class = 0, Hair = 5,
                Name = new FixedString32Bytes("One"), MapName = new FixedString32Bytes("prontera.gat"), Sex = AccountSex.SEX_MALE,
            };
            var b = new byte[CharInfo.WireSize];
            var w = new PacketWriter(b);
            c.Write(ref w);
            return b;
        }

        BasicInfoBinder StartBinder()
        {
            if (_actions == null)
            {
                _actions = Object.Instantiate(Load<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
                _actions.FindActionMap("World").Enable();
            }

            var go = new GameObject("BasicInfo Binder");
            go.SetActive(false);
            _objects.Add(go);
            var binder = go.AddComponent<BasicInfoBinder>();
            binder.Root = _root;
            binder.Style = Load<StyleSheet>("Assets/UI/BasicInfo/BasicInfo.uss");
            binder.Skin = _skin;
            binder.WindowTree = Load<VisualTreeAsset>("Assets/UI/BasicInfo/BasicInfo.uxml");
            binder.UseSources(_session, _actions.FindAction("World/BasicInfo"), () => _inGame, () => _hotkeys,
                new PlayerPrefsBasicInfoPrefs(), _messages);
            go.SetActive(true);
            return binder;
        }

        // Como reabrir o jogo: outro UiRoot e outro binder.
        IEnumerator Restart()
        {
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return Frames();
            BuildUi();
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

        void Param(ushort varId, int value) =>
            _client.Deliver(new PARAMETER_CHANGE(Hex(Le16(varId) + Le((uint)value))));

        void Long(ushort varId, long value) =>
            _client.Deliver(new LONG_PARAMETER_CHANGE(Hex(Le16(varId) + Le((uint)value) + Le((uint)(value >> 32)))));

        void HeavyLimit(uint percent) => _client.Deliver(new OVERWEIGHT_PERCENT_INFO(Hex(Le(percent))));

        void Values()
        {
            Param(VarMaxHp, 200);
            Param(VarHp, 100);
            Param(VarMaxSp, 20);
            Param(VarSp, 10);
            Param(VarBaseLevel, 25);
            Param(VarJobLevel, 22);
            Long(VarNextBaseExp, 100);
            Long(VarBaseExp, 5);
            Long(VarNextJobExp, 100);
            Long(VarJobExp, 30);
            Param(VarMaxWeight, 80000);
            Param(VarWeight, 12340);
            Long(VarZeny, 1234567);
        }

        // ---- ponteiro, teclado e consultas ----

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: os eventos vão direto ao elemento.
        static void Pointer(VisualElement element, EventType type, Vector2 at, int clicks = 1)
        {
            var source = new Event { type = type, button = 0, clickCount = clicks, mousePosition = at };
            using EventBase evt = type == EventType.MouseDown ? PointerDownEvent.GetPooled(source)
                : type == EventType.MouseUp ? PointerUpEvent.GetPooled(source)
                : (EventBase)PointerMoveEvent.GetPooled(source);
            evt.target = element;
            element.SendEvent(evt);
        }

        static IEnumerator Click(VisualElement element, int clicks = 1)
        {
            Vector2 at = element.worldBound.center;
            Pointer(element, EventType.MouseDown, at, clicks);
            Pointer(element, EventType.MouseUp, at, clicks);
            yield return Frames();
        }

        static IEnumerator Drag(VisualElement handle, Vector2 delta)
        {
            Vector2 from = handle.worldBound.position + new Vector2(40f, 8f);
            Pointer(handle, EventType.MouseDown, from);
            yield return null;
            Pointer(handle, EventType.MouseDrag, from + delta);
            yield return null;
            Pointer(handle, EventType.MouseUp, from + delta);
            yield return Frames();
        }

        // No InputTestFixture só há um quadro de input quando o teste pede.
        static IEnumerator InputFrame()
        {
            InputSystem.Update();
            yield return null;
        }

        IEnumerator Tap(ButtonControl key, params ButtonControl[] modifiers)
        {
            foreach (ButtonControl modifier in modifiers)
            {
                Press(modifier);
                yield return InputFrame();
            }
            Press(key);
            yield return null;
            yield return InputFrame();
            Release(key);
            yield return InputFrame();
            foreach (ButtonControl modifier in modifiers)
            {
                Release(modifier);
                yield return InputFrame();
            }
            yield return Frames();
        }

        VisualElement Named(string name)
        {
            VisualElement element = _root.HudLayer.Q(name);
            Assert.IsNotNull(element, name);
            return element;
        }

        VisualElement Block => Named("basic-info");

        string Text(string name) => ((Label)Named(name)).text;

        static bool IsShown(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        void AssertForm(bool compact, string message)
        {
            Assert.AreEqual(compact, IsShown(Named("compact")), message + " (compacta)");
            Assert.AreEqual(!compact, IsShown(Named("full")), message + " (completa)");
            Assert.AreEqual(compact ? "One" : FullTitle, Text("title-text"), message + " (título)");
        }

        float Filled(string bar) => Named(bar + "-fill").layout.width / Named(bar + "-bar").layout.width;

        // A barra vermelha: a classe e, com a skin, as peças gzered no lugar das gzeblue.
        void AssertLow(string bar, bool low)
        {
            VisualElement fill = Named(bar + "-fill");
            Assert.AreEqual(low, fill.ClassListContains("basic-info__fill--low"), bar);
            BasicInfoSkin.BarPieces pieces = low ? _skin.LowBar : _skin.Bar;
            if (pieces.Left != null && pieces.Mid != null && pieces.Right != null)
                Assert.AreSame(pieces.Mid, fill.Q(className: "basic-info__piece--mid").resolvedStyle.backgroundImage.sprite, bar);
        }

        void AssertColour(Color32 expected, string message) =>
            Assert.AreEqual(expected, (Color32)Named("weight").resolvedStyle.color, message);

        // ---- FR-1 ----

        [UnityTest]
        public IEnumerator Window_AppearsInGame_AtTheTopLeftCorner()
        {
            _inGame = false;
            StartBinder();
            yield return Frames();
            Assert.IsFalse(IsShown(Block), "fora do jogo");

            _inGame = true;
            yield return Frames();
            Assert.IsTrue(IsShown(Block));
            Assert.AreEqual(0f, Block.worldBound.x, 0.5f);
            Assert.AreEqual(0f, Block.worldBound.y, 0.5f);
        }

        [UnityTest]
        public IEnumerator Escape_DoesNotCloseTheWindow()
        {
            StartBinder();
            yield return Frames();

            // O Esc só fecha o que está no UiWindowManager (PLAN-0018 4.4), e o bloco não entra nele nem tem X.
            Assert.IsFalse(_root.Windows.CloseFront());
            _root.Windows.CloseAll();
            yield return Frames();

            Assert.IsNull(Block.GetFirstAncestorOfType<UiWindow>());
            Assert.IsNull(Block.Q("window-close"));
            Assert.IsTrue(IsShown(Block));
        }

        [UnityTest]
        public IEnumerator DraggedPosition_IsRemembered()
        {
            StartBinder();
            yield return Frames();

            yield return Drag(Named("title"), new Vector2(120f, 60f));
            Assert.AreEqual(120f, Block.layout.x, 1f);
            Assert.AreEqual(60f, Block.layout.y, 1f);

            yield return Restart();
            StartBinder();
            yield return Frames();
            Assert.AreEqual(120f, Block.layout.x, 1f);
            Assert.AreEqual(60f, Block.layout.y, 1f);
        }

        // ---- FR-2 ----

        [UnityTest]
        public IEnumerator AltV_TheTitleButton_AndDoubleClick_ToggleTheForm()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            StartBinder();
            yield return Frames();
            AssertForm(false, "a primeira vez abre completa");

            yield return Tap(keyboard.vKey);
            AssertForm(false, "V sem Alt");
            yield return Tap(keyboard.vKey, keyboard.leftAltKey, keyboard.leftCtrlKey);
            AssertForm(false, "Alt+Ctrl+V");
            _hotkeys = false;
            yield return Tap(keyboard.vKey, keyboard.leftAltKey);
            AssertForm(false, "atalhos não permitidos");
            _hotkeys = true;

            yield return Tap(keyboard.vKey, keyboard.leftAltKey);
            AssertForm(true, "Alt+V");
            yield return Tap(keyboard.vKey, keyboard.leftAltKey);
            AssertForm(false, "Alt+V de novo");

            yield return Click(Named("minimize"));
            AssertForm(true, "botão do título");
            yield return Click(Named("minimize"));
            AssertForm(false, "botão do título de novo");

            yield return Click(Named("title"));
            AssertForm(false, "um clique só");
            yield return Click(Named("title"), 2);
            AssertForm(true, "duplo clique");
            yield return Click(Named("title"), 2);
            AssertForm(false, "duplo clique de novo");
        }

        [UnityTest]
        public IEnumerator Form_IsRememberedByANewBinder()
        {
            BasicInfoBinder binder = StartBinder();
            yield return Frames();
            binder.ToggleCompact();
            yield return Frames();

            yield return Restart();
            binder = StartBinder();
            yield return Frames();
            AssertForm(true, "compacta lembrada");

            binder.ToggleCompact();
            yield return Restart();
            StartBinder();
            yield return Frames();
            AssertForm(false, "completa lembrada");
        }

        // ---- FR-3, FR-4 ----

        [UnityTest]
        public IEnumerator CompactForm_ShowsNameLevelsClassExpHpAndSp()
        {
            Values();
            BasicInfoBinder binder = StartBinder();
            yield return Frames();
            binder.ToggleCompact();
            yield return Frames();

            Assert.AreEqual("One", Text("title-text"));
            Assert.AreEqual("Nv. 25 / Noviça / Nv. 22 / Exp. 5 %", Text("compact-line1"));
            Assert.AreEqual("HP. 100 / 200 | SP. 10 / 20", Text("compact-line2"));
        }

        [UnityTest]
        public IEnumerator FullForm_ShowsEveryValue()
        {
            Values();
            StartBinder();
            yield return Frames();

            Assert.AreEqual(FullTitle, Text("title-text"));
            Assert.AreEqual("One", Text("name"));
            Assert.AreEqual("Noviça", Text("class-name"));
            Assert.AreEqual("100 / 200", Text("hp-value"));
            Assert.AreEqual("50%", Text("hp-percent"));
            Assert.AreEqual("10 / 20", Text("sp-value"));
            Assert.AreEqual("50%", Text("sp-percent"));
            Assert.AreEqual("Nv. 25", Text("base-level"));
            Assert.AreEqual("Nv. 22", Text("job-level"));
            Assert.AreEqual(0.05f, Filled("base-exp"), 0.01f);
            Assert.AreEqual(0.30f, Filled("job-exp"), 0.01f);
            Assert.AreEqual("Peso: 1.234 / 8.000", Text("weight"));
            Assert.AreEqual("Zeny: 1.234.567", Text("zeny"));

            // Sem próximo nível, a barra de EXP fica em 0%.
            Long(VarNextBaseExp, 0);
            yield return Frames();
            Assert.AreEqual(0f, Filled("base-exp"), 0.001f);
        }

        // ---- FR-5, FR-6 ----

        [UnityTest]
        public IEnumerator Damage_ChangesTheHpBar()
        {
            Values();
            StartBinder();
            yield return Frames();
            Assert.AreEqual(0.5f, Filled("hp"), 0.01f);

            Param(VarHp, 60);
            yield return Frames();

            Assert.AreEqual(0.3f, Filled("hp"), 0.01f);
            Assert.AreEqual("60 / 200", Text("hp-value"));
            Assert.AreEqual("30%", Text("hp-percent"));
        }

        [UnityTest]
        public IEnumerator HpAt20Percent_TurnsRed()
        {
            Values();
            StartBinder();
            yield return Frames();
            AssertLow("hp", false);

            Param(VarHp, 40);
            yield return Frames();
            AssertLow("hp", true);
            AssertLow("sp", false);

            Param(VarSp, 4);
            Param(VarHp, 200);
            yield return Frames();
            AssertLow("hp", false);
            AssertLow("sp", true);
        }

        [UnityTest]
        public IEnumerator Weight_TurnsOrangeAtTheServerLimit_AndRedAt90Percent()
        {
            var black = new Color32(0, 0, 0, 255);
            var orange = new Color32(230, 120, 0, 255);
            var red = new Color32(220, 0, 0, 255);

            Values();
            Param(VarWeight, 56000); // 70%
            StartBinder();
            yield return Frames();
            AssertColour(black, "sem o limite do servidor");

            // O limite chega num pacote próprio, sem os valores mudarem.
            HeavyLimit(70);
            yield return Frames();
            AssertColour(orange, "a partir do limite");

            Param(VarWeight, 55999);
            yield return Frames();
            AssertColour(black, "abaixo do limite");

            Param(VarWeight, 72000);
            yield return Frames();
            AssertColour(red, "90%");
        }
    }
}
