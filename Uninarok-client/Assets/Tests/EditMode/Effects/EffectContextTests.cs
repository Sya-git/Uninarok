using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Map;
using UnityEditor;
using UnityEngine;

namespace Uninarok.Effects.Tests
{
    // SPEC-0012 FR-13, FR-10 (PLAN-0012 4.12): contexto de reprodução e resolução das pontas, sem servidor e sem cena.
    // Cria GameObjects raiz (o root do runtime e os transforms das pontas), destruídos no TearDown.
    public class EffectContextTests
    {
        const string Key = "texture/effect/context.str";
        const float Step = 0.1f;

        sealed class FakeSource : IEffectAssetSource
        {
            public EffectAsset Asset;
            /// <summary>Com true o carregamento só termina em <see cref="Complete"/> (a instância espera).</summary>
            public bool Defer;
            Action<EffectAsset> _pending;

            public void Load(EffectAssetRef r, Action<EffectAsset> done)
            {
                if (Defer) _pending = done;
                else done(Asset);
            }

            public void Complete() => _pending(Asset);

            public void Release(EffectAssetRef r) { }
        }

        sealed class FakeEntities : IEffectEntities
        {
            public readonly Dictionary<uint, Vector3> Feet = new Dictionary<uint, Vector3>();
            public bool TryGetPosition(uint id, out Vector3 feet) => Feet.TryGetValue(id, out feet);
        }

        sealed class FacingEntities : IEffectEntities, IEffectFacings
        {
            public readonly Dictionary<uint, Vector3> Feet = new Dictionary<uint, Vector3>();
            public readonly Dictionary<uint, Vector2> Ways = new Dictionary<uint, Vector2>();
            public bool TryGetPosition(uint id, out Vector3 feet) => Feet.TryGetValue(id, out feet);
            public bool TryGetFacing(uint id, out Vector2 way) => Ways.TryGetValue(id, out way);
        }

        readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        FakeSource _source;
        FakeEntities _entities;
        EffectRuntime _runtime;
        EffectRef _effect;
        int _warnings;

        T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _created.Add(o);
            return o;
        }

        GameObject MakeObject(string name)
        {
            var o = new GameObject(name);
            _created.Add(o);
            return o;
        }

        [SetUp]
        public void SetUp()
        {
            var settings = Make<EffectSettings>();
            settings.PlaceholderSeconds = 1f;
            settings.AuthoredFrameRate = 60f;
            settings.Shader = Shader.Find("Uninarok/RoEffect");

            var asset = Make<EffectAsset>();
            asset.Path = Key;
            asset.Kind = EffectKind.Quad;
            asset.Length = 100f;
            asset.Authored = new AuthoredData();

            var index = Make<EffectCatalogIndex>();
            index.Keys = new[] { Key };
            index.Assets = new[] { new EffectAssetRef { Guid = "c" } };
            index.SourceMissing = new bool[1];

            _source = new FakeSource { Asset = asset };
            _entities = new FakeEntities();
            var root = MakeObject("EffectContextTests root");
            _runtime = new EffectRuntime(EffectCatalog.Create(index, _source), settings, root.transform, capacity: 4) { Entities = _entities };
            _warnings = 0;
            _runtime.Warned += (key, message) => _warnings++;
            Assert.IsTrue(_runtime.Catalog.TryResolve(Key, out _effect));
        }

        [TearDown]
        public void TearDown()
        {
            _runtime.Dispose();
            foreach (var o in _created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _created.Clear();
        }

        EffectHandle Play(in EffectContext context) => _runtime.Play(_effect, context, loop: true);

        EffectInstance TickAndGet(EffectHandle handle)
        {
            _runtime.Tick(Step);
            var inst = _runtime.InstanceOf(handle);
            Assert.IsNotNull(inst, "a instância deveria estar ativa");
            return inst;
        }

        static void AssertAt(Vector3 expected, Vector3 actual) =>
            Assert.Less(Vector3.Distance(expected, actual), 1e-4f, $"esperado {expected}, veio {actual}");

        [Test]
        public void FR13_WithoutOtherEnd_OtherIsTheAnchor()
        {
            var point = new Vector3(1f, 2f, 3f);
            var context = new EffectContext(EffectEnd.At(point));

            Assert.IsTrue(context.Other.IsSet);
            Assert.AreEqual(EffectEndKind.Point, context.Other.Kind);
            AssertAt(point, context.Other.Point);

            var inst = TickAndGet(Play(context));
            AssertAt(point, inst.AnchorNow);
            AssertAt(point, inst.OtherNow);
            Assert.AreEqual(EffectEndKind.Point, inst.OtherEnd.Kind);
        }

        [Test]
        public void FR13_HitsBelowOne_BecomeOne()
        {
            var anchor = EffectEnd.At(Vector3.one);

            Assert.AreEqual(1, new EffectContext(anchor).Hits);
            Assert.AreEqual(1, new EffectContext(anchor, default, 0).Hits);
            Assert.AreEqual(1, new EffectContext(anchor, default, -3).Hits);
            Assert.AreEqual(1, new EffectContext(anchor, default, 0, 7u).Hits);
            Assert.AreEqual(5, new EffectContext(anchor, default, 5).Hits);

            Assert.AreEqual(1, TickAndGet(Play(new EffectContext(anchor, default, 0))).Hits);
            Assert.AreEqual(5, TickAndGet(Play(new EffectContext(anchor, default, 5))).Hits);
        }

        [Test]
        public void FR13_FixedSeed_IsTheInstanceSeed()
        {
            var anchor = EffectEnd.At(Vector3.one);

            Assert.IsFalse(new EffectContext(anchor).HasSeed);
            var seeded = new EffectContext(anchor, default, 1, 0u);   // zero também é uma semente
            Assert.IsTrue(seeded.HasSeed);

            Assert.AreEqual(0u, TickAndGet(Play(seeded)).Seed);
            Assert.AreEqual(1234u, TickAndGet(Play(new EffectContext(anchor, default, 1, 1234u))).Seed);
            Assert.AreEqual(1234u, TickAndGet(Play(new EffectContext(anchor, default, 1, 1234u))).Seed);
        }

        [Test]
        public void FR13_PresentEntity_IsFollowed()
        {
            _entities.Feet[1] = new Vector3(1f, 0f, 0f);
            _entities.Feet[2] = new Vector3(2f, 0f, 0f);
            var handle = Play(new EffectContext(EffectEnd.Entity(1), EffectEnd.Entity(2)));
            TickAndGet(handle);

            _entities.Feet[1] = new Vector3(1f, 0f, 5f);
            _entities.Feet[2] = new Vector3(2f, 0f, 6f);
            var inst = TickAndGet(handle);

            AssertAt(new Vector3(1f, 0f, 5f), inst.AnchorNow);
            AssertAt(new Vector3(2f, 0f, 6f), inst.OtherNow);
            AssertAt(inst.AnchorNow, inst.Object.transform.position);
            Assert.IsFalse(inst.AnchorLost);
            Assert.IsFalse(inst.OtherLost);
        }

        [Test]
        public void FR13_EntityGone_KeepsLastPositionAndStaysLost()
        {
            var anchorLast = new Vector3(1f, 0f, 0f);
            var otherLast = new Vector3(2f, 0f, 0f);
            _entities.Feet[1] = anchorLast;
            _entities.Feet[2] = otherLast;
            var handle = Play(new EffectContext(EffectEnd.Entity(1), EffectEnd.Entity(2)));
            TickAndGet(handle);

            _entities.Feet.Clear();
            var inst = TickAndGet(handle);
            Assert.IsTrue(inst.AnchorLost);
            Assert.IsTrue(inst.OtherLost);
            AssertAt(anchorLast, inst.AnchorNow);
            AssertAt(otherLast, inst.OtherNow);

            _entities.Feet[1] = new Vector3(9f, 0f, 9f);     // voltou à vista: não volta a ser seguida
            _entities.Feet[2] = new Vector3(8f, 0f, 8f);
            inst = TickAndGet(handle);
            Assert.IsTrue(inst.AnchorLost);
            Assert.IsTrue(inst.OtherLost);
            AssertAt(anchorLast, inst.AnchorNow);
            AssertAt(otherLast, inst.OtherNow);
            AssertAt(anchorLast, inst.Object.transform.position);
        }

        [Test]
        public void FR13_DestroyedTransform_KeepsLastPositionAndStaysLost()
        {
            var unit = MakeObject("unit");
            unit.transform.position = new Vector3(1f, 0f, 0f);
            var handle = Play(new EffectContext(EffectEnd.Of(unit.transform), EffectEnd.At(Vector3.zero)));
            TickAndGet(handle);

            var last = new Vector3(3f, 0f, 4f);
            unit.transform.position = last;
            var inst = TickAndGet(handle);
            AssertAt(last, inst.AnchorNow);
            Assert.IsFalse(inst.AnchorLost);

            UnityEngine.Object.DestroyImmediate(unit);
            inst = TickAndGet(handle);
            Assert.IsTrue(inst.AnchorLost);
            AssertAt(last, inst.AnchorNow);
            AssertAt(last, inst.Object.transform.position);
        }

        [Test]
        public void FR13_CellAndPointEnds_AreFixed()
        {
            var map = Make<MapData>();
            var serialized = new SerializedObject(map);
            serialized.FindProperty("cellSize").floatValue = 0.5f;
            serialized.FindProperty("origin").vector2Value = new Vector2(10f, 20f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var centre = map.CellCenter(1, 2);
            var point = new Vector3(4f, 5f, 6f);

            var cell = EffectEnd.Cell(map, 1, 2);
            Assert.AreEqual(EffectEndKind.Cell, cell.Kind);
            Assert.AreEqual(1, cell.CellX);
            Assert.AreEqual(2, cell.CellY);
            AssertAt(centre, cell.Point);

            var handle = Play(new EffectContext(cell, EffectEnd.At(point)));
            TickAndGet(handle);
            var inst = TickAndGet(handle);
            AssertAt(centre, inst.AnchorNow);
            AssertAt(point, inst.OtherNow);
            Assert.IsFalse(inst.AnchorLost);
            Assert.IsFalse(inst.OtherLost);
        }

        [Test]
        public void FR13_BirthPositions_AreThoseOfTheBindTick()
        {
            _source.Defer = true;
            _entities.Feet[1] = new Vector3(1f, 0f, 0f);
            _entities.Feet[2] = new Vector3(2f, 0f, 0f);
            var handle = Play(new EffectContext(EffectEnd.Entity(1), EffectEnd.Entity(2)));
            TickAndGet(handle);                                      // ainda carregando

            var anchorAtBind = new Vector3(1f, 0f, 3f);
            var otherAtBind = new Vector3(2f, 0f, 4f);
            _entities.Feet[1] = anchorAtBind;
            _entities.Feet[2] = otherAtBind;
            _source.Complete();
            TickAndGet(handle);                                      // tick do vínculo

            _entities.Feet[1] = new Vector3(7f, 0f, 7f);
            _entities.Feet[2] = new Vector3(8f, 0f, 8f);
            var inst = TickAndGet(handle);

            AssertAt(anchorAtBind, inst.AnchorBirth);
            AssertAt(otherAtBind, inst.OtherBirth);
            AssertAt(new Vector3(7f, 0f, 7f), inst.AnchorNow);
            AssertAt(new Vector3(8f, 0f, 8f), inst.OtherNow);
        }

        static void AssertWay(Vector2 expected, Vector2 actual) =>
            Assert.Less(Vector2.Distance(expected, actual), 1e-4f, $"esperado {expected}, veio {actual}");

        [Test, Ignore("pending T18.2")]
        public void FR13_AnchorFacing_IsTheEntityFacingOfTheBindTick_D63()
        {
            var entities = new FacingEntities();
            _runtime.Entities = entities;
            _source.Defer = true;
            entities.Feet[1] = new Vector3(1f, 0f, 0f);
            entities.Feet[2] = new Vector3(2f, 0f, 0f);
            entities.Ways[1] = new Vector2(1f, 0f);
            entities.Ways[2] = new Vector2(0f, 1f);                   // a outra ponta não conta
            var handle = Play(new EffectContext(EffectEnd.Entity(1), EffectEnd.Entity(2)));
            TickAndGet(handle);                                      // ainda carregando

            entities.Ways[1] = new Vector2(0f, -2f);                 // virou antes do vínculo; vem unitária
            _source.Complete();
            TickAndGet(handle);                                      // tick do vínculo

            entities.Ways[1] = new Vector2(-1f, 0f);                 // virou depois: não muda
            var inst = TickAndGet(handle);
            AssertWay(new Vector2(0f, -1f), inst.AnchorFacing);
        }

        [Test, Ignore("pending T18.2")]
        public void FR13_AnchorFacing_IsZeroWithoutAnAnswer_D63()
        {
            _entities.Feet[1] = new Vector3(1f, 0f, 0f);             // Entities sem IEffectFacings
            AssertWay(Vector2.zero, TickAndGet(Play(new EffectContext(EffectEnd.Entity(1)))).AnchorFacing);

            var entities = new FacingEntities();
            _runtime.Entities = entities;
            entities.Feet[1] = new Vector3(1f, 0f, 0f);               // sem direção para o id 1
            entities.Feet[2] = new Vector3(2f, 0f, 0f);
            entities.Ways[2] = new Vector2(1f, 0f);
            AssertWay(Vector2.zero, TickAndGet(Play(new EffectContext(EffectEnd.Entity(1), EffectEnd.Entity(2)))).AnchorFacing);

            entities.Ways[1] = Vector2.zero;                         // resposta sem direção
            AssertWay(Vector2.zero, TickAndGet(Play(new EffectContext(EffectEnd.Entity(1)))).AnchorFacing);

            // Ponta ponto com a outra ponta virada: só a âncora entidade tem direção.
            AssertWay(Vector2.zero, TickAndGet(Play(new EffectContext(EffectEnd.At(Vector3.one), EffectEnd.Entity(2)))).AnchorFacing);
        }

        [Test]
        public void FR13_EndWithoutPosition_UsesTheOtherEnd()
        {
            var point = new Vector3(1f, 2f, 3f);

            var noAnchor = TickAndGet(Play(new EffectContext(EffectEnd.Entity(99), EffectEnd.At(point))));
            AssertAt(point, noAnchor.AnchorNow);
            AssertAt(point, noAnchor.AnchorBirth);
            AssertAt(point, noAnchor.Object.transform.position);

            var noOther = TickAndGet(Play(new EffectContext(EffectEnd.At(point), EffectEnd.Entity(99))));
            AssertAt(point, noOther.OtherNow);
            AssertAt(point, noOther.OtherBirth);
        }

        [Test]
        public void FR13_WithoutAnyEnd_DrawsNothingAndEndsWithOneWarning()
        {
            _runtime.Entities = null;                               // pontas de entidade perdidas desde o início
            var first = Play(new EffectContext(EffectEnd.Entity(1), EffectEnd.Entity(2)));
            var second = Play(new EffectContext(EffectEnd.Entity(3)));
            _runtime.Tick(Step);

            Assert.IsFalse(_runtime.IsActive(first));
            Assert.IsFalse(_runtime.IsActive(second));
            Assert.AreEqual(0, _runtime.ActiveCount);
            Assert.AreEqual(1, _warnings, "um aviso por key");
        }
    }
}
