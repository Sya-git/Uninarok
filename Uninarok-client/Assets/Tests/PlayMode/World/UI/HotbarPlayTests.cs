using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.SkillData;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.Units.Editor;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0020 FR-1 a FR-3, FR-7 a FR-12 (PLAN-0020 4.6 a 4.8, 6): a vista da barra de atalhos num UiRoot de verdade, com o
    // mouse do Input System e a sessão simulada (sem servidor e sem ícones do cliente), e as teclas pelo HotbarBinder.
    public class HotbarPlayTests : InputTestFixture
    {
        sealed class MemoryPrefs : IHotbarPrefs
        {
            public int Tab { get; set; }
            public int Rows { get; set; } = 1;
            public HotbarHidden Hidden { get; set; }
        }

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        const int Basic = 1, Bash = 5, FireBolt = 19, Heal = 28;
        const int Q = OwnHotkeys.SlotsPerBar, S = 2 * OwnHotkeys.SlotsPerBar + 1, Extra = OwnHotkeys.FirstExtra;
        // As chaves do WindowPositionStore do UiRoot: o que o responsável tiver guardado volta no fim.
        static readonly string[] PositionKeys =
            { "Uninarok.UI.Window." + HotbarView.BarsId, "Uninarok.UI.Window." + HotbarView.ExtrasId };
        static readonly Vector2 BarsAt = new Vector2(100f, 200f), ExtrasAt = new Vector2(500f, 200f);

        readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        readonly MemoryPrefs _prefs = new MemoryPrefs();
        GameObject _go;
        UiRoot _root;
        Mouse _mouse;
        Keyboard _keyboard;
        readonly List<GameObject> _objects = new List<GameObject>();   // os do binder
        UiWorldBinder _ui;
        HotbarBinder _binder;
        FakeNetworkClient _client;
        FakeClock _local;
        NetworkFlow _flow;
        ServerClock _clock;
        WorldSession _session;
        SkillDatabase _db;
        HotbarModel _model;
        HotbarView _view;
        HotbarSkin _skin;
        uint _own;

        public override void Setup()
        {
            base.Setup();
            _savedPositions.Clear();
            foreach (string key in PositionKeys)
            {
                if (PlayerPrefs.HasKey(key)) _savedPositions[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            _prefs.Tab = 0;
            _prefs.Rows = 1;
            _prefs.Hidden = HotbarHidden.Shown;
            _mouse = InputSystem.AddDevice<Mouse>();
            _model = null;
            _view = null;

            _go = new GameObject("Hotbar UI");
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
            _skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>("Assets/Data/UI/HotbarSkin.asset");
        }

        [UnityTearDown]
        public IEnumerator TearDownHotbar()
        {
            // Primeiro o binder, que lê a sessão a cada frame.
            foreach (var go in _objects) UnityEngine.Object.Destroy(go);
            _objects.Clear();
            UnityEngine.Object.Destroy(_go);
            yield return null;
            _session?.Dispose();
            _flow?.Dispose();
            foreach (var o in _created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _created.Clear();
            foreach (string key in PositionKeys)
            {
                if (_savedPositions.TryGetValue(key, out string value)) PlayerPrefs.SetString(key, value);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        // ---- montagem ----

        T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(a);
            _created.Add(a);
            return a;
        }

        // Bash com SP por nível; Fire Bolt com níveis separados e sem SP.
        SkillDatabase BuildDb()
        {
            var sp = new[] { 8, 8, 8, 8, 8, 15, 15, 15, 15, 15 };
            SkillRecord Record(int id, bool separate = false, int spCount = 0) => new SkillRecord
            {
                Id = id, IdName = "SK_" + id, Names = new[] { "n" + id, "n" + id, "n" + id, "n" + id }, MaxLevel = 10,
                SeparateLevels = separate, FirstSp = 0, SpCount = spCount,
            };
            var records = new[] { Record(Basic), Record(Bash, false, sp.Length), Record(FireBolt, true), Record(Heal) };
            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c => { c.Skills = records; c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; c.SpAmounts = sp; }),
                Make<SkillMotionAsset>(m => { m.Rows = new SkillMotionRow[0]; m.Defaults = new SkillMotion[3]; }),
                Make<EffectTableAsset>(e => { e.Entries = new EffectEntry[0]; e.Parts = new EffectPart[0]; e.Names = new EffectNameId[0]; }),
                Make<SkillEffectAsset>(s =>
                {
                    s.Rows = new SkillEffectRow[0]; s.Refs = new SkillEffectRef[0]; s.GroundUnits = new GroundUnitEffect[0];
                    s.CastAuraByElement = new int[10]; s.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
                }),
                Make<SkillMessageAsset>(g => g.Messages = new SkillMessage[0]),
                Make<SkillConstantsAsset>(k => k.Constants = new SkillConstant[0]));
        }

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        static SKILL_LIST List(params (int Id, int Level, int Sp)[] skills)
        {
            var b = new StringBuilder();
            foreach (var s in skills)
                b.Append(Le16(s.Id)).Append(Le(1u)).Append(Le16(s.Level)).Append(Le16(s.Sp)).Append(Le16(9)).Append('0', 48).Append("00");
            return new SKILL_LIST(Hex(b.ToString()));
        }

        static HotkeyEntry Skill(int id, int level) => new HotkeyEntry(HotkeyEntry.TypeSkill, (uint)id, (short)level);

        void Deliver(int tab, params (int Index, HotkeyEntry Entry)[] filled)
        {
            var entries = new HotkeyEntry[HOTKEY_LIST.Entries];
            foreach (var f in filled) entries[f.Index] = f.Entry;
            var b = new StringBuilder("00").Append(Le16(tab));
            foreach (var e in entries) b.Append($"{e.Type:X2}").Append(Le(e.Id)).Append(Le16(e.Count));
            _client.Deliver(new HOTKEY_LIST(Hex(b.ToString())));
        }

        void PostDelay(uint ms) =>
            _client.Deliver(new STATUS_CHANGE(Hex(Le16(46) + Le(_own) + "01" + Le(ms) + Le(ms) + Le(0u) + Le(0u) + Le(0u))));

        void Cooldown(int skill, uint ms) => _client.Deliver(new SKILL_COOLDOWN(Hex(Le16(skill) + Le(ms))));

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
            _own = _flow.Context.AccountId;

            _db = BuildDb();
            _session.UseSkills(Make<SkillSettings>(), _db, new FakeSoundCentre());
            _client.Deliver(List((Basic, 9, 0), (Bash, 10, 15), (FireBolt, 5, 12), (Heal, 7, 13)));
        }

        // Aba 1: Bash no slot 0 (barra 0), Fire Bolt 3 no 1, uma skill não aprendida no 2, Heal no Q e num extra.
        // Aba 2: Heal no slot 0 e Bash num extra.
        void OpenBar(HotbarSkin skin = null, bool place = true)
        {
            BuildSession();
            Deliver(0, (0, Skill(Bash, 10)), (1, Skill(FireBolt, 3)), (2, Skill(99, 1)), (Q, Skill(Heal, 7)), (Extra, Skill(Bash, 10)));
            Deliver(1, (0, Skill(Heal, 7)), (Extra, Skill(Bash, 10)));
            _model = new HotbarModel(_prefs);
            NewView(skin != null ? skin : _skin);
            if (place) _view.Place(BarsAt, ExtrasAt);
        }

        void NewView(HotbarSkin skin)
        {
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hotbar/Hotbar.uss");
            _view = new HotbarView(_root, skin, style,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/Hotbar.uxml"),
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/HotbarSlot.uxml"), null, id => "Skill " + id);
            _view.Bind(_model);
        }

        // ---- ponteiro e quadros ----

        // O que o HotbarBinder faz por frame (PLAN-0020 4.8), para os testes só da vista.
        IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++)
            {
                _model?.Sync(_session, _db, _clock.Now);
                _view?.Refresh();
                yield return null;
            }
        }

        Vector2 ToScreen(Vector2 panel)
        {
            var panelSize = _root.HudLayer.panel.visualTree.layout.size;
            return new Vector2(panel.x * Screen.width / panelSize.x, Screen.height - panel.y * Screen.height / panelSize.y);
        }

        IEnumerator MoveTo(Vector2 panel)
        {
            Move(_mouse.position, ToScreen(panel + new Vector2(-2f, 0f)));
            yield return null;
            Move(_mouse.position, ToScreen(panel));
            yield return Frames();
        }

        IEnumerator Click(VisualElement element)
        {
            yield return MoveTo(element.worldBound.center);
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return Frames();
        }

        IEnumerator Drag(Vector2 from, Vector2 to)
        {
            yield return MoveTo(from);
            Press(_mouse.leftButton);
            yield return null;
            Move(_mouse.position, ToScreen(Vector2.Lerp(from, to, 0.5f)));
            yield return null;
            Move(_mouse.position, ToScreen(to));
            yield return null;
            Release(_mouse.leftButton);
            yield return Frames();
        }

        // Um ponto do fundo da moldura: entre o primeiro e o segundo slot da barra 0; no extra, à direita dos slots.
        Vector2 BarsGrip => _view.Bars.worldBound.position + new Vector2(42f, 15f);
        Vector2 ExtrasGrip => _view.Extras.worldBound.position + new Vector2(68f, 15f);

        static bool Visible(VisualElement e) => e.resolvedStyle.display == DisplayStyle.Flex;

        static void AssertAt(VisualElement block, VisualElement element, float x, float y, float width, float height)
        {
            Rect r = element.worldBound;
            Vector2 at = r.position - block.worldBound.position;
            Assert.AreEqual(x, at.x, 1f, element.name + " x");
            Assert.AreEqual(y, at.y, 1f, element.name + " y");
            Assert.AreEqual(width, r.width, 1f, element.name + " largura");
            Assert.AreEqual(height, r.height, 1f, element.name + " altura");
        }

        void AssertInside(VisualElement element)
        {
            Rect area = _root.HudLayer.worldBound;
            Rect r = element.worldBound;
            Assert.IsTrue(r.xMin >= area.xMin - 0.5f && r.yMin >= area.yMin - 0.5f && r.xMax <= area.xMax + 0.5f && r.yMax <= area.yMax + 0.5f,
                $"{element.name} {r} fora de {area}");
        }

        // ---- layout ----

        [UnityTest]
        public IEnumerator Layout_FollowsThePlan()
        {
            OpenBar();
            yield return Frames();

            Assert.AreSame(_root.HudLayer, _view.Bars.parent);
            Assert.AreSame(_root.HudLayer, _view.Extras.parent);
            Assert.IsTrue(_view.Bars.ClassListContains("ui-blocks-world") && _view.Extras.ClassListContains("ui-blocks-world"));
            Assert.AreEqual(290f, _view.Bars.worldBound.width, 1f);
            Assert.AreEqual(43f, _view.Bars.worldBound.height, 1f);
            Assert.AreEqual(77f, _view.Extras.worldBound.width, 1f);
            Assert.AreEqual(34f, _view.Extras.worldBound.height, 1f);
            Assert.AreSame(_skin.LastBarFrame, _view.FrameAt(0).resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(_skin.ExtraFrame, _view.Extras.resolvedStyle.backgroundImage.sprite);

            AssertAt(_view.Bars, _view.SlotAt(0), 15f, 4f, 25f, 25f);
            AssertAt(_view.Bars, _view.SlotAt(8), 15f + 8 * 29f, 4f, 25f, 25f);
            AssertAt(_view.Extras, _view.SlotAt(Extra), 4f, 4f, 25f, 25f);
            AssertAt(_view.Extras, _view.SlotAt(Extra + 1), 33f, 4f, 25f, 25f);
            AssertAt(_view.Bars, _view.VersionButton, 2f, 4f, 10f, 26f);
            AssertAt(_view.Bars, _view.CloseButton, 276f, 2f, 11f, 11f);
            Assert.AreEqual(43f, _view.MoreButton.worldBound.yMax - _view.Bars.worldBound.yMin, 1f, "na aba de baixo");
            Assert.Greater(_view.MoreButton.worldBound.xMin - _view.Bars.worldBound.xMin, 248f, "à direita");
            Assert.AreEqual("10", _view.SlotAt(0).LevelLabel.text);
            Assert.AreEqual("3", _view.SlotAt(1).LevelLabel.text, "o nível gravado (FR-5)");
            Assert.AreEqual(string.Empty, _view.SlotAt(3).LevelLabel.text);
        }

        [UnityTest]
        public IEnumerator MissingPieces_WarnOnceEach_AndUseThePlainStyle()
        {
            int warnings = 0;
            void OnLog(string message, string stack, LogType type)
            {
                if (type == LogType.Warning && message.StartsWith("[HotbarSkin]")) warnings++;
            }
            Application.logMessageReceived += OnLog;
            try
            {
                OpenBar(Make<HotbarSkin>());
                yield return Frames();
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }

            Assert.AreEqual(12, warnings);
            Assert.IsTrue(_view.FrameAt(0).ClassListContains("hotbar-bar--plain"));
            Assert.IsTrue(_view.Extras.ClassListContains("hotbar-extra--plain"));
            Assert.AreEqual("▼", _view.MoreButton.Q<Label>().text);
            Assert.AreEqual(2, _view.VersionButton.Query<Label>().ToList().Count, "1 em cima, 2 embaixo");
            AssertAt(_view.Bars, _view.VersionButton, 2f, 4f, 10f, 26f);
        }

        // ---- setas, versão, X e clique ----

        [UnityTest]
        public IEnumerator Arrows_AddAndRemoveBars_BetweenOneAndFour()
        {
            OpenBar();
            yield return Frames();

            Assert.IsFalse(Visible(_view.FewerButton), "com 1 barra só a seta para baixo");
            Assert.IsTrue(Visible(_view.MoreButton));

            for (int rows = 2; rows <= 4; rows++)
            {
                yield return Click(_view.MoreButton);
                Assert.AreEqual(rows, _model.Rows);
                Assert.AreEqual(34f * (rows - 1) + 43f, _view.Bars.worldBound.height, 1f, $"altura com {rows}");
            }
            Assert.IsTrue(Visible(_view.FrameAt(3)));
            Assert.AreSame(_skin.BarFrame, _view.FrameAt(0).resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(_skin.LastBarFrame, _view.FrameAt(3).resolvedStyle.backgroundImage.sprite);
            AssertAt(_view.Bars, _view.SlotAt(Q), 15f, 38f, 25f, 25f);
            Assert.IsFalse(_view.MoreButton.enabledSelf);
            Assert.AreSame(_skin.MoreDisabled, _view.MoreButton.resolvedStyle.backgroundImage.sprite);
            Assert.IsTrue(Visible(_view.FewerButton));
            yield return Click(_view.MoreButton);
            Assert.AreEqual(4, _model.Rows);

            for (int i = 0; i < 3; i++) yield return Click(_view.FewerButton);

            Assert.AreEqual(1, _model.Rows);
            Assert.AreEqual(43f, _view.Bars.worldBound.height, 1f);
            Assert.IsFalse(Visible(_view.FrameAt(1)));
            Assert.IsFalse(Visible(_view.FewerButton));
            Assert.IsTrue(_view.MoreButton.enabledSelf);
            Assert.AreEqual(34f, _view.Extras.worldBound.height, 1f, "as setas não afetam o bloco extra (FR-11)");
        }

        [UnityTest]
        public IEnumerator VersionButton_SwapsTheSlots_AndShowsTheCurrentOne()
        {
            OpenBar();
            yield return Frames();
            Assert.AreSame(_skin.TabOne, _view.VersionButton.resolvedStyle.backgroundImage.sprite);

            yield return Click(_view.VersionButton);

            Assert.AreEqual(1, _model.Tab);
            Assert.AreEqual(1, _prefs.Tab);
            Assert.AreSame(_skin.TabTwo, _view.VersionButton.resolvedStyle.backgroundImage.sprite);
            Assert.AreEqual("7", _view.SlotAt(0).LevelLabel.text, "Heal na versão 2");
            Assert.AreEqual(string.Empty, _view.SlotAt(1).LevelLabel.text);
            Assert.AreEqual("10", _view.SlotAt(Extra).LevelLabel.text);

            yield return Click(_view.VersionButton);

            Assert.AreEqual(0, _model.Tab);
            Assert.AreEqual("10", _view.SlotAt(0).LevelLabel.text);
        }

        [UnityTest]
        public IEnumerator CloseButton_HidesBothBlocks_AndShowingBringsBothBack()
        {
            _prefs.Rows = 3;
            OpenBar();
            yield return Frames();

            yield return Click(_view.CloseButton);

            Assert.IsFalse(_model.Shown);
            Assert.IsFalse(Visible(_view.Bars));
            Assert.IsFalse(Visible(_view.Extras));

            _model.Cycle();
            yield return Frames();

            Assert.IsTrue(Visible(_view.Bars));
            Assert.IsTrue(Visible(_view.Extras));
            Assert.AreEqual(34f * 2 + 43f, _view.Bars.worldBound.height, 1f, "como estavam (FR-10)");
        }

        [UnityTest]
        public IEnumerator Click_OnASlot_UsesItsSkill()
        {
            OpenBar();
            yield return Frames();

            yield return Click(_view.SlotAt(0));

            Assert.AreEqual(Bash, _session.SkillUse.ArmedSkill);
        }

        [UnityTest]
        public IEnumerator Escape_DoesNotCloseTheBars()
        {
            OpenBar();
            yield return Frames();

            // O Esc só fecha o que está no UiWindowManager (PLAN-0018 4.4), e os blocos não entram nele.
            Assert.IsFalse(_root.Windows.CloseFront());
            _root.Windows.CloseAll();
            yield return Frames();

            Assert.IsNotInstanceOf<UiWindow>(_view.Bars);
            Assert.IsTrue(Visible(_view.Bars));
            Assert.IsTrue(Visible(_view.Extras));
        }

        // ---- mover ----

        [UnityTest]
        public IEnumerator Blocks_MoveSeparately_ByTheFrameBackground()
        {
            OpenBar();
            yield return Frames();
            Vector2 bars = _view.Bars.layout.position, extras = _view.Extras.layout.position;
            var delta = new Vector2(60f, 40f);

            yield return Drag(BarsGrip, BarsGrip + delta);

            Assert.AreEqual(bars.x + delta.x, _view.Bars.layout.x, 2f);
            Assert.AreEqual(bars.y + delta.y, _view.Bars.layout.y, 2f);
            Assert.AreEqual(extras, _view.Extras.layout.position, "o extra não se move");

            bars = _view.Bars.layout.position;
            yield return Drag(ExtrasGrip, ExtrasGrip + delta);

            Assert.AreEqual(extras.x + delta.x, _view.Extras.layout.x, 2f);
            Assert.AreEqual(bars, _view.Bars.layout.position, "as barras não se movem");

            Vector2 slot = _view.SlotAt(0).worldBound.center;
            // Solta ainda sobre as barras: sem captura, um PointerUp fora de qualquer elemento se perde e o botão fica preso no painel.
            yield return Drag(slot, slot + new Vector2(60f, 0f));

            Assert.AreEqual(bars, _view.Bars.layout.position, "um slot não arrasta o bloco");
        }

        [UnityTest]
        public IEnumerator Blocks_StayInsideTheScreen_AlsoWhenTheBarsGrow()
        {
            OpenBar();
            yield return Frames();
            Vector2 area = _root.HudLayer.layout.size;

            yield return Drag(BarsGrip, area - new Vector2(3f, 3f));
            yield return Drag(ExtrasGrip, new Vector2(2f, 2f));

            AssertInside(_view.Bars);
            AssertInside(_view.Extras);
            Assert.AreEqual(area.y, _view.Bars.worldBound.yMax, 1f, "encostado embaixo");

            _model.More();
            _model.More();
            _model.More();
            yield return Frames();

            Assert.AreEqual(34f * 3 + 43f, _view.Bars.worldBound.height, 1f);
            AssertInside(_view.Bars);
        }

        [UnityTest]
        public IEnumerator Positions_AreRemembered_AndTheDefaultOnlyWithoutOne()
        {
            OpenBar();
            yield return Frames();
            Assert.AreEqual(BarsAt, _view.Bars.layout.position, "sem posição lembrada, a inicial");
            Assert.AreEqual(ExtrasAt, _view.Extras.layout.position);

            yield return Drag(BarsGrip, BarsGrip + new Vector2(50f, 30f));
            yield return Drag(ExtrasGrip, ExtrasGrip + new Vector2(-40f, 20f));
            Vector2 bars = _view.Bars.layout.position, extras = _view.Extras.layout.position;

            _view.Bars.RemoveFromHierarchy();
            _view.Extras.RemoveFromHierarchy();
            NewView(_skin);
            _view.Place(Vector2.zero, Vector2.zero);
            yield return Frames();

            Assert.AreEqual(bars.x, _view.Bars.layout.x, 1f);
            Assert.AreEqual(bars.y, _view.Bars.layout.y, 1f);
            Assert.AreEqual(extras.x, _view.Extras.layout.x, 1f);
            Assert.AreEqual(extras.y, _view.Extras.layout.y, 1f);
        }

        // ---- estado ----

        [UnityTest]
        public IEnumerator Veils_OfDelayAndCooldown_AddUp()
        {
            _prefs.Rows = 2;
            OpenBar();
            yield return Frames();
            HotbarSlotView bash = _view.SlotAt(0), heal = _view.SlotAt(Q), notLearned = _view.SlotAt(2);
            Assert.IsFalse(Visible(bash.DelayVeil) || Visible(bash.CooldownVeil));
            Assert.IsTrue(notLearned.Icon.ClassListContains("hotbar-slot__icon--unlearned"));
            Assert.AreEqual(string.Empty, notLearned.LevelLabel.text);

            PostDelay(500);
            Cooldown(Bash, 1000);
            yield return Frames();

            Assert.IsTrue(Visible(bash.DelayVeil) && Visible(bash.CooldownVeil), "os dois véus no Bash");
            Assert.IsTrue(Visible(heal.DelayVeil));
            Assert.IsFalse(Visible(heal.CooldownVeil));
            Assert.IsFalse(Visible(notLearned.DelayVeil) || Visible(_view.SlotAt(3).DelayVeil), "sem skill aprendida, sem véu");
            Assert.AreEqual(bash.DelayVeil.worldBound, bash.CooldownVeil.worldBound, "um sobre o outro");
            Assert.AreEqual(24f, bash.CooldownVeil.worldBound.width, 0.5f, "do tamanho do ícone");
            Assert.AreEqual(PickingMode.Ignore, bash.CooldownVeil.pickingMode);
            Assert.Less(bash.CooldownVeil.resolvedStyle.backgroundColor.r, bash.DelayVeil.resolvedStyle.backgroundColor.r, "o cooldown é mais escuro");

            _local.AdvanceMs(600);
            yield return Frames();

            Assert.IsFalse(Visible(bash.DelayVeil) || Visible(heal.DelayVeil));
            Assert.IsTrue(Visible(bash.CooldownVeil), "o cooldown termina depois");

            _local.AdvanceMs(500);
            yield return Frames();

            Assert.IsFalse(Visible(bash.CooldownVeil));
        }

        // ---- tooltip ----

        IEnumerator Hover(int index, string expected)
        {
            yield return MoveTo(_view.SlotAt(index).worldBound.center);
            if (expected == null)
            {
                Assert.IsFalse(Visible(_view.Tooltip), $"slot {index}: nada");
                yield break;
            }
            Assert.IsTrue(Visible(_view.Tooltip), $"slot {index}");
            Assert.AreEqual(expected, _view.Tooltip.text, $"slot {index}");
        }

        [UnityTest]
        public IEnumerator Tooltip_ShowsKeyNameAndLevel_OnlyTheKeyWhenEmpty_AndNothingOnAnEmptyExtra()
        {
            _prefs.Rows = 2;
            OpenBar();
            yield return Frames();

            yield return Hover(0, "1\nSkill 5\nUse Lv 10 (Sp.: 15)");
            Assert.AreSame(_root.Overlay, _view.Tooltip.parent);
            Assert.AreEqual(PickingMode.Ignore, _view.Tooltip.pickingMode);
            Assert.Greater(_view.Tooltip.worldBound.height, 30f, "três linhas");

            yield return Hover(1, "2\nSkill 19\nUse Lv 3");   // nível abaixo do aprendido e sem SP no catálogo
            yield return Hover(2, "3\nSkill 99");             // não aprendida: sem nível
            yield return Hover(3, "4");
            yield return Hover(Q, "Q\nSkill 28\nUse Lv 7 (Sp.: 13)");
            yield return Hover(Extra, "Skill 5\nUse Lv 10 (Sp.: 15)");
            yield return Hover(Extra + 1, null);

            yield return Hover(0, "1\nSkill 5\nUse Lv 10 (Sp.: 15)");
            yield return MoveTo(new Vector2(5f, 5f));
            Assert.IsFalse(Visible(_view.Tooltip), "o ponteiro saiu");
        }

        [UnityTest]
        public IEnumerator Tooltip_StaysInsideTheScreen()
        {
            OpenBar(place: false);
            _view.Place(new Vector2(100000f, 100000f), Vector2.zero);   // o clamp leva as barras para o canto
            yield return Frames();
            AssertInside(_view.Bars);

            yield return Hover(8, "9");
            yield return Hover(0, "1\nSkill 5\nUse Lv 10 (Sp.: 15)");

            AssertInside(_view.Tooltip);
        }

        // ---- teclas e binder (PLAN-0020 4.8) ----

        // O HotbarBinder de verdade, com um UiWorldBinder sem World: o InGame é posto à mão e o HotkeysAllowed é o dele.
        void StartBinder(bool inGame = true, Action<HotbarBinder> configure = null)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            BuildSession();
            // Bash no 1, Heal no Q, Fire Bolt no S (barra 2).
            Deliver(0, (0, Skill(Bash, 10)), (Q, Skill(Heal, 7)), (S, Skill(FireBolt, 3)), (Extra, Skill(Bash, 10)));

            _ui = TestObject("Ui Binder").AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _ui.gameObject.SetActive(true);
            SetInGame(inGame);

            var actions = UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(actions);
            actions.FindActionMap("World").Enable();

            _binder = TestObject("Hotbar Binder").AddComponent<HotbarBinder>();
            _binder.Ui = _ui;
            _binder.Root = _root;
            _binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hotbar/Hotbar.uss");
            _binder.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/Hotbar.uxml");
            _binder.SlotTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Hotbar/HotbarSlot.uxml");
            _binder.Skin = _skin;
            _binder.UseSources(_session, _db, _clock, actions, _prefs);
            configure?.Invoke(_binder);
            _binder.gameObject.SetActive(true);
        }

        GameObject TestObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _objects.Add(go);
            return go;
        }

        // O setter é privado: no jogo quem liga é o mapa carregado e quem desliga é a saída do mundo.
        void SetInGame(bool inGame) => typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(_ui, inGame);

        // No InputTestFixture só há um quadro de input quando o teste pede: sem isto a tecla seguiria "apertada neste quadro".
        static IEnumerator InputFrames(int n = 3)
        {
            for (int i = 0; i < n; i++)
            {
                InputSystem.Update();
                yield return null;
            }
        }

        // Aperta e solta a tecla (com o modificador, se houver), conferindo a skill armada no quadro do aperto. Um quadro entre
        // um evento e outro: dois no mesmo quadro podem se sobrescrever, e a tecla ficaria presa.
        IEnumerator Tap(ButtonControl key, int expectedSkill, ButtonControl modifier = null)
        {
            _session.SkillUse.Cancel();
            if (modifier != null)
            {
                Press(modifier);
                yield return InputFrames(1);
            }
            Press(key);
            yield return null;
            Assert.AreEqual(expectedSkill, _session.SkillUse.ArmedSkill,
                (modifier != null ? modifier.name + "+" : string.Empty) + key.name);
            yield return InputFrames(1);
            Release(key);
            yield return InputFrames(1);
            if (modifier == null) yield break;
            Release(modifier);
            yield return InputFrames(1);
        }

        void AssertBlocks(bool visible, string when)
        {
            Assert.AreEqual(visible, Visible(_binder.View.Bars), "barras: " + when);
            Assert.AreEqual(visible, Visible(_binder.View.Extras), "extra: " + when);
        }

        [UnityTest]
        public IEnumerator Keys_1_And_Q_UseTheirSlots_OncePerPress()
        {
            StartBinder();
            yield return InputFrames();

            yield return Tap(_keyboard.digit1Key, Bash);
            yield return Tap(_keyboard.qKey, Heal);   // a barra 1 não está visível (FR-1)
            yield return Tap(_keyboard.digit2Key, 0);   // slot vazio

            _session.SkillUse.Cancel();
            Press(_keyboard.digit1Key);
            yield return null;
            Assert.AreEqual(Bash, _session.SkillUse.ArmedSkill);
            _session.SkillUse.Cancel();
            yield return InputFrames(5);
            Assert.AreEqual(0, _session.SkillUse.ArmedSkill, "segurar não repete");
        }

        [UnityTest]
        public IEnumerator Keys_WithAltOrCtrl_UseNothing()
        {
            StartBinder();
            yield return InputFrames();

            yield return Tap(_keyboard.sKey, 0, _keyboard.leftAltKey);
            yield return Tap(_keyboard.sKey, 0, _keyboard.rightAltKey);
            yield return Tap(_keyboard.digit1Key, 0, _keyboard.leftCtrlKey);
            yield return Tap(_keyboard.digit1Key, 0, _keyboard.rightCtrlKey);
            yield return Tap(_keyboard.sKey, FireBolt);   // sem modificador, o slot de S vale
        }

        [UnityTest]
        public IEnumerator Keys_WithHotkeysNotAllowed_UseNothing()
        {
            StartBinder();
            yield return InputFrames();

            // Digitando num campo de texto.
            var field = new TextField();
            _root.HudLayer.Add(field);
            field.Focus();
            yield return InputFrames();
            Assert.IsFalse(_ui.HotkeysAllowed, "o campo tem o foco");
            yield return Tap(_keyboard.digit1Key, 0);
            yield return Tap(_keyboard.f12Key, 0);
            Assert.AreEqual(1, _binder.Model.Rows, "F12 digitando");
            field.RemoveFromHierarchy();
            yield return InputFrames();

            // Com a entrada do jogo desligada os atalhos não valem.
            var input = TestObject("Own Input").AddComponent<OwnInput>();
            input.InputEnabled = false;
            _ui.Input = input;
            yield return Tap(_keyboard.digit1Key, 0);
            _ui.Input = null;

            SetInGame(false);
            yield return Tap(_keyboard.digit1Key, 0);
            SetInGame(true);
            yield return Tap(_keyboard.digit1Key, Bash);
        }

        [UnityTest]
        public IEnumerator F12_And_X_ChangeTheVisibilityOfBothBlocks()
        {
            StartBinder();
            yield return InputFrames();
            AssertBlocks(true, "no começo");

            for (int rows = 2; rows <= 4; rows++)
            {
                yield return Tap(_keyboard.f12Key, 0);
                Assert.AreEqual(rows, _binder.Model.Rows);
                Assert.AreEqual(34f * (rows - 1) + 43f, _binder.View.Bars.worldBound.height, 1f);
            }
            yield return Tap(_keyboard.f12Key, 0);
            AssertBlocks(false, "o F12 depois das 4");
            yield return Tap(_keyboard.digit1Key, Bash);   // as teclas valem escondidas (FR-1)

            yield return Tap(_keyboard.f12Key, 0);
            AssertBlocks(true, "o F12 seguinte");
            Assert.AreEqual(1, _binder.Model.Rows);

            yield return Click(_binder.View.CloseButton);
            AssertBlocks(false, "o X");
            yield return Tap(_keyboard.qKey, Heal);   // FR-10

            yield return Tap(_keyboard.f12Key, 0);
            AssertBlocks(true, "o F12 depois do X");
        }

        [UnityTest]
        public IEnumerator Binder_HidesTheBlocksOutOfGame()
        {
            StartBinder(inGame: false);
            yield return InputFrames();
            AssertBlocks(false, "antes de entrar");

            SetInGame(true);
            yield return InputFrames();
            AssertBlocks(true, "no jogo");
            Assert.AreEqual("10", _binder.View.SlotAt(0).LevelLabel.text, "o Sync do binder");

            SetInGame(false);
            yield return InputFrames();
            AssertBlocks(false, "depois de sair");
        }

        [UnityTest]
        public IEnumerator Binder_DefaultPositions_ComeFromItsFields()
        {
            var ratio = new Vector2(0.4f, 0.5f);
            var offset = new Vector2(10f, 20f);
            StartBinder(configure: b => { b.BarsDefaultRatio = ratio; b.ExtrasDefaultOffset = offset; });
            yield return InputFrames(5);

            Rect area = _root.HudLayer.layout;
            Rect bars = _binder.View.Bars.layout, extras = _binder.View.Extras.layout;
            Assert.AreEqual(ratio.x * area.width, bars.center.x, 1f, "centro");
            Assert.AreEqual(ratio.y * area.height, bars.yMax, 1f, "base");
            Assert.AreEqual(bars.xMax + offset.x, extras.x, 1f);
            Assert.AreEqual(bars.y + offset.y, extras.y, 1f);
        }
    }
}
