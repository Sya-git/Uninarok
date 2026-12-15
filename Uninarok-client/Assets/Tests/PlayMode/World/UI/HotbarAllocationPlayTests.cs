using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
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
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0020 FR-1, FR-3, FR-8 (PLAN-0020 5, 6): com as 4 barras cheias e visíveis, paradas, a barra de atalhos não aloca por
    // frame em nenhuma das duas versões. Mede o Update (as 36 teclas) e o LateUpdate (Sync e Refresh) do HotbarBinder, que são o
    // nosso código por frame; o trabalho interno do painel do UI Toolkit fica fora do delegado medido.
    public class HotbarAllocationPlayTests : InputTestFixture
    {
        sealed class MemoryPrefs : IHotbarPrefs
        {
            public int Tab { get; set; }
            public int Rows { get; set; } = OwnHotkeys.Bars;
            public HotbarHidden Hidden { get; set; }
        }

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        const int Basic = 1, Heal = 28, IncAgi = 29;
        const int WarmUpFrames = 20;
        const int MeasuredFrames = 120;

        // Os slots de cada versão repetem estas skills em rodízio; o nível aprendido é o que o slot mostra.
        static readonly (int Id, int Level)[] Learned = { (Basic, 9), (Heal, 10), (IncAgi, 5) };

        // As chaves do WindowPositionStore do UiRoot: o que o responsável tiver guardado volta no fim.
        static readonly string[] PositionKeys =
        {
            "Uninarok.UI.Window." + HotbarView.BarsId, "Uninarok.UI.Window." + HotbarView.ExtrasId,
        };

        readonly Dictionary<string, string> _savedPositions = new Dictionary<string, string>();
        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        readonly List<GameObject> _objects = new List<GameObject>();   // os do binder
        GameObject _go;
        UiRoot _root;
        UiWorldBinder _ui;
        HotbarBinder _binder;
        FakeNetworkClient _client;
        FakeClock _local;
        NetworkFlow _flow;
        ServerClock _clock;
        WorldSession _session;
        SkillDatabase _db;

        public override void Setup()
        {
            base.Setup();
            _savedPositions.Clear();
            foreach (string key in PositionKeys)
            {
                if (PlayerPrefs.HasKey(key)) _savedPositions[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();

            _go = new GameObject("Hotbar Allocation UI");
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

        // ---- montagem (a mesma dos outros testes da barra) ----

        T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(a);
            _created.Add(a);
            return a;
        }

        SkillDatabase BuildDb()
        {
            SkillRecord Record(int id, bool separate = false) => new SkillRecord
            {
                Id = id, IdName = "SK_" + id, Names = new[] { "n" + id, "n" + id, "n" + id, "n" + id }, MaxLevel = 10,
                SeparateLevels = separate,
            };
            var records = new[] { Record(Basic), Record(Heal, true), Record(IncAgi) };
            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c =>
                {
                    c.Skills = records; c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; c.SpAmounts = new int[0];
                }),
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

        static SKILL_LIST List()
        {
            var b = new StringBuilder();
            foreach (var s in Learned)
                b.Append(Le16(s.Id)).Append(Le(1u)).Append(Le16(s.Level)).Append(Le16(10)).Append(Le16(9)).Append('0', 48).Append("00");
            return new SKILL_LIST(Hex(b.ToString()));
        }

        // Os 38 slots da versão com skill; a versão 2 começa o rodízio uma skill adiante, para os níveis diferirem.
        void DeliverFullTab(int tab)
        {
            var b = new StringBuilder("00").Append(Le16(tab));
            for (int i = 0; i < HOTKEY_LIST.Entries; i++)
            {
                var s = Learned[(i + tab) % Learned.Length];
                b.Append($"{HotkeyEntry.TypeSkill:X2}").Append(Le((uint)s.Id)).Append(Le16(s.Level));
            }
            _client.Deliver(new HOTKEY_LIST(Hex(b.ToString())));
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

            _db = BuildDb();
            _session.UseSkills(Make<SkillSettings>(), _db, new FakeSoundCentre());
            _client.Deliver(List());
            DeliverFullTab(0);
            DeliverFullTab(1);
        }

        // Ícones no cache do binder, sem catálogo: nada se carrega por Addressables.
        SkillIconCache Icons()
        {
            var texture = new Texture2D(24, 24);
            var icon = Sprite.Create(texture, new Rect(0f, 0f, 24f, 24f), Vector2.zero);
            _created.Add(icon);
            _created.Add(texture);

            var cache = new SkillIconCache();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(SkillIconCache).GetField("_catalogRequested", flags).SetValue(cache, true);
            var icons = (Dictionary<int, Sprite>)typeof(SkillIconCache).GetField("_icons", flags).GetValue(cache);
            foreach (var s in Learned) icons[s.Id] = icon;
            return cache;
        }

        GameObject TestObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _objects.Add(go);
            return go;
        }

        IEnumerator StartBinder()
        {
            BuildSession();

            _ui = TestObject("Ui Binder").AddComponent<UiWorldBinder>();
            _ui.Root = _root;
            _ui.gameObject.SetActive(true);
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(_ui, true);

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
            _binder.Skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>("Assets/Data/UI/HotbarSkin.asset");
            _binder.UseSources(_session, _db, _clock, actions, new MemoryPrefs());
            typeof(HotbarBinder).GetField("_icons", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_binder, Icons());
            _binder.gameObject.SetActive(true);
            for (int i = 0; i < 5; i++) yield return null;
        }

        // ---- medição ----

        // Conta alocações pelo marcador "GC.Alloc": GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity.
        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        Action PerFrame(string method) => (Action)Delegate.CreateDelegate(typeof(Action), _binder,
            typeof(HotbarBinder).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));

        // O que está na tela é a versão pedida, cheia: sem isso o zero não provaria nada.
        void AssertFullAndVisible(int tab)
        {
            Assert.IsTrue(_ui.HotkeysAllowed, "o Update chega a ler as teclas");
            Assert.AreEqual(tab, _binder.Model.Tab);
            Assert.AreEqual(OwnHotkeys.Bars, _binder.Model.Rows);
            Rect area = _root.HudLayer.worldBound;
            for (int b = 0; b < OwnHotkeys.Bars; b++)
            {
                VisualElement bar = _binder.View.FrameAt(b);
                Assert.AreEqual(DisplayStyle.Flex, bar.resolvedStyle.display, "barra " + b);
                Assert.IsTrue(bar.worldBound.width > 0f && area.Overlaps(bar.worldBound), "barra " + b + " na tela");
            }
            for (int i = 0; i < OwnHotkeys.PerTab; i++)
            {
                HotbarSlotView slot = _binder.View.SlotAt(i);
                Assert.AreEqual(DisplayStyle.Flex, slot.Icon.resolvedStyle.display, "ícone do slot " + i);
                var shown = Learned[(i + tab) % Learned.Length];
                Assert.AreEqual(shown.Level.ToString(), slot.LevelLabel.text, "nível do slot " + i);
            }
        }

        // Aquece e depois mede o Update e o LateUpdate do binder, uma vez por frame, com a barra parada.
        IEnumerator Measure(int tab)
        {
            yield return StartBinder();
            if (tab != 0)
            {
                _binder.Model.SelectTab(tab);
                for (int i = 0; i < 3; i++) yield return null;
            }
            AssertFullAndVisible(tab);

            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");
            Action update = PerFrame("Update"), lateUpdate = PerFrame("LateUpdate");
            Action tick = () => { update(); lateUpdate(); };
            for (int f = 0; f < WarmUpFrames; f++) { tick(); yield return null; }

            int allocating = 0;
            for (int f = 0; f < MeasuredFrames; f++)
            {
                if (Allocates(tick)) allocating++;
                yield return null;
            }
            Debug.Log($"[Hotbar] zero-allocation versão {tab + 1}: {allocating} of {MeasuredFrames} frames allocated");
            Assert.AreEqual(0, allocating, $"frames da barra (versão {tab + 1}) que alocam, de {MeasuredFrames} (FR-1, FR-3, FR-8)");
        }

        // ---- casos ----

        [UnityTest]
        public IEnumerator FullAndVisible_Version1_AllocatesNothingPerFrame()
        {
            yield return Measure(0);
        }

        [UnityTest]
        public IEnumerator FullAndVisible_Version2_AllocatesNothingPerFrame()
        {
            yield return Measure(1);
        }
    }
}
