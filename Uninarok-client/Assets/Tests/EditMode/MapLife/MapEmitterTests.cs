using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Map;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T15.2 (FR-17, FR-29): o `ParticleSystem` reflete o `MapEmitter`; preset ausente dá um aviso por id. Ignorados até a
    // T15.8 (sistema de partículas) e a T15.9 (preset). A repetição por `Delay` e o efeito 44 ficam de fora (decisão do dono pendente).
    public class MapEmitterTests
    {
        GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("emitters-test");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        static MapEmitter Sample() => new MapEmitter
        {
            position = new Vector3(1f, 2f, 3f), radius = new Vector3(0.5f, 0.5f, 0.5f), gravity = new Vector3(0f, 0.2f, 0f),
            rate = new Vector2(3f, 5f), life = new Vector2(2f, 3f), size = new Vector2(0.2f, 0.4f), speed = 4f,
            color = new Color(0.1f, 0.2f, 0.3f, 0.4f), texture = @"effect\smoke1.bmp", srcMode = 5, destMode = 2, maxCount = 30, zEnable = true,
        };

        ParticleSystem Make(MapEmitter e) => MapEmitters.Create(e, _root.transform);

        [Test]
        public void ParticleSystem_ReflectsRateLifeSizeAndMax()
        {
            var ps = Make(Sample());
            Assert.AreEqual(new Vector3(1f, 2f, 3f), ps.transform.position);
            Assert.AreEqual(30, ps.main.maxParticles);
            Assert.AreEqual(ParticleSystemSimulationSpace.World, ps.main.simulationSpace);
            Assert.AreEqual(ParticleSystemCurveMode.TwoConstants, ps.emission.rateOverTime.mode);
            Assert.AreEqual(3f, ps.emission.rateOverTime.constantMin, 1e-4f);
            Assert.AreEqual(5f, ps.emission.rateOverTime.constantMax, 1e-4f);
            Assert.AreEqual(2f, ps.main.startLifetime.constantMin, 1e-4f);
            Assert.AreEqual(3f, ps.main.startLifetime.constantMax, 1e-4f);
            Assert.AreEqual(0.2f, ps.main.startSize.constantMin, 1e-4f);
            Assert.AreEqual(0.4f, ps.main.startSize.constantMax, 1e-4f);
        }

        [Test]
        public void ParticleSystem_ReflectsColorGravityAndShape()
        {
            var ps = Make(Sample());
            Assert.AreEqual(new Color(0.1f, 0.2f, 0.3f, 0.4f), ps.main.startColor.color);
            Assert.IsTrue(ps.forceOverLifetime.enabled);
            Assert.AreEqual(0.2f, ps.forceOverLifetime.y.constant, 1e-4f);
            Assert.AreEqual(ParticleSystemShapeType.Sphere, ps.shape.shapeType);
            Assert.AreEqual(0.5f, ps.shape.radius, 1e-4f);
        }

        [Test]
        public void ParticleSystem_BlendFollowsTheSrcAndDestModes()
        {
            var additive = Sample(); additive.srcMode = 5; additive.destMode = 2;   // SRCALPHA, ONE
            var normal = Sample(); normal.srcMode = 5; normal.destMode = 6;         // SRCALPHA, INVSRCALPHA
            var a = Make(additive).GetComponent<ParticleSystemRenderer>().sharedMaterial;
            var n = Make(normal).GetComponent<ParticleSystemRenderer>().sharedMaterial;
            Assert.AreNotSame(a, n);
            Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.One, a.GetFloat("_DstBlend"));
            Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, n.GetFloat("_DstBlend"));
        }

        [Test]
        public void IsActive_FollowsTheActiveCellsRadiusAroundTheFocus()
        {
            const float cell = 0.5f;
            var focus = new Vector3(10f, 3f, 10f);
            float edge = MapEmitters.ActiveCells * cell;
            Assert.AreEqual(25, MapEmitters.ActiveCells);
            Assert.IsTrue(MapEmitters.IsActive(new Vector3(10f + edge, 99f, 10f), focus, cell));   // na borda; a altura não conta
            Assert.IsFalse(MapEmitters.IsActive(new Vector3(10f + edge + 0.01f, 3f, 10f), focus, cell));
            Assert.IsFalse(MapEmitters.IsActive(new Vector3(10f, 3f, 10f - edge - 0.01f), focus, cell));
        }

        [Test, Ignore("pending T15.9")]
        public void MissingPreset_GivesOneWarningPerId_NamingTheMap()
        {
            var warnings = new List<string>();
            int missing = MapEmitters.WarnMissingPresets("prontera", new[] { 44, 94, 44, 974, 44 }, id => id == 94, warnings.Add);
            Assert.AreEqual(2, missing);
            Assert.AreEqual(2, warnings.Count);
            Assert.That(warnings, Has.Exactly(1).Contains("44"));
            Assert.That(warnings, Has.Exactly(1).Contains("974"));
            Assert.That(warnings, Has.All.Contains("prontera"));
        }

        [Test, Ignore("pending T15.9")]
        public void NoMissingPreset_GivesNoWarning()
        {
            var warnings = new List<string>();
            Assert.AreEqual(0, MapEmitters.WarnMissingPresets("izlude", new[] { 94, 165 }, id => true, warnings.Add));
            Assert.IsEmpty(warnings);
        }
    }
}
