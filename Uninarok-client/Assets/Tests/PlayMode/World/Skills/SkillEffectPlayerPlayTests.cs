using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Effects;
using Uninarok.SkillData;
using Uninarok.World.View;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.World.PlayTests
{
    // SPEC-0015 FR-10, FR-11, FR-15 (PLAN-0015 4.6, D6): o jogador de efeitos sobre o EffectSystem real, com catálogo vazio (um
    // caminho desconhecido toca o placeholder, em laço aqui para durar) e um palco falso.
    public class SkillEffectPlayerPlayTests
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

        const string Asset = "texture/effect/skill_test.str";

        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        FakeStage _stage;
        GameObject _root;
        SkillEffectPlayer _player;

        T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _created.Add(o);
            return o;
        }

        Transform NewUnit(uint id, Vector3 at)
        {
            var go = new GameObject("Unit " + id);
            go.transform.position = at;
            go.transform.SetParent(_root.transform, true);
            _stage.Units[id] = go.transform;
            return go.transform;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            EffectSystem.ResetForTests();
            yield return null;
            var settings = Make<EffectSettings>();
            settings.PlaceholderSeconds = 0.1f;
            settings.AuthoredFrameRate = 60f;
            settings.Shader = Shader.Find("Uninarok/RoEffect");
            var index = Make<EffectCatalogIndex>();
            index.Keys = new string[0];
            index.Assets = new EffectAssetRef[0];
            index.SourceMissing = new bool[0];
            EffectSystem.Settings = settings;
            EffectSystem.Catalog = EffectCatalog.Create(index, new EmptySource());
            _root = new GameObject("SkillEffectPlayerTestsRoot");
            _stage = new FakeStage();
            _player = new SkillEffectPlayer(_root.transform, _stage, 8);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _player?.Dispose();
            EffectSystem.ResetForTests();
            if (_root != null) UnityEngine.Object.Destroy(_root);
            foreach (var o in _created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _created.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator SkillEffectPlayer_TravelArrivesAtTarget()
        {
            NewUnit(1, new Vector3(0f, 0f, 0f));
            NewUnit(2, new Vector3(10f, 0f, 4f));
            var part = new EffectPart { Asset = Asset };
            var place = new SkillPlace(SkillPlaceKind.Travel, unitId: 2, fromId: 1, launches: 1000, arrives: 2000);
            int token = _player.Start(Asset, in place, in part, true);
            Assert.GreaterOrEqual(token, 0);
            var carrier = _player.CarrierOf(token);
            Assert.IsNotNull(carrier);

            _player.Advance(1000);
            Assert.AreEqual(Vector3.zero, carrier.position);
            _player.Advance(1500);
            Assert.That(Vector3.Distance(carrier.position, new Vector3(5f, 0f, 2f)), Is.LessThan(0.001f));
            _player.Advance(2000);
            Assert.That(Vector3.Distance(carrier.position, new Vector3(10f, 0f, 4f)), Is.LessThan(0.001f));
            _player.Advance(2600);
            Assert.That(Vector3.Distance(carrier.position, new Vector3(10f, 0f, 4f)), Is.LessThan(0.001f));
            yield return null;
            Assert.IsTrue(_player.IsActive(token), "o efeito segue o carrier");
        }

        [UnityTest]
        public IEnumerator SkillEffectPlayer_HeightCarrierFollowsUnit()
        {
            var unit = NewUnit(5, new Vector3(3f, 0f, 3f));
            var part = new EffectPart { Asset = Asset, Attached = true, HeightOffset = 2f };
            var place = new SkillPlace(SkillPlaceKind.Unit, unitId: 5);
            int token = _player.Start(Asset, in place, in part, true);
            Assert.GreaterOrEqual(token, 0);
            var carrier = _player.CarrierOf(token);
            Assert.That(Vector3.Distance(carrier.position, new Vector3(3f, 2f, 3f)), Is.LessThan(0.001f));

            unit.position = new Vector3(8f, 1f, -2f);
            yield return null;
            _player.Advance(100);
            Assert.That(Vector3.Distance(carrier.position, new Vector3(8f, 3f, -2f)), Is.LessThan(0.001f));
            Assert.IsTrue(_player.IsActive(token));
        }

        [UnityTest]
        public IEnumerator SkillEffectPlayer_StopEndsEffect()
        {
            NewUnit(7, Vector3.zero);
            var part = new EffectPart { Asset = Asset, Attached = true, HeightOffset = 1f };
            var place = new SkillPlace(SkillPlaceKind.Unit, unitId: 7);
            int token = _player.Start(Asset, in place, in part, true);
            Assert.GreaterOrEqual(token, 0);
            yield return null;
            Assert.AreEqual(1, EffectSystem.ActiveCount);
            Assert.AreEqual(7, _player.FreeCarriers);

            _player.Stop(token);
            Assert.AreEqual(0, EffectSystem.ActiveCount);
            Assert.AreEqual(8, _player.FreeCarriers, "o carrier voltou ao pool");
            Assert.IsNull(_player.CarrierOf(token));
            _player.Stop(token);   // token velho: sem efeito
            Assert.AreEqual(8, _player.FreeCarriers);
        }

        [UnityTest]
        public IEnumerator SkillEffectPlayer_ScaleDirection_OneInfoLinePerEffectId()
        {
            NewUnit(9, Vector3.zero);
            var lines = new List<string>();
            void Hook(string msg, string stack, LogType type) { if (type == LogType.Log && msg.Contains("not applied")) lines.Add(msg); }
            Application.logMessageReceived += Hook;
            try
            {
                var a = new EffectPart { Asset = "a.str", Scale = 2f, Direction = EffectDirection.CasterFacing };
                var b = new EffectPart { Asset = "b.str", Scale = 1f, Direction = EffectDirection.TowardTarget };
                var plain = new EffectPart { Asset = "c.str", Scale = 1f };
                var place = new SkillPlace(SkillPlaceKind.Unit, unitId: 9);
                _player.Start("a.str", in place, in a, true);
                _player.Start("a.str", in place, in a, true);   // o mesmo id: nada de novo
                _player.Start("b.str", in place, in b, true);
                _player.Start("c.str", in place, in plain, true); // sem escala nem direção: nada
                _player.Start("b.str", in place, in b, true);
                yield return null;
                Assert.AreEqual(2, lines.Count, string.Join(" | ", lines));
                Assert.IsTrue(lines[0].Contains("a.str"));
                Assert.IsTrue(lines[1].Contains("b.str"));
            }
            finally { Application.logMessageReceived -= Hook; }
        }
    }
}
