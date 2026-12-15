using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Effects;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.SkillData;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0015 FR-15 (PLAN-0015 5, 6.1): a metade de vista de Skills_ZeroAllocation_300Units50Casting100Numbers (EditMode). Com 300
    // unidades à vista, 50 lançando e os rótulos cheios, 600 quadros de barras de cast, rótulos, carriers de efeitos (seguindo e em
    // trajeto) e marcadores de chão não alocam nada depois do aquecimento.
    public class SkillZeroAllocationViewPlayTests
    {
        sealed class EmptySource : IEffectAssetSource
        {
            public void Load(EffectAssetRef r, Action<EffectAsset> done) => done(null);
            public void Release(EffectAssetRef r) { }
        }

        sealed class FakeStage : ISkillStage
        {
            public readonly Dictionary<uint, Transform> Units = new Dictionary<uint, Transform>();
            public bool TryUnit(uint id, out Transform unit) => Units.TryGetValue(id, out unit);
            public bool TryUnitPosition(uint id, out Vector3 p)
            {
                if (Units.TryGetValue(id, out var t)) { p = t.position; return true; }
                p = default;
                return false;
            }
            public Vector3 Cell(int x, int y) => new Vector3(x, 0f, y);
        }

        const int Units = 300, Casters = 50, Labels = 32, WarmUpFrames = 120, MeasuredFrames = 600, FireBall = 19;
        const uint FirstCaster = 3000, FirstMonster = 4000, Starts = 10_000;
        const string Asset = "texture/effect/skill_test.str";

        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        readonly Dictionary<uint, Vector3> _heads = new Dictionary<uint, Vector3>();
        GameObject _root, _viewGo;
        WorldSettings _worldSettings;
        SkillSettings _skillSettings;
        SkillEffectPlayer _player;
        SkillUnitMarkers _markers;

        T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _created.Add(o);
            return o;
        }

        bool Head(uint id, Camera camera, out Vector3 head) => _heads.TryGetValue(id, out head);

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _markers?.Dispose();
            _player?.Dispose();
            EffectSystem.ResetForTests();
            if (_viewGo != null) UnityEngine.Object.Destroy(_viewGo);
            if (_root != null) UnityEngine.Object.Destroy(_root);
            foreach (var o in _created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _created.Clear();
            if (_worldSettings != null) UnityEngine.Object.Destroy(_worldSettings);
            if (_skillSettings != null) UnityEngine.Object.Destroy(_skillSettings);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Skills_ZeroAllocation_300Units50Casting100Numbers_View()
        {
            EffectSystem.ResetForTests();
            yield return null;
            var effects = Make<EffectSettings>();
            effects.PlaceholderSeconds = 1000f;
            effects.AuthoredFrameRate = 60f;
            effects.Shader = Shader.Find("Uninarok/RoEffect");
            var index = Make<EffectCatalogIndex>();
            index.Keys = new string[0];
            index.Assets = new EffectAssetRef[0];
            index.SourceMissing = new bool[0];
            EffectSystem.Settings = effects;
            EffectSystem.Catalog = EffectCatalog.Create(index, new EmptySource());

            _root = new GameObject("Skill Zero Allocation Root");
            _worldSettings = ScriptableObject.CreateInstance<WorldSettings>();
            _skillSettings = ScriptableObject.CreateInstance<SkillSettings>();
            var camera = SkillViewKit.NewCamera(_root.transform);
            var model = new WorldModel(new SkillViewKit.OpenGrid(), _worldSettings);
            var casts = new SkillCasts(model.Capacity);
            var stage = new FakeStage();
            var timeline = new SkillTimeline(_skillSettings, model.Capacity);

            // 300 units in view: 50 casters on a block, 250 others behind them.
            for (uint i = 0; i < Units; i++)
            {
                bool caster = i < Casters;
                uint id = caster ? FirstCaster + i : FirstMonster + i;
                int x = 100 + (int)(i % 20) * 2, y = 100 + (int)(i / 20) * 2;
                int slot = SkillViewKit.Add(model, id, x, y);
                var go = new GameObject("Unit " + id);
                go.transform.SetParent(_root.transform, false);
                go.transform.position = new Vector3(x * 0.1f, 0f, y * 0.1f);
                stage.Units[id] = go.transform;
                _heads[id] = new Vector3(x * 0.1f, 2f, y * 0.1f);
                if (caster) casts.Begin(slot, new SkillCast { CasterId = id, SkillId = FireBall, CastMs = 4000, Starts = Starts, Ends = Starts + 4000 });
            }
            Assert.AreEqual(Units, model.Count);

            // The cast bars.
            var constants = SkillViewKit.Constants(
                SkillViewKit.Number(SkillConstantKey.CastBarWidth, 60), SkillViewKit.Number(SkillConstantKey.CastBarHeight, 6),
                SkillViewKit.Number(SkillConstantKey.CastBarBorder, 1), SkillViewKit.Number(SkillConstantKey.CastBarOverHead, 16));
            _created.Add(constants);
            var db = SkillViewKit.Database(constants, SkillViewKit.Skill(FireBall, "Fire Ball"));
            uint now = Starts + 700;
            var bars = _root.AddComponent<CastBarOverlay>();
            bars.enabled = false; // drawn by the test
            bars.Use(model, casts, () => now, db, Head, null, 64);

            // The overhead labels: a full pool.
            _viewGo = new GameObject("Skill Labels");
            _viewGo.SetActive(false);
            var document = _viewGo.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            var view = _viewGo.AddComponent<SkillLabelsView>();
            view.Styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/SkillLabels.uss");
            view.LayerTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillLabels.uxml");
            view.LabelTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillLabel.uxml");
            view.Pool = Labels;
            view.Timeline = () => timeline;
            view.Head = Head;
            view.CameraSource = () => camera;
            view.enabled = false; // refreshed by the test
            _viewGo.SetActive(true);
            view.enabled = true;
            yield return null;
            yield return null;
            for (uint i = 0; i < Labels; i++) timeline.AddLabel(FirstCaster + i, "Fire Ball !!", 1000, 1_000_000);

            // The effect carriers: 50 following a unit and 50 travelling, looping placeholders.
            _player = new SkillEffectPlayer(_root.transform, stage, 256);
            for (uint i = 0; i < Casters; i++)
            {
                var follow = new EffectPart { Asset = Asset, Attached = true, HeightOffset = 1f };
                var place = new SkillPlace(SkillPlaceKind.Unit, unitId: FirstCaster + i);
                Assert.GreaterOrEqual(_player.Start(Asset, in place, in follow, true), 0);
                var travel = new SkillPlace(SkillPlaceKind.Travel, unitId: FirstMonster + 60 + i, fromId: FirstCaster + i, launches: 1000, arrives: 5_000_000);
                Assert.GreaterOrEqual(_player.Start(Asset, in travel, new EffectPart { Asset = Asset }, true), 0);
            }
            yield return null;

            // The ground-unit markers.
            _markers = new SkillUnitMarkers(_root.transform, null, _skillSettings, stage, 512);
            var groundUnits = new SkillUnits();
            for (uint i = 0; i < 100; i++) groundUnits.Upsert(UnitEntry(900 + i, 100 + (int)i, 100));
            _markers.Use(groundUnits, db);

            int allocatingFrames = 0;
            void Frame()
            {
                now += 16;
                bars.Draw(camera);
                view.Refresh();
                _player.Advance(now);
                _markers.Refresh();
            }

            // Controle: a medição enxerga uma alocação.
            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");
            for (int f = 0; f < WarmUpFrames + MeasuredFrames; f++)
            {
                // The unit under the first label moves, so the label is repositioned each frame.
                _heads[FirstCaster] = new Vector3(1f + (f % 7) * 0.1f, 2f, 1f);
                if (f < WarmUpFrames) Frame();
                else if (Allocates(Frame)) allocatingFrames++;
            }

            Debug.Log($"[Skills] zero-allocation view load: {allocatingFrames} of {MeasuredFrames} frames allocated; bars {bars.DrawnBars}, labels {view.Shown}, effects {_player.ActiveCount}, markers {_markers.Count}");
            Assert.AreEqual(Casters, bars.DrawnBars);
            Assert.AreEqual(Labels, view.Shown);
            Assert.AreEqual(2 * Casters, _player.ActiveCount);
            Assert.AreEqual(100, _markers.Count);
            Assert.AreEqual(0, allocatingFrames, "frames of the skills view update that allocate, out of 600 (FR-15)");
        }

        // Conta alocações pelo marcador "GC.Alloc": GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity.
        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        // The wire layout of SKILL_UNIT_ENTRY (19 bytes, little endian): id, creator, x, y, type, radius, visible, level.
        static SKILL_UNIT_ENTRY UnitEntry(uint id, int x, int y)
        {
            var b = new byte[19];
            BitConverter.GetBytes(id).CopyTo(b, 0);
            BitConverter.GetBytes((short)x).CopyTo(b, 8);
            BitConverter.GetBytes((short)y).CopyTo(b, 10);
            BitConverter.GetBytes(0x7F).CopyTo(b, 12); // a type with no effect: the marker
            b[16] = 3;
            b[17] = 1;
            b[18] = 5;
            return new SKILL_UNIT_ENTRY(b);
        }
    }
}
