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

namespace Uninarok.World.PlayTests
{
    // SPEC-0019 FR-1, FR-8, FR-9 (PLAN-0019 5, 6): a janela de skills aberta e parada não aloca por frame, na grade (com o personagem)
    // e na lista. Mede o caminho do SkillWindowBinder.LateUpdate (Sync, Refresh da vista e Tick/SetLook do portrait), que é o nosso
    // código por frame; o trabalho interno do painel do UI Toolkit fica fora do delegado medido. "Parada" = sem eventos de entrada.
    public class SkillWindowAllocationPlayTests : InputTestFixture
    {
        sealed class MemoryStore : IWindowPositionStore
        {
            readonly Dictionary<string, Vector2> _positions = new Dictionary<string, Vector2>();
            public bool TryLoad(string id, out Vector2 position) => _positions.TryGetValue(id, out position);
            public void Save(string id, Vector2 position) => _positions[id] = position;
        }

        sealed class MemoryLevelStore : ISkillLevelStore
        {
            public void Load(int characterId, Dictionary<int, int> levels) => levels.Clear();
            public void Save(int characterId, Dictionary<int, int> levels) { }
        }

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        const int Basic = 1, Heal = 28, IncAgi = 29, DecAgi = 30, Acolyte = 4, Novice = 0;
        const int WarmUpFrames = 20;
        const int MeasuredFrames = 120;

        GameObject _go;
        PanelSettings _panelSettings;
        VisualElement _layer;
        UiWindowManager _manager;
        FakeNetworkClient _client;
        FakeClock _local;
        NetworkFlow _flow;
        ServerClock _clock;
        WorldSettings _worldSettings;
        SkillSettings _skillSettings;
        WorldSession _session;
        SkillDatabase _db;
        SkillWindowBinder _binder;
        SkillWindowPortrait _portrait;
        bool _hadMode;
        int _savedMode;
        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        public override void Setup()
        {
            base.Setup();
            _hadMode = PlayerPrefs.HasKey(PlayerPrefsSkillWindowModeStore.Key);
            _savedMode = PlayerPrefs.GetInt(PlayerPrefsSkillWindowModeStore.Key, 0);
            PlayerPrefs.DeleteKey(PlayerPrefsSkillWindowModeStore.Key);

            InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();
            _go = new GameObject("Skill Window Allocation UI");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            _panelSettings = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset"));
            document.panelSettings = _panelSettings;
            _go.SetActive(true);
            document.rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss"));
            _layer = new VisualElement { pickingMode = PickingMode.Ignore };
            _layer.style.position = Position.Absolute;
            _layer.style.width = 900f;
            _layer.style.height = 700f;
            document.rootVisualElement.Add(_layer);
            _manager = new UiWindowManager(_layer, new MemoryStore());
        }

        [UnityTearDown]
        public IEnumerator TearDownWindow()
        {
            _portrait?.Dispose();
            _portrait = null;
            UnityEngine.Object.Destroy(_go);
            yield return null;
            UnityEngine.Object.Destroy(_panelSettings);
            _session?.Dispose();
            _flow?.Dispose();
            foreach (var o in _created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _created.Clear();
            if (_hadMode) PlayerPrefs.SetInt(PlayerPrefsSkillWindowModeStore.Key, _savedMode);
            else PlayerPrefs.DeleteKey(PlayerPrefsSkillWindowModeStore.Key);
        }

        // ---- montagem (a mesma dos outros testes da janela) ----

        T Make<T>(Action<T> fill = null) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(a);
            _created.Add(a);
            return a;
        }

        SkillDatabase BuildDb()
        {
            var defs = new (int Id, int Max, bool Separate, (int, int)[] Needs)[]
            {
                (Basic, 9, false, null), (Heal, 10, true, null), (IncAgi, 10, false, new[] { (Heal, 3) }), (DecAgi, 10, false, new[] { (IncAgi, 1) }),
            };
            var skills = new List<SkillRecord>();
            var needs = new List<SkillPrerequisite>();
            foreach (var d in defs)
            {
                var r = new SkillRecord
                {
                    Id = d.Id, IdName = "SK_" + d.Id, Names = new[] { "n" + d.Id, "n" + d.Id, "n" + d.Id, "n" + d.Id },
                    MaxLevel = (byte)d.Max, FirstNeed = needs.Count, NeedCount = d.Needs?.Length ?? 0, SeparateLevels = d.Separate,
                };
                if (d.Id == Heal) { r.FirstSp = 0; r.SpCount = 10; }
                if (d.Needs != null) foreach (var (s, l) in d.Needs) needs.Add(new SkillPrerequisite { SkillId = s, Level = (byte)l });
                skills.Add(r);
            }
            var jobs = new[]
            {
                new JobRecord { Job = Novice, Name = "Novice", Parent = -1, FirstSkill = 0, SkillCount = 1, Covered = true },
                new JobRecord { Job = Acolyte, Name = "Acolyte", Parent = Novice, FirstSkill = 1, SkillCount = 3, Covered = true },
            };
            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c =>
                {
                    c.Skills = skills.ToArray(); c.Jobs = jobs; c.SkillIdsByJob = new[] { Basic, Heal, IncAgi, DecAgi };
                    c.SkillSlotsByJob = new[] { 0, 1, 2, 3 }; c.Prerequisites = needs.ToArray();
                    c.SpAmounts = new[] { 13, 16, 19, 22, 25, 28, 31, 34, 37, 40 };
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

        static SKILL_LIST List(params (int Id, int Level, bool Up, uint Inf)[] skills)
        {
            var b = new StringBuilder();
            foreach (var s in skills)
                b.Append(Le16(s.Id)).Append(Le(s.Inf)).Append(Le16(s.Level)).Append(Le16(10)).Append(Le16(9)).Append('0', 48).Append(s.Up ? "01" : "00");
            return new SKILL_LIST(Hex(b.ToString()));
        }

        static byte[] Character(int job, int points)
        {
            var c = new CharInfo
            {
                CharId = 140593, Hp = 40, MaxHp = 40, DefaultWalkSpeed = 150, Class = (short)job, Hair = 5, SkillPoint = (short)points,
                Name = new FixedString32Bytes("One"), MapName = new FixedString32Bytes("prontera.gat"), Sex = AccountSex.SEX_MALE,
            };
            var b = new byte[CharInfo.WireSize];
            var w = new PacketWriter(b);
            c.Write(ref w);
            return b;
        }

        void BuildSession(int points)
        {
            _client = new FakeNetworkClient();
            _local = new FakeClock { NowMs = 1_000 };
            _flow = new NetworkFlow(_client, _local, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _clock = new ServerClock(_local);
            _worldSettings = Make<WorldSettings>();
            _session = new WorldSession(_client, _flow, _clock, _worldSettings);

            _flow.StartLogin("u", "p");
            _client.RaiseConnected(ConnectionRole.Login);
            _client.Deliver(TestPackets.AcceptLogin(TestPackets.ServerEntry(new byte[] { 10, 0, 0, 1 }, 6121, "First")));
            _flow.SelectServer(0);
            _client.RaiseConnected(ConnectionRole.Character);
            _client.Deliver(TestPackets.CharacterData(Character(Acolyte, points)));
            _client.Deliver(TestPackets.PinLoginState(0));
            _flow.SelectCharacter(0);
            _client.Deliver(TestPackets.MapAccepted(140593, "prontera.gat", new byte[] { 10, 0, 0, 2 }, 6122));
            _client.RaiseConnected(ConnectionRole.Map);
            _client.Deliver(TestPackets.AuthenticationAccepted());
            _session.BeginMap(new OpenGrid());
            _flow.MapLoaded();

            _db = BuildDb();
            _skillSettings = Make<SkillSettings>();
            _session.UseSkills(_skillSettings, _db, new FakeSoundCentre());
            _client.Deliver(List((Basic, 9, false, 0u), (Heal, 5, false, 4u), (IncAgi, 1, false, 4u), (DecAgi, 0, true, 4u)));
            _client.ClearRecords();
        }

        // O binder com o PlayerPrefs do modo ligado; com portrait, o personagem próprio entra no modelo para a área não ficar vazia.
        SkillWindowBinder OpenBinder(SkillWindowPortrait portrait)
        {
            var actions = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _created.Add(actions);
            actions.FindActionMap("World").Enable();
            BuildSession(points: 1);

            if (portrait != null)
            {
                var look = new EntityLook { Job = (short)PlayerJob.JOB_ACOLYTE, HairStyle = 2 };
                _session.Model.Upsert(_session.Model.OwnId, EntityKind.Player, in look, 150, 10, 10, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            }

            var go = new GameObject("Skill Window Allocation Binder");
            _created.Add(go);
            go.SetActive(false);
            _binder = go.AddComponent<SkillWindowBinder>();
            _binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Skills/SkillWindow.uss");
            _binder.WindowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillWindow.uxml");
            _binder.CellTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCell.uxml");
            _binder.RowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillRow.uxml");
            _binder.DescriptionTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionWindow.uxml");
            _binder.DescriptionLineTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillDescriptionLine.uxml");
            _binder.CastTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastWindow.uxml");
            _binder.CastRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillCastRow.uxml");
            _binder.SkillSkin = AssetDatabase.LoadAssetAtPath<SkillWindowSkin>("Assets/Data/UI/SkillWindowSkin.asset");
            _binder.DefaultPositionRatio = new Vector2(0.02f, 0.02f);
            _binder.UseSources(_session, _db, _clock, _manager, AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset"),
                actions.FindAction("World/SkillWindow"), () => true, new MemoryLevelStore());
            _binder.UseModeStore();
            if (portrait != null) _binder.UsePortrait(portrait);
            go.SetActive(true);
            return _binder;
        }

        // Conta alocações pelo marcador "GC.Alloc": GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity.
        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        // Aquece (tabelas de strings, pools, tooltip) e depois mede o LateUpdate do binder, um por frame, com a janela parada.
        IEnumerator Measure(string label)
        {
            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");
            Action tick = _binder.LateUpdate;
            for (int f = 0; f < WarmUpFrames; f++) { tick(); yield return null; }

            int allocating = 0;
            for (int f = 0; f < MeasuredFrames; f++)
            {
                if (Allocates(tick)) allocating++;
                yield return null;
            }
            Debug.Log($"[SkillWindow] zero-allocation {label}: {allocating} of {MeasuredFrames} frames allocated");
            Assert.AreEqual(0, allocating, "frames do LateUpdate da janela (" + label + ") que alocam, de " + MeasuredFrames + " (FR-1, FR-8, FR-9)");
        }

        // ---- casos ----

        [UnityTest]
        [Category("NeedsData")]
        public IEnumerator OpenAndIdle_Grid_WithThePortrait_AllocatesNothingPerFrame()
        {
            AssetDatabaseUnitAssetSource source = AssetDatabaseUnitAssetSource.Create();
            if (source == null || source.Tables == null) Assert.Ignore("o catálogo e as tabelas de composição não estão importados");
            int layer = LayerMask.NameToLayer("UiPortrait");
            Assert.GreaterOrEqual(layer, 0, "a camada UiPortrait");
            _portrait = new SkillWindowPortrait(new UnitLoader(source), null, layer);

            OpenBinder(_portrait);
            _binder.Toggle();
            yield return null;
            Assert.AreEqual(SkillWindowMode.Grid, _binder.View.Mode);
            Assert.IsTrue(_portrait.IsOpen, "o personagem está aberto na grade");
            yield return Measure("grade com o personagem");
        }

        [UnityTest]
        public IEnumerator OpenAndIdle_List_AllocatesNothingPerFrame()
        {
            OpenBinder(null);
            _binder.Toggle();
            yield return null;
            _binder.View.Mode = SkillWindowMode.List;
            yield return null;
            Assert.AreEqual(SkillWindowMode.List, _binder.View.Mode);
            yield return Measure("lista");
        }
    }
}
