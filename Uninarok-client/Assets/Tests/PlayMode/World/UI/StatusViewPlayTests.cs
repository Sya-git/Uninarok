using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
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
using Uninarok.World.UI;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0027 FR-1, FR-8, FR-9, FR-11, FR-20 (PLAN-0027 4.9, 6): a janela Atributos com um UiRoot de verdade e a sessão em
    // jogo pela conexão simulada, sem servidor. Os primeiros casos usam a vista sozinha; os últimos, o StatusBinder.
    public class StatusViewPlayTests : InputTestFixture
    {
        const string PositionKey = "Uninarok.UI.Window.status", EquipmentPositionKey = "Uninarok.UI.Window.equipment";
        static readonly string[] RaiseNames = { "raise-str", "raise-agi", "raise-vit", "raise-int", "raise-dex", "raise-luk" };
        static readonly string[] TalentTexts =
            { "POD", "STA", "SAB", "FEI", "CON", "CRV", "P.ATQ", "S.ATQ", "C.MAIS", "T.CRÍT", "TEN", "TENM" };

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        sealed class MemoryPrefs : IStatusPrefs
        {
            public bool Collapsed { get; set; }
            public bool TalentsExpanded { get; set; }
        }

        sealed class MemoryEquipmentPrefs : IEquipmentPrefs
        {
            public int Tab { get; set; }
            public bool Collapsed { get; set; }
        }

        GameObject _go;
        UiRoot _root;
        WorldSession _session;
        NetworkFlow _flow;
        FakeNetworkClient _client;
        InputActionAsset _actions;
        StatusView _view;
        StatusWindowModel _model;
        readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        readonly List<AttributeKind> _raised = new List<AttributeKind>();
        readonly List<Object> _created = new List<Object>();
        readonly List<GameObject> _objects = new List<GameObject>();

        public override void Setup()
        {
            base.Setup();
            _savedPositions.Clear();
            foreach (string key in new[] { PositionKey, EquipmentPositionKey })
            {
                _savedPositions[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
                PlayerPrefs.DeleteKey(key);
            }

            BuildUi();
            BuildSession();
            _raised.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDownStatus()
        {
            // Primeiro os binders, que leem a sessão a cada frame.
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return null;
            _view = null;
            _session.Dispose();
            _flow.Dispose();
            if (_actions != null) Object.Destroy(_actions);
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            foreach (var saved in _savedPositions)
            {
                if (saved.Value != null) PlayerPrefs.SetString(saved.Key, saved.Value);
                else PlayerPrefs.DeleteKey(saved.Key);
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

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        void BuildUi()
        {
            _go = new GameObject("Status UI");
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

        // Skin sintética: o fundo expandido é mais largo que o recolhido.
        StatusSkin SyntheticSkin()
        {
            Sprite MakeSprite(int width, int height)
            {
                var texture = new Texture2D(width, height);
                _created.Add(texture);
                Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.zero);
                _created.Add(sprite);
                return sprite;
            }

            return Make<StatusSkin>(s =>
            {
                s.Background = MakeSprite(280, 120);
                s.Background0 = MakeSprite(280, 100);
                s.ExpandedBackground = MakeSprite(420, 120);
            });
        }

        // A vista sozinha, aberta.
        IEnumerator OpenView(bool talentsEnabled = false, MemoryPrefs prefs = null, StatusSkin skin = null)
        {
            _view = new StatusView(_root, skin != null ? skin : Load<StatusSkin>("Assets/Data/UI/StatusSkin.asset"),
                Load<StyleSheet>("Assets/UI/Status/Status.uss"), Load<VisualTreeAsset>("Assets/UI/Status/StatusWindow.uxml"));
            _root.Windows.Add(_view.Window, new Vector2(10f, 10f));
            _model = new StatusWindowModel(prefs ?? new MemoryPrefs(), talentsEnabled);
            _view.Bind(_model, _session.Status, _session.Attributes);
            _view.Refresh();
            _root.Windows.Open(_view.Window);
            yield return Frames();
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

        // Valor do atributo i: 10 + i; custo igual para todos. Combate na ordem do pacote: 100 a 111 e amotion 500.
        void Initial(int points, int cost = 2)
        {
            string payload = Le16(points);
            for (int i = 0; i < RaiseNames.Length; i++) payload += $"{10 + i:X2}{cost:X2}";
            for (int i = 0; i < 12; i++) payload += Le16(100 + i);
            _client.Deliver(new STATUS_INITIAL(Hex(payload + Le16(500) + Le16(0))));
        }

        void Value(AttributeKind kind, int baseValue, int bonus) =>
            _client.Deliver(new STATUS_VALUE(Hex(Le((uint)(13 + (int)kind)) + Le((uint)baseValue) + Le((uint)bonus))));

        void Guild(uint id, string guild)
        {
            var payload = new byte[104]; // id, nome, grupo, guild, cargo (24 cada) e título
            Hex(Le(id)).CopyTo(payload, 0);
            Encoding.ASCII.GetBytes("One").CopyTo(payload, 4);
            Encoding.ASCII.GetBytes(guild).CopyTo(payload, 52);
            _client.Deliver(new UNIT_NAME_ACK(payload));
        }

        void UpsertOwn()
        {
            var look = new EntityLook { Job = (short)PlayerJob.JOB_NOVICE, HairStyle = 1 };
            _session.Model.Upsert(_session.Model.OwnId, EntityKind.Player, in look, 150, 10, 10, UninarokDirection.South,
                HeadDirection.Straight, EntityState.Standing);
        }

        // ---- ponteiro e consultas ----

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: os eventos vão direto ao elemento.
        static IEnumerator Click(VisualElement element)
        {
            Vector2 at = element.worldBound.center;
            var mouseDown = new Event { type = EventType.MouseDown, button = 0, clickCount = 1, mousePosition = at };
            using (PointerDownEvent down = PointerDownEvent.GetPooled(mouseDown))
            {
                down.target = element;
                element.SendEvent(down);
            }
            var mouseUp = new Event { type = EventType.MouseUp, button = 0, clickCount = 1, mousePosition = at };
            using (PointerUpEvent up = PointerUpEvent.GetPooled(mouseUp))
            {
                up.target = element;
                element.SendEvent(up);
            }
            yield return Frames();
        }

        static bool IsShown(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        static VisualElement Named(VisualElement window, string name)
        {
            VisualElement element = window.Q(name);
            Assert.IsNotNull(element, name);
            return element;
        }

        // As imagens de fundo desenhadas na janela.
        static List<Sprite> Backgrounds(UiWindow window)
        {
            var sprites = new List<Sprite>();
            void Collect(VisualElement element)
            {
                Sprite sprite = element.resolvedStyle.backgroundImage.sprite;
                if (sprite != null && IsShown(element)) sprites.Add(sprite);
            }
            Collect(window);
            window.Query<VisualElement>().ForEach(Collect);
            return sprites;
        }

        static List<string> ShownTexts(VisualElement root)
        {
            var texts = new List<string>();
            root.Query<TextElement>().ForEach(t => { if (IsShown(t)) texts.Add(t.text); });
            return texts;
        }

        static void AssertNoTalents(UiWindow window)
        {
            foreach (string name in new[] { "talents-label", "talents-toggle", "talents-area" })
            {
                VisualElement element = window.Q(name);
                Assert.IsTrue(element == null || !IsShown(element), name);
            }
            List<string> texts = ShownTexts(window);
            foreach (string talent in TalentTexts) CollectionAssert.DoesNotContain(texts, talent);
        }

        static void AssertTwelveTalents(UiWindow window)
        {
            VisualElement area = Named(window, "talents-area");
            Assert.IsTrue(IsShown(area));
            List<string> texts = ShownTexts(area);
            CollectionAssert.IsSubsetOf(TalentTexts, texts);
            Assert.AreEqual(TalentTexts.Length, texts.FindAll(t => t == "0").Count, "valores 0");
            Assert.AreEqual(0, area.Query<Button>().ToList().Count, "sem botão +");
        }

        // ---- exibição (T5.6) ----

        // FR-8: valor, bônus e custo de cada atributo, e o que o servidor muda aparece sem reabrir.
        [UnityTest]
        public IEnumerator Attributes_ShowValueBonusAndCost()
        {
            Initial(48);
            Value(AttributeKind.Str, 10, 3);
            yield return OpenView();

            for (int i = 0; i < RaiseNames.Length; i++)
            {
                var kind = (AttributeKind)i;
                Assert.AreEqual((10 + i).ToString(), _view.ValueText(kind).text, kind.ToString());
                Assert.AreEqual("2", _view.CostText(kind).text, kind.ToString());
            }
            StringAssert.Contains("3", _view.BonusText(AttributeKind.Str).text);

            Value(AttributeKind.Luk, 99, 0);
            _view.Refresh();
            Assert.AreEqual("99", _view.ValueText(AttributeKind.Luk).text);
        }

        // FR-9: valores de combate e pontos.
        [UnityTest]
        public IEnumerator CombatValuesAndPoints_FollowTheServer()
        {
            Initial(48);
            yield return OpenView();

            Assert.AreEqual(StatusFormat.Pair(100, 101), _view.AtkText.text);
            Assert.AreEqual(StatusFormat.Pair(102, 103), _view.MatkText.text);
            Assert.AreEqual(StatusFormat.Pair(104, 105), _view.DefText.text);
            Assert.AreEqual(StatusFormat.Pair(106, 107), _view.MdefText.text);
            Assert.AreEqual("108", _view.HitText.text);
            Assert.AreEqual(StatusFormat.Pair(109, 110), _view.FleeText.text);
            Assert.AreEqual("111", _view.CriticalText.text);
            Assert.AreEqual(StatusFormat.Aspd(500).ToString(), _view.AspdText.text);
            Assert.AreEqual("48", _view.PointsText.text);
        }

        // FR-8: com 3 pontos e custo 2 o botão está ativo; com 1 ponto, não.
        [UnityTest]
        public IEnumerator RaiseButtons_AreEnabledOnlyWithEnoughPoints()
        {
            Initial(3);
            yield return OpenView();
            _view.RaiseRequested += _raised.Add;

            foreach (string name in RaiseNames) Assert.IsTrue(Named(_view.Window, name).enabledSelf, name);

            Initial(1);
            _view.Refresh();
            yield return Frames();
            foreach (string name in RaiseNames) Assert.IsFalse(Named(_view.Window, name).enabledSelf, name);

            yield return Click(Named(_view.Window, "raise-str"));
            CollectionAssert.IsEmpty(_raised);
        }

        [UnityTest]
        public IEnumerator RaiseButtons_AskTheirOwnAttribute()
        {
            Initial(48);
            yield return OpenView();
            _view.RaiseRequested += _raised.Add;

            foreach (string name in RaiseNames) yield return Click(Named(_view.Window, name));

            CollectionAssert.AreEqual(new[]
            {
                AttributeKind.Str, AttributeKind.Agi, AttributeKind.Vit, AttributeKind.Int, AttributeKind.Dex, AttributeKind.Luk,
            }, _raised);
        }

        // FR-9: a linha da guild só existe com nome.
        [UnityTest]
        public IEnumerator Guild_IsShownOnItsLine_AndHiddenWhenEmpty()
        {
            yield return OpenView();

            _view.SetGuild("Cavaleiros");
            _view.Refresh();
            yield return Frames();
            Assert.IsTrue(IsShown(_view.GuildText));
            Assert.AreEqual("Cavaleiros", _view.GuildText.text);

            _view.SetGuild(string.Empty);
            _view.Refresh();
            yield return Frames();
            Assert.IsFalse(IsShown(_view.GuildText));
        }

        // FR-20: opção desligada, sem a seção, mesmo com o expandido nas prefs; fundo recolhido.
        [UnityTest]
        public IEnumerator TalentsDisabled_HasNoSection_AndTheCollapsedBackground()
        {
            StatusSkin skin = SyntheticSkin();
            yield return OpenView(false, new MemoryPrefs { TalentsExpanded = true }, skin);

            AssertNoTalents(_view.Window);
            List<Sprite> backgrounds = Backgrounds(_view.Window);
            CollectionAssert.Contains(backgrounds, skin.Background);
            CollectionAssert.Contains(backgrounds, skin.Background0);
            CollectionAssert.DoesNotContain(backgrounds, skin.ExpandedBackground);
        }

        // FR-20: o botão expande e recolhe, com o fundo e o tamanho da skin.
        [UnityTest]
        public IEnumerator TalentsEnabled_ExpandsAndCollapses()
        {
            StatusSkin skin = SyntheticSkin();
            yield return OpenView(true, skin: skin);

            Assert.IsTrue(IsShown(Named(_view.Window, "talents-label")));
            Assert.IsTrue(IsShown(Named(_view.Window, "talents-toggle")));
            Assert.IsFalse(IsShown(Named(_view.Window, "talents-area")));
            CollectionAssert.Contains(Backgrounds(_view.Window), skin.Background);
            CollectionAssert.Contains(Backgrounds(_view.Window), skin.Background0);
            Vector2 collapsed = _view.Window.layout.size;

            yield return Click(Named(_view.Window, "talents-toggle"));
            Assert.IsTrue(_model.TalentsExpanded);
            Assert.IsTrue(IsShown(Named(_view.Window, "talents-area")));
            CollectionAssert.Contains(Backgrounds(_view.Window), skin.ExpandedBackground);
            CollectionAssert.DoesNotContain(Backgrounds(_view.Window), skin.Background);
            Assert.AreNotEqual(collapsed, _view.Window.layout.size);

            yield return Click(Named(_view.Window, "talents-toggle"));
            Assert.IsFalse(_model.TalentsExpanded);
            Assert.IsFalse(IsShown(Named(_view.Window, "talents-area")));
            CollectionAssert.Contains(Backgrounds(_view.Window), skin.Background);
            CollectionAssert.DoesNotContain(Backgrounds(_view.Window), skin.ExpandedBackground);
            Assert.AreEqual(collapsed, _view.Window.layout.size);
        }

        // FR-11, FR-20: os doze rótulos com 0 e sem +, e a vista abre expandida quando lembrado.
        [UnityTest]
        public IEnumerator TalentsRememberedExpanded_ShowsTheTwelveLabelsWithZero()
        {
            yield return OpenView(true, new MemoryPrefs { TalentsExpanded = true });

            AssertTwelveTalents(_view.Window);
        }

        // ---- binder (T5.7) ----

        StatusBinder StartBinder(IStatusPrefs prefs = null, Func<bool> hotkeys = null, WorldSettings settings = null)
        {
            EnableActions();
            var go = new GameObject("Status Binder");
            go.SetActive(false);
            _objects.Add(go);
            var binder = go.AddComponent<StatusBinder>();
            binder.Root = _root;
            binder.Style = Load<StyleSheet>("Assets/UI/Status/Status.uss");
            binder.Skin = Load<StatusSkin>("Assets/Data/UI/StatusSkin.asset");
            binder.WindowTree = Load<VisualTreeAsset>("Assets/UI/Status/StatusWindow.uxml");
            if (settings != null) binder.World = InactiveWorld(settings);
            binder.UseSources(_session, _actions.FindAction("World/StatusWindow"), hotkeys ?? (() => true),
                prefs ?? new MemoryPrefs());
            go.SetActive(true);
            return binder;
        }

        // Um WorldBootstrap que nunca acorda, só para o binder ler Settings.
        WorldBootstrap InactiveWorld(WorldSettings settings)
        {
            var go = new GameObject("World");
            go.SetActive(false);
            _objects.Add(go);
            var world = go.AddComponent<WorldBootstrap>();
            world.Settings = settings;
            return world;
        }

        void EnableActions()
        {
            if (_actions != null) return;
            _actions = Object.Instantiate(Load<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _actions.FindActionMap("World").Enable();
        }

        // Como reabrir o jogo: outro UiRoot (o id da janela não se repete num mesmo gerenciador) e outros binders.
        IEnumerator Restart()
        {
            foreach (GameObject go in _objects) Object.Destroy(go);
            _objects.Clear();
            Object.Destroy(_go);
            yield return Frames();
            BuildUi();
        }

        List<UiWindow> OpenWindows() => _root.HudLayer.panel.visualTree.Query<UiWindow>().Where(w => w.IsOpen).ToList();

        // FR-1: abre e fecha.
        [UnityTest]
        public IEnumerator ToggleWindow_OpensAndCloses()
        {
            StatusBinder binder = StartBinder();
            yield return Frames();

            binder.ToggleWindow();
            yield return Frames();
            Assert.IsTrue(binder.View.Window.IsOpen);
            Assert.AreEqual("status", binder.View.Window.Id);

            binder.ToggleWindow();
            yield return Frames();
            Assert.IsFalse(binder.View.Window.IsOpen);
        }

        // FR-8: 3 pontos e custo 2: um clique pede o ponto, e a resposta gasta 2 e desativa.
        [UnityTest]
        public IEnumerator Raise_IsSentToTheServer_AndTheReplyDisablesTheButton()
        {
            Initial(3);
            StatusBinder binder = StartBinder();
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();
            _client.ClearRecords();

            yield return Click(Named(binder.View.Window, "raise-str"));
            Assert.AreEqual(1, _client.Sent.Count, "pacotes enviados");
            CollectionAssert.AreEqual(Hex("BB00" + Le16(13) + "01"), _client.Sent[0].Bytes);

            Initial(1);
            yield return Frames();
            Assert.AreEqual("1", binder.View.PointsText.text);
            Assert.IsFalse(Named(binder.View.Window, "raise-str").enabledSelf);
        }

        // FR-9: a guild do próprio é pedida ao abrir e aparece na linha.
        [UnityTest]
        public IEnumerator OwnGuild_IsRequestedOnOpen_AndShown()
        {
            UpsertOwn();
            StatusBinder binder = StartBinder();
            yield return Frames();
            _client.ClearRecords();

            binder.ToggleWindow();
            yield return Frames();
            Assert.AreEqual(1, _client.SentCount(PacketIds.REQUEST_UNIT_NAME));

            Guild(_session.Model.OwnId, "Cavaleiros");
            yield return Frames();
            Assert.IsTrue(IsShown(binder.View.GuildText));
            Assert.AreEqual("Cavaleiros", binder.View.GuildText.text);
        }

        // FR-11: o minimizado vale na janela recriada.
        [UnityTest]
        public IEnumerator Minimized_IsRememberedByANewBinder()
        {
            var prefs = new MemoryPrefs();
            StatusBinder binder = StartBinder(prefs);
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();
            yield return Click(binder.View.Window.Q<Button>("window-minimize"));
            Assert.IsTrue(prefs.Collapsed);
            Assert.IsTrue(binder.View.Window.Collapsed);

            yield return Restart();
            binder = StartBinder(prefs);
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();

            Assert.IsTrue(binder.Model.Collapsed);
            Assert.IsTrue(binder.View.Window.Collapsed);
        }

        // ---- passagem do flag (T5.9) ----

        // A opção ligada numa instância do teste; o campo entra pelo JSON.
        WorldSettings FourthClassSettings() =>
            Make<WorldSettings>(s => JsonUtility.FromJsonOverwrite("{\"FourthClassStats\":true}", s));

        // FR-20: com o padrão do asset não há seção.
        [UnityTest]
        public IEnumerator DefaultSettings_HaveNoTalentsSection()
        {
            var prefs = new MemoryPrefs { TalentsExpanded = true };
            StatusBinder binder = StartBinder(prefs, settings: Load<WorldSettings>("Assets/Settings/World/WorldSettings.asset"));
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();

            Assert.IsFalse(binder.Model.TalentsEnabled);
            AssertNoTalents(binder.View.Window);
        }

        // FR-11, FR-20: com a opção ligada a seção expande, recolhe e o expandido é lembrado.
        [UnityTest]
        public IEnumerator FourthClassStats_ShowsTheSection_AndRemembersExpanded()
        {
            var prefs = new MemoryPrefs();
            WorldSettings settings = FourthClassSettings();
            StatusBinder binder = StartBinder(prefs, settings: settings);
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();
            UiWindow window = binder.View.Window;
            Assert.IsTrue(IsShown(Named(window, "talents-label")));
            Assert.IsFalse(IsShown(Named(window, "talents-area")));

            yield return Click(Named(window, "talents-toggle"));
            AssertTwelveTalents(window);
            yield return Click(Named(window, "talents-toggle"));
            Assert.IsFalse(IsShown(Named(window, "talents-area")));
            yield return Click(Named(window, "talents-toggle"));
            Assert.IsTrue(prefs.TalentsExpanded);

            yield return Restart();
            binder = StartBinder(prefs, settings: settings);
            yield return Frames();
            binder.ToggleWindow();
            yield return Frames();
            AssertTwelveTalents(binder.View.Window);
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

        // FR-1: Alt+A abre e fecha só Atributos; A sozinho e atalhos não permitidos não abrem.
        [UnityTest]
        public IEnumerator AltA_OpensAndClosesOnlyTheStatusWindow()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            bool allowed = true;
            StatusBinder binder = StartBinder(hotkeys: () => allowed);
            yield return Frames();

            yield return Tap(keyboard.aKey);
            Assert.IsEmpty(OpenWindows(), "A sem modificador");

            allowed = false;
            yield return Tap(keyboard.aKey, keyboard.leftAltKey);
            Assert.IsEmpty(OpenWindows(), "atalhos não permitidos");

            allowed = true;
            yield return Tap(keyboard.aKey, keyboard.leftAltKey);
            CollectionAssert.AreEqual(new[] { binder.View.Window }, OpenWindows());

            yield return Tap(keyboard.aKey, keyboard.leftAltKey);
            Assert.IsEmpty(OpenWindows());
        }

        // Com o StatusBinder já criado (as ações vêm dele).
        EquipmentBinder StartEquipmentBinder(IEquipmentPrefs prefs)
        {
            var go = new GameObject("Equipment Binder");
            go.SetActive(false);
            _objects.Add(go);
            var equipment = go.AddComponent<EquipmentBinder>();
            equipment.Root = _root;
            equipment.Style = Load<StyleSheet>("Assets/UI/Equipment/Equipment.uss");
            equipment.Skin = Load<EquipmentSkin>("Assets/Data/UI/EquipmentSkin.asset");
            equipment.WindowTree = Load<VisualTreeAsset>("Assets/UI/Equipment/EquipmentWindow.uxml");
            equipment.UseSources(_session, _actions.FindAction("World/EquipmentWindow"), () => true, prefs,
                new ItemDatabase(Make<ItemTableAsset>(t => t.Records = new ItemTableAsset.Record[0])));
            go.SetActive(true);
            return equipment;
        }

        // FR-1: com as duas janelas ligadas, cada tecla abre e fecha só a própria.
        [UnityTest]
        public IEnumerator EachKey_TogglesOnlyItsOwnWindow()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            StatusBinder status = StartBinder();
            EquipmentBinder equipment = StartEquipmentBinder(new MemoryEquipmentPrefs());
            yield return Frames();

            yield return Tap(keyboard.qKey, keyboard.leftAltKey);
            CollectionAssert.AreEqual(new[] { equipment.View.Window }, OpenWindows(), "Alt+Q");

            yield return Tap(keyboard.aKey, keyboard.leftAltKey);
            CollectionAssert.AreEquivalent(new[] { equipment.View.Window, status.View.Window }, OpenWindows(), "Alt+A");

            yield return Tap(keyboard.qKey, keyboard.leftAltKey);
            CollectionAssert.AreEqual(new[] { status.View.Window }, OpenWindows(), "Alt+Q de novo");
        }

        // FR-1, FR-11: minimizar uma janela não afeta a outra.
        [UnityTest]
        public IEnumerator MinimizingOneWindow_DoesNotAffectTheOther()
        {
            var statusPrefs = new MemoryPrefs();
            var equipmentPrefs = new MemoryEquipmentPrefs();
            StatusBinder status = StartBinder(statusPrefs);
            EquipmentBinder equipment = StartEquipmentBinder(equipmentPrefs);
            yield return Frames();
            status.ToggleWindow();
            equipment.ToggleWindow();
            yield return Frames();

            yield return Click(status.View.Window.Q<Button>("window-minimize"));
            Assert.IsTrue(status.View.Window.Collapsed);
            Assert.IsFalse(equipment.View.Window.Collapsed);
            Assert.IsFalse(equipmentPrefs.Collapsed);

            yield return Click(status.View.Window.Q<Button>("window-minimize"));
            yield return Click(equipment.View.Window.Q<Button>("window-minimize"));
            Assert.IsTrue(equipment.View.Window.Collapsed);
            Assert.IsFalse(status.View.Window.Collapsed);
            Assert.IsFalse(statusPrefs.Collapsed);
        }
    }
}
