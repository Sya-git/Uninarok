using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Map;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T15.2, T15.9 (FR-17, FR-29): o `ParticleSystem` reflete o `MapEmitter`; preset ausente dá um aviso por id; os efeitos
    // do RSW tocam em laço no ponto do marcador e relançam a cada `Delay / 60` s do relógio (D41), sem depender de quadros.
    public class MapEmitterTests
    {
        GameObject _root;

        sealed class FakePlayer : IMapEffectPlayer
        {
            public readonly HashSet<int> Known = new HashSet<int>();
            public readonly Dictionary<int, int> Durations = new Dictionary<int, int>();
            public readonly List<(int preset, Vector3 position, int group, uint now)> Plays = new List<(int, Vector3, int, uint)>();
            public readonly List<int> Ended = new List<int>();
            public int Group = 7;

            public bool Has(int preset) => Known.Contains(preset);
            public int DurationMs(int preset) => Durations.TryGetValue(preset, out int d) ? d : 0;
            public int BeginGroup() => Group;
            public void EndGroup(int group) => Ended.Add(group);
            public void Play(int preset, Vector3 position, int group, uint now) => Plays.Add((preset, position, group, now));
        }

        MapEffectMarker Marker(int preset, float delay, Vector3 at)
        {
            var go = new GameObject("marker");
            go.transform.SetParent(_root.transform, false);
            go.transform.position = at;
            var m = go.AddComponent<MapEffectMarker>();
            m.preset = preset;
            m.delay = delay;
            return m;
        }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("emitters-test");
            MapEmitters.StaggerStart = false;   // horários exatos; o teste do atraso inicial a liga
        }

        [TearDown]
        public void TearDown()
        {
            MapEmitters.ClearEffects();
            MapEmitters.StaggerStart = true;
            Object.DestroyImmediate(_root);
        }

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

        [Test]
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

        [Test]
        public void NoMissingPreset_GivesNoWarning()
        {
            var warnings = new List<string>();
            Assert.AreEqual(0, MapEmitters.WarnMissingPresets("izlude", new[] { 94, 165 }, id => true, warnings.Add));
            Assert.IsEmpty(warnings);
        }

        [Test]
        public void Interval_IsDelayInSixtyHertzTicksAsMilliseconds()
        {
            Assert.AreEqual(667, MapEmitters.IntervalMs(40f));    // 40 / 60 s
            Assert.AreEqual(2100, MapEmitters.IntervalMs(126f));
            Assert.AreEqual(1, MapEmitters.IntervalMs(0f));       // nunca zero
        }

        [Test]
        public void Effects_PlayInLoopAtTheMarkerPoint_InOneGroup()
        {
            var player = new FakePlayer();
            player.Known.Add(165);
            var warnings = new List<string>();
            int n = MapEmitters.BuildEffects("prontera", new[] { Marker(165, 126f, new Vector3(4f, 9f, 6f)) }, player, 1000u, warnings.Add);
            MapEmitters.TickEffects(1000u);
            Assert.AreEqual(1, n);
            Assert.AreEqual(1, player.Plays.Count);
            Assert.AreEqual((165, new Vector3(4f, 9f, 6f), 7, 1000u), player.Plays[0]);
            Assert.IsEmpty(warnings);
        }

        [Test]
        public void Effects_RelaunchEveryDelayOverSixty_ByTheClockNotByFrames()
        {
            var player = new FakePlayer();
            player.Known.Add(94);
            player.Durations[94] = 100;   // acaba antes do intervalo: vale o Delay
            MapEmitters.BuildEffects("prontera", new[] { Marker(94, 60f, Vector3.zero) }, player, 5000u);
            // muitos quadros dentro do mesmo segundo não relançam; um quadro depois de 1 s relança
            for (uint t = 5000u; t < 6000u; t += 1u) MapEmitters.TickEffects(t);
            Assert.AreEqual(1, player.Plays.Count);
            MapEmitters.TickEffects(6000u);
            Assert.AreEqual(2, player.Plays.Count);
            Assert.AreEqual(6000u, player.Plays[1].now);
            // um quadro só 3,5 s depois: um relançamento, não três (o relógio não é recuperado)
            MapEmitters.TickEffects(9500u);
            Assert.AreEqual(3, player.Plays.Count);
        }

        [Test]
        public void Effects_StillPlaying_WaitAtLeastTheEffectDuration()
        {
            var player = new FakePlayer();
            player.Known.Add(94);
            player.Durations[94] = 3000;  // maior que Delay / 60 = 0,5 s: não empilha
            MapEmitters.BuildEffects("prontera", new[] { Marker(94, 30f, Vector3.zero) }, player, 0u);
            MapEmitters.TickEffects(0u);
            MapEmitters.TickEffects(2999u);
            Assert.AreEqual(1, player.Plays.Count);
            MapEmitters.TickEffects(3000u);
            Assert.AreEqual(2, player.Plays.Count);
        }

        // FR-17: a fumaça das chaminés (44) tem 450 ticks de 16 ms = 7200 ms na tabela (SkillDataReferenceTests prova o valor);
        // com ela o efeito relança a cada 7200 ms, pois Delay 40 / 60 s = 667 ms é menor que a duração
        [Test]
        public void Effects_ChimneySmokeWithItsRealDuration_RepeatsEveryDuration()
        {
            var player = new FakePlayer();
            player.Known.Add(44);
            player.Durations[44] = 7200;
            MapEmitters.BuildEffects("prontera", new[] { Marker(44, 40f, Vector3.zero) }, player, 0u);
            for (uint t = 0u; t <= 12000u; t += 100u) MapEmitters.TickEffects(t);
            Assert.AreEqual(2, player.Plays.Count, "lançamentos em 0 e 7200 ms");
        }

        // Marcadores em posições diferentes não lançam juntos: o primeiro lançamento tem atraso derivado da posição (0 a 7200 ms)
        [Test]
        public void Effects_MarkersAtDifferentPositions_StartAtDifferentTimes()
        {
            var player = new FakePlayer();
            player.Known.Add(44);
            player.Durations[44] = 7200;
            var markers = new[] { Marker(44, 40f, new Vector3(3f, 0f, 5f)), Marker(44, 40f, new Vector3(9f, 0f, 1f)), Marker(44, 40f, new Vector3(20f, 2f, 7f)) };
            MapEmitters.StaggerStart = true;
            MapEmitters.BuildEffects("prontera", markers, player, 0u);
            var first = new System.Collections.Generic.HashSet<uint>();
            for (var i = 0; i < markers.Length; i++) first.Add(MapEmitters.InitialOffset(markers[i].transform.position, 7200u));
            Assert.Greater(first.Count, 1, "os atrasos iniciais diferem");
            foreach (var o in first) Assert.Less(o, 7200u);
            Assert.AreEqual(0u, MapEmitters.InitialOffset(Vector3.zero, 7200u));
            Assert.AreEqual(MapEmitters.InitialOffset(markers[0].transform.position, 7200u), MapEmitters.InitialOffset(markers[0].transform.position, 7200u));
        }

        [Test]
        public void Effects_WithoutDuration_AreLaunchedOnlyOnce()
        {
            var player = new FakePlayer();
            player.Known.Add(44);          // laço até o grupo acabar (a fumaça autorada)
            MapEmitters.BuildEffects("prontera", new[] { Marker(44, 40f, Vector3.zero) }, player, 0u);
            for (uint t = 0u; t < 20000u; t += 100u) MapEmitters.TickEffects(t);
            Assert.AreEqual(1, player.Plays.Count);
        }

        // D43: só os marcadores a até EffectCells do foco lançam; os de fora não gastam carrier e voltam a tocar quando o foco chega
        [Test]
        public void Effects_OutsideTheFocusRadius_DoNotLaunch_AndPlayWhenTheFocusApproaches()
        {
            const float cell = 0.5f;
            float reach = MapEmitters.EffectCells * cell;
            var player = new FakePlayer();
            player.Known.Add(94);
            player.Durations[94] = 100;
            var near = new Vector3(0f, 5f, 0f);
            var far = new Vector3(reach + 10f, 5f, 0f);
            Assert.AreEqual(130, MapEmitters.EffectCells);
            MapEmitters.BuildEffects("prontera", new[] { Marker(94, 60f, near), Marker(94, 60f, far) }, player, 0u);
            MapEmitters.UpdateFocus(Vector3.zero, cell);
            for (uint t = 0u; t <= 5000u; t += 50u) MapEmitters.TickEffects(t);
            Assert.IsTrue(player.Plays.TrueForAll(p => p.position == near), "o de fora não lançou nenhuma vez");
            Assert.AreEqual(6, player.Plays.Count, "o de dentro relança a cada 1 s: 0, 1000, ... 5000 ms");

            MapEmitters.UpdateFocus(new Vector3(reach, 0f, 0f), cell);   // o foco se aproxima do que estava fora
            int before = player.Plays.Count;
            for (uint t = 5050u; t <= 5400u; t += 50u) MapEmitters.TickEffects(t);
            Assert.IsTrue(player.Plays.GetRange(before, player.Plays.Count - before).Exists(p => p.position == far));
        }

        [Test]
        public void InEffectRange_UsesThePlaneAndTheEffectCellsRadius()
        {
            const float cell = 2f;
            float edge = MapEmitters.EffectCells * cell;
            Assert.IsTrue(MapEmitters.InEffectRange(new Vector3(edge, 99f, 0f), Vector3.zero, cell));
            Assert.IsFalse(MapEmitters.InEffectRange(new Vector3(0f, 0f, edge + 0.01f), Vector3.zero, cell));
        }

        [Test]
        public void Effects_OutsideTheRadius_CostNoLaunchAndAreCheckedByTheClockNotFrames()
        {
            var player = new FakePlayer();
            player.Known.Add(94);
            MapEmitters.BuildEffects("prontera", new[] { Marker(94, 60f, new Vector3(1000f, 0f, 0f)) }, player, 0u);
            MapEmitters.UpdateFocus(Vector3.zero, 1f);
            for (uint t = 0u; t < 60000u; t += 16u) MapEmitters.TickEffects(t);
            Assert.AreEqual(0, player.Plays.Count);
        }

        [Test]
        public void Effects_MissingPreset_WarnsOncePerIdAndIsSkipped()
        {
            var player = new FakePlayer();
            player.Known.Add(44);
            var warnings = new List<string>();
            var markers = new[] { Marker(974, 1f, Vector3.zero), Marker(44, 40f, Vector3.zero), Marker(974, 1f, Vector3.one) };
            Assert.AreEqual(1, MapEmitters.BuildEffects("prontera", markers, player, 0u, warnings.Add));
            MapEmitters.TickEffects(0u);
            Assert.AreEqual(1, player.Plays.Count);
            Assert.AreEqual(44, player.Plays[0].preset);
            Assert.AreEqual(1, warnings.Count);
            Assert.That(warnings[0], Does.Contain("974").And.Contain("prontera"));
        }

        [Test]
        public void Clear_EndsTheGroupAndStopsTheLaunches()
        {
            var player = new FakePlayer();
            player.Known.Add(94);
            player.Durations[94] = 100;
            MapEmitters.BuildEffects("prontera", new[] { Marker(94, 6f, Vector3.zero) }, player, 0u);
            MapEmitters.Clear();
            MapEmitters.TickEffects(100000u);
            Assert.AreEqual(new[] { 7 }, player.Ended);
            Assert.AreEqual(0, player.Plays.Count);
            Assert.AreEqual(0, MapEmitters.EffectCount);
        }

        [Test]
        public void Effects_NoFreeGroup_PlayNothing()
        {
            var player = new FakePlayer { Group = -1 };
            player.Known.Add(94);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Sem grupo livre"));
            Assert.AreEqual(0, MapEmitters.BuildEffects("prontera", new[] { Marker(94, 6f, Vector3.zero) }, player, 0u));
            MapEmitters.TickEffects(0u);
            Assert.AreEqual(0, player.Plays.Count);
        }
    }
}
