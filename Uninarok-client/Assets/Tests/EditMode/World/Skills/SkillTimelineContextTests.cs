using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.SkillData;
using static Uninarok.World.Tests.EffectDbBuilder;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-16 (PLAN-0015 4.11, 6.1): as pontas e os golpes entregues a cada efeito, e o resultado retido de um efeito que
    // tem um objeto por golpe. Efeitos falsos com UsesHits e TryGetHitTime programáveis.

    public class SkillTimelineContextTests : SkillTimelineCastBase
    {
        static SkillSpec MeteorStorm => new SkillSpec(83, "WZ_METEOR", 0x02, 10);

        // Todas as chamadas do asset, com o tipo, a âncora, a outra ponta e os golpes dados.
        static void AssertEnds(SkillTimelineRig t, string asset, SkillPlaceKind kind, uint unit, uint from, int hits = 1)
        {
            var starts = t.Fx.Of(asset);
            Assert.IsNotEmpty(starts, asset);
            foreach (var s in starts)
                Assert.AreEqual((kind, unit, from, hits), (s.Place.Kind, s.Place.UnitId, s.Place.FromId, (int)s.Place.Hits), asset);
        }

        static void AssertCell(SkillTimelineRig t, string asset, int index, int x, int y, uint from)
        {
            var p = t.Fx.Of(asset)[index].Place;
            Assert.AreEqual((SkillPlaceKind.Cell, x, y, from, 1), (p.Kind, (int)p.X, (int)p.Y, p.FromId, (int)p.Hits), asset);
        }

        static EffectDbBuilder CastDb(SkillSpec skill) =>
            Builder()
                .Effect(1, Part("casting.str", loop: true)).Effect(2, Part("aura.str", loop: true)).Effect(3, Part("release.str"))
                .Effect(4, Part("lockon.str", loop: true)).Effect(5, Part("marker.str", loop: true))
                .Aura(0, 2).LockOn(4).CellMarker(5)
                .Skill(skill.Id, R(SkillEffectRole.Casting, 1), R(SkillEffectRole.Release, 3));

        [Test]
        public void SkillTimeline_Context_Cast_OnATarget_EachEffectGetsBothEnds()
        {
            var t = Start(CastDb(FireBolt), FireBolt);
            t.Cast(FireBolt, Poring, 500);
            t.Run(700);
            AssertEnds(t, "casting.str", SkillPlaceKind.Unit, t.Own, Poring);
            AssertEnds(t, "aura.str", SkillPlaceKind.Unit, t.Own, Poring);
            AssertEnds(t, "release.str", SkillPlaceKind.Unit, t.Own, Poring);
            AssertEnds(t, "lockon.str", SkillPlaceKind.Unit, Poring, t.Own);
        }

        [Test]
        public void SkillTimeline_Context_Cast_OnTheGround_MarkerGetsTheCaster_NoOtherEndOnTheCaster()
        {
            var t = Start(CastDb(FireWall), FireWall);
            t.Cast(FireWall, 0, 500, x: 155, y: 205);
            t.Run(700);
            AssertEnds(t, "casting.str", SkillPlaceKind.Unit, t.Own, 0);
            AssertEnds(t, "aura.str", SkillPlaceKind.Unit, t.Own, 0);
            AssertEnds(t, "release.str", SkillPlaceKind.Unit, t.Own, 0);
            Assert.AreEqual(1, t.Fx.Of("marker.str").Count);
            AssertCell(t, "marker.str", 0, 155, 205, t.Own);
        }

        static EffectDbBuilder DamageDb() =>
            Builder()
                .Effect(1, Part("caster.str")).Effect(2, Part("travel.str")).Effect(3, Part("before.str")).Effect(4, Part("target.str"))
                .Effect(5, Part("hit.str")).Effect(6, Part("perblow.str"))
                .PerBlow(6)
                .Skill(FireBolt.Id, R(SkillEffectRole.Caster, 1), R(SkillEffectRole.ToTarget, 2), R(SkillEffectRole.BeforeHit, 3),
                       R(SkillEffectRole.Target, 4), R(SkillEffectRole.Hit, 5));

        [Test]
        public void SkillTimeline_Context_Damage_RolesCarryBothEndsAndTheHitCount()
        {
            var t = Start(DamageDb(), FireBolt);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now, count: 3, damage: 300, action: 8), t.Now);
            t.Run(1200);
            AssertEnds(t, "caster.str", SkillPlaceKind.Unit, t.Own, Poring, 3);
            AssertEnds(t, "perblow.str", SkillPlaceKind.Unit, t.Own, Poring, 3);
            AssertEnds(t, "travel.str", SkillPlaceKind.Travel, Poring, t.Own, 3);
            AssertEnds(t, "before.str", SkillPlaceKind.Unit, Poring, t.Own, 3);
            AssertEnds(t, "target.str", SkillPlaceKind.Unit, Poring, t.Own, 3);
            AssertEnds(t, "hit.str", SkillPlaceKind.Unit, Poring, t.Own, 3);
        }

        [Test]
        public void SkillTimeline_Context_Damage_OnTheCasterItself_CasterEffectsHaveNoOtherEnd()
        {
            var t = Start(DamageDb(), FireBolt);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, t.Own, t.Now, count: 2), t.Now);
            t.Run(100);
            AssertEnds(t, "caster.str", SkillPlaceKind.Unit, t.Own, 0, 2);
            AssertEnds(t, "perblow.str", SkillPlaceKind.Unit, t.Own, 0, 2);
        }

        [Test]
        public void SkillTimeline_Context_NoDamage_CasterGetsTheTarget_SuccessGetsTheCaster()
        {
            var b = Builder().Effect(1, Part("caster.str")).Effect(2, Part("success.str"))
                .Skill(IncreaseAgi.Id, R(SkillEffectRole.Caster, 1), R(SkillEffectRole.Success, 2));
            var t = Start(b, IncreaseAgi);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(IncreaseAgi, t.Own, Poring), t.Now);
            t.Run(100);
            AssertEnds(t, "caster.str", SkillPlaceKind.Unit, t.Own, Poring);
            AssertEnds(t, "success.str", SkillPlaceKind.Unit, Poring, t.Own);
        }

        [Test]
        public void SkillTimeline_Context_Ground_EachPacketGivesItsCellAndTheCaster()
        {
            // Meteor Storm: o servidor avisa cada meteoro com um 0x0117 na sua célula.
            var b = Builder().Extra(MeteorStorm).Effect(1, Part("caster.str")).Effect(2, Part("meteor.str"))
                .Skill(MeteorStorm.Id, R(SkillEffectRole.Caster, 1), R(SkillEffectRole.Ground, 2));
            var t = Start(b, MeteorStorm);
            var cells = new[] { (x: 155, y: 205), (x: 158, y: 201), (x: 153, y: 207) };
            foreach (var c in cells)
            {
                t.Timeline.OnGround(SkillTimelineRig.Ground(MeteorStorm, t.Own, c.x, c.y, t.Now), t.Now);
                t.Run(100);
            }
            AssertEnds(t, "caster.str", SkillPlaceKind.Unit, t.Own, 0);
            Assert.AreEqual(cells.Length, t.Fx.Of("meteor.str").Count);
            for (int i = 0; i < cells.Length; i++) AssertCell(t, "meteor.str", i, cells[i].x, cells[i].y, t.Own);
        }

        [Test]
        public void SkillTimeline_Context_GroundUnit_EffectGetsTheCellAndTheCreator()
        {
            const int Type = 0x7F;
            var t = Start(Builder().Effect(1, Part("wall.str", loop: true)).Ground(Type, 1), FireWall);
            t.World.Rig.Client.Deliver(UnitEntry(5000, t.Own, 155, 205, Type));
            Assert.IsTrue(t.World.Session.SkillUnits.TryGet(5000, out int i));
            t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
            t.Run(50);
            Assert.AreEqual(1, t.Fx.Of("wall.str").Count);
            AssertCell(t, "wall.str", 0, 155, 205, t.Own);
        }
    }

    public class SkillTimelineUsesHitsTests : SkillTimelineCastBase
    {
        const int AttackMt = 400;
        const string Bolt = "bolt.proc", Flash = "flash.str";

        // Fire Bolt e Magnum Break: uma parte por golpe viajando até o alvo e um clarão comum em cada acerto.
        static EffectDbBuilder HitsDb() =>
            Builder()
                .Effect(1, Part(Bolt, kind: EffectPartKind.Procedural)).Effect(2, Part(Flash))
                .Skill(FireBolt.Id, R(SkillEffectRole.ToTarget, 1), R(SkillEffectRole.Hit, 2))
                .Skill(MagnumBreak.Id, R(SkillEffectRole.ToTarget, 1), R(SkillEffectRole.Hit, 2));

        // Os segundos dos testes são exatos em binário: a conversão em ms não depende de arredondamento.
        SkillTimelineRig StartHits(params float[] arrivals)
        {
            var t = Start(HitsDb(), FireBolt, MagnumBreak);
            t.Fx.HitAssets.Add(Bolt);
            if (arrivals.Length > 0) t.Fx.Arrivals[Bolt] = arrivals;
            return t;
        }

        static void Damage(SkillTimelineRig t, int count, int damage = 300) =>
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now, count: count, damage: damage, attackMt: AttackMt,
                                                        action: count > 1 ? 8 : 6), t.Now);

        // O relógio, o modelo, a linha do tempo de skills e a de combate, em quadros de 16 ms.
        static void Run(SkillTimelineRig t, int ms)
        {
            for (int i = 0; i < ms; i += FrameMs)
            {
                t.Run(FrameMs);
                t.World.Session.Timeline.Advance(t.Now);
            }
        }

        static List<DamageNumber> Numbers(SkillTimelineRig t, NumberKind kind = NumberKind.Normal)
        {
            var list = new List<DamageNumber>();
            foreach (var n in t.World.Session.Timeline.Numbers)
                if (n.Kind == kind) list.Add(n);
            list.Sort((a, b) => a.Starts.CompareTo(b.Starts));
            return list;
        }

        static List<uint> HitMoments(SkillTimelineRig t) => t.Events.FindAll(e => e.Kind == SkillEventKind.Hit).ConvertAll(e => e.At);

        [Test]
        public void SkillTimeline_Context_UsesHits_StartsOncePerResult()
        {
            var t = StartHits(0.5f, 0.75f, 1f, 1.25f, 1.5f);
            Damage(t, count: 5, damage: 500);
            Run(t, 2400);
            var bolts = t.Fx.Of(Bolt);
            Assert.AreEqual(1, bolts.Count, "uma vez por resultado, não uma por golpe");
            Assert.AreEqual(5, bolts[0].Place.Hits);
            Assert.AreNotEqual(0, bolts[0].Place.Align);
            Assert.AreEqual(5, t.Fx.Of(Flash).Count, "a parte comum toca em cada golpe");

            // Magnum Break em 5 alvos: 5 resultados, 5 inícios.
            t.Fx.Started.Clear();
            for (uint i = 1; i <= 5; i++)
            {
                t.Monster(Poring + i, 150 + (int)i, 201);
                t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + i, t.Now, attackMt: AttackMt), t.Now);
            }
            Run(t, 2400);
            var starts = t.Fx.Of(Bolt);
            Assert.AreEqual(5, starts.Count);
            var aligns = new HashSet<int>();
            foreach (var s in starts) aligns.Add(s.Place.Align);
            Assert.AreEqual(5, aligns.Count, "um alinhamento por resultado");
        }

        [Test]
        public void SkillTimeline_Context_UsesHits_PlainToTargetPartStartsAtPacket()
        {
            // D27: o projétil comum e o som de lançamento não esperam a chegada dos objetos.
            const string Trail = "trail.str";
            var cue = MomentsRig.Cue("launch");
            var b = Builder()
                .Effect(1, Part(Bolt, kind: EffectPartKind.Procedural))
                .Effect(2, Part(Trail), Part(null, cue: cue, kind: EffectPartKind.Sound))
                .Skill(FireBolt.Id, R(SkillEffectRole.ToTarget, 1), R(SkillEffectRole.ToTarget, 2));
            var t = Start(b, FireBolt);
            t.Fx.HitAssets.Add(Bolt);
            uint now = t.Now;
            Damage(t, count: 3); // o efeito nunca responde: o resultado fica retido até o prazo
            Run(t, FrameMs);

            var trails = t.Fx.Of(Trail);
            Assert.AreEqual(1, trails.Count, "a parte comum começa no pacote");
            var p = trails[0].Place;
            Assert.AreEqual((SkillPlaceKind.Travel, Poring, t.Own, now, now + AttackMt, 3, 0),
                            (p.Kind, p.UnitId, p.FromId, p.Launches, p.Arrives, (int)p.Hits, p.Align));
            Assert.AreEqual(1, t.Sound.Calls.FindAll(c => c.Cue == cue).Count, "o som de lançamento toca no pacote");

            Run(t, 2400);
            Assert.AreEqual(1, t.Fx.Of(Bolt).Count);
            Assert.AreEqual(1, t.Fx.Of(Trail).Count);
            Assert.AreEqual(1, t.Sound.Calls.FindAll(c => c.Cue == cue).Count);
        }

        [Test]
        public void SkillTimeline_Context_UsesHits_NumbersAtArrival()
        {
            var t = StartHits(0.5f, 0.75f, 1f);
            Damage(t, count: 3);
            Run(t, 480);
            Assert.AreEqual(0, Numbers(t).Count, "o attackMT passou: o número espera o objeto chegar");
            Run(t, 640);

            uint start = t.Fx.Of(Bolt)[0].At;
            var expected = new[] { start + 500, start + 750, start + 1000 };
            CollectionAssert.AreEqual(expected, Numbers(t).ConvertAll(n => n.Starts));
            CollectionAssert.AreEqual(expected, HitMoments(t));
            Assert.AreEqual(300, Numbers(t, NumberKind.Total)[0].Value);
        }

        [Test]
        public void SkillTimeline_Context_UsesHits_FallbackAtDeadline()
        {
            var t = StartHits(); // o efeito nunca responde
            uint now = t.Now;
            uint deadline = now + AttackMt + (uint)t.World.Settings.HitAlignWaitMs;
            Damage(t, count: 3);
            Run(t, (int)(deadline - now) - FrameMs);
            Assert.AreEqual(0, Numbers(t).Count);
            Run(t, 600);

            var moments = HitMoments(t);
            Assert.AreEqual(3, moments.Count);
            Assert.That(moments[0], Is.InRange(deadline, deadline + FrameMs));
            Assert.AreEqual(200u, moments[1] - moments[0], "MultiHitGapMs");
            Assert.AreEqual(200u, moments[2] - moments[1]);
            CollectionAssert.AreEqual(moments, Numbers(t).ConvertAll(n => n.Starts));
        }

        [Test]
        public void SkillTimeline_Context_UsesHits_StartFailed_FallsBackNow()
        {
            var t = StartHits(0.5f);
            t.Fx.FailAssets.Add(Bolt);
            uint now = t.Now;
            Damage(t, count: 1);
            Run(t, 64);
            Assert.AreEqual(1, Numbers(t).Count, "sem efeito não há o que esperar");
            Assert.That(HitMoments(t)[0], Is.InRange(now, now + 3 * FrameMs));
        }

        [Test]
        public void SkillTimeline_Context_UsesHits_FewerObjectsThanHits()
        {
            var t = StartHits(0.5f, 0.75f);
            Damage(t, count: 4, damage: 400);
            Run(t, 1300);
            uint start = t.Fx.Of(Bolt)[0].At;
            var expected = new[] { start + 500, start + 750, start + 950, start + 1150 };
            CollectionAssert.AreEqual(expected, HitMoments(t));
            CollectionAssert.AreEqual(expected, Numbers(t).ConvertAll(n => n.Starts));
        }

        [Test]
        public void SkillTimeline_Context_UsesHits_HeldFull_UsesServerTiming()
        {
            const int Held = 256;
            var t = StartHits();
            t.Monster(Poring + 1, 153, 201);
            for (int i = 0; i < Held; i++) Damage(t, count: 1, damage: 50);
            LogAssert.Expect(LogType.Warning, new Regex("."));
            uint now = t.Now;
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring + 1, now, damage: 777, attackMt: AttackMt), now);
            Run(t, 480);

            var numbers = Numbers(t);
            Assert.AreEqual(1, numbers.Count, "só o resultado sem vaga sai no tempo do servidor");
            Assert.AreEqual((Poring + 1, 777, now + AttackMt), (numbers[0].TargetId, numbers[0].Value, numbers[0].Starts));
        }
    }
}
