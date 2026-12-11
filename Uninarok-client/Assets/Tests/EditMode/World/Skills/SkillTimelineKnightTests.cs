using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.SkillData;
using static Uninarok.World.Tests.EffectDbBuilder;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-10 (PLAN-0015 4.4 e 4.6, revisão 2026-12-10, Cavaleiro; D36, D37): o papel FirstHit só no acerto 0 de cada
    // resultado e o Interrupted no 0x01B9, com a postura do Auto Counter armada por nível.
    public class SkillTimelineFirstHitTests : SkillTimelineCastBase
    {
        SkillTimelineRig BashWithFirstHit(bool firstUsesHits = false)
        {
            var t = Start(Builder()
                .Effect(1, Part("hit.str")).Effect(2, Part("first.str", kind: firstUsesHits ? EffectPartKind.Procedural : EffectPartKind.Str))
                .Skill(Bash.Id, R(SkillEffectRole.Hit, 1), R(SkillEffectRole.FirstHit, 2)), Bash);
            if (firstUsesHits)
            {
                t.Fx.HitAssets.Add("first.str");
                t.Fx.Arrivals["first.str"] = new[] { 0.1f, 0.3f, 0.5f };
            }
            return t;
        }

        [Test]
        public void SkillTimeline_FirstHit_AThreeHitResult_PlaysFirstHitOnce_AndHitThreeTimes()
        {
            var t = BashWithFirstHit();
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now, count: 3), t.Now);
            t.Run(1500);

            var hits = t.Fx.Of("hit.str");
            var first = t.Fx.Of("first.str");
            Assert.AreEqual(3, hits.Count, "Hit em cada acerto");
            Assert.AreEqual(1, first.Count, "FirstHit só no acerto 0");
            Assert.AreEqual(hits[0].At, first[0].At, "no mesmo momento do acerto 0");
            Assert.AreEqual(Poring, first[0].Place.UnitId, "no alvo, como o Hit");
            Assert.AreEqual(t.Own, first[0].Place.FromId);
        }

        [Test]
        public void SkillTimeline_FirstHit_TwoResults_OneFirstHitEach()
        {
            var t = BashWithFirstHit();
            t.Monster(Poring + 1, 151, 201);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now, count: 2), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring + 1, t.Now, count: 2), t.Now);
            t.Run(1500);

            Assert.AreEqual(2, t.Fx.Of("first.str").Count);
            Assert.AreEqual(4, t.Fx.Of("hit.str").Count);
        }

        [Test]
        public void SkillTimeline_FirstHit_WithAPartThatUsesHits_HoldsTheResultLikeHit()
        {
            // §4.11: o papel entra no alinhamento; a parte que usa golpes começa uma vez, com todos eles.
            var t = BashWithFirstHit(firstUsesHits: true);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now, count: 3), t.Now);
            t.Run(1500);

            var first = t.Fx.Of("first.str");
            Assert.AreEqual(1, first.Count, "uma vez, com todos os golpes; não volta no acerto 0");
            Assert.AreEqual(3, first[0].Place.Hits);
            Assert.AreNotEqual(0, first[0].Place.Align, "retido: com id de alinhamento");
            Assert.AreEqual(3, t.Fx.Of("hit.str").Count);
        }
    }

    // SPEC-0015 FR-10 (PLAN-0015 D40, SPEC-0014 D50): o Struck toca no alvo quando o pacote de dano chega, uma vez por resultado.
    public class SkillTimelineStruckTests : SkillTimelineCastBase
    {
        SkillTimelineRig BashWithStruck(bool firstUsesHits = false)
        {
            var t = Start(Builder()
                .Effect(1, Part("hit.str")).Effect(2, Part("first.str", kind: firstUsesHits ? EffectPartKind.Procedural : EffectPartKind.Str))
                .Effect(3, Part("struck.str"))
                .Skill(Bash.Id, R(SkillEffectRole.Hit, 1), R(SkillEffectRole.FirstHit, 2), R(SkillEffectRole.Struck, 3)), Bash);
            if (firstUsesHits)
            {
                t.Fx.HitAssets.Add("first.str");
                t.Fx.Arrivals["first.str"] = new[] { 0.1f, 0.3f, 0.5f };
            }
            return t;
        }

        [Test]
        public void SkillTimeline_Struck_AThreeHitResult_PlaysOnceAtThePacket_FirstHitAtHit0()
        {
            var t = BashWithStruck();
            uint packet = t.Now;
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now, count: 3, attackMt: 400), t.Now);
            t.Run(1500);

            var struck = t.Fx.Of("struck.str");
            var first = t.Fx.Of("first.str");
            Assert.AreEqual(1, struck.Count, "uma vez por resultado");
            Assert.LessOrEqual(struck[0].At - packet, 16u, "no pacote (até um frame do rig), sem esperar o acerto");
            Assert.AreEqual(Poring, struck[0].Place.UnitId, "no alvo");
            Assert.AreEqual(t.Own, struck[0].Place.FromId);
            Assert.AreEqual(1, first.Count);
            Assert.GreaterOrEqual(first[0].At - struck[0].At, 400u - 16u, "o FirstHit continua no acerto 0, attackMt depois");
        }

        [Test]
        public void SkillTimeline_Struck_AHeldResult_StillPlaysOnceAtThePacket()
        {
            var t = BashWithStruck(firstUsesHits: true);
            uint packet = t.Now;
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now, count: 3), t.Now);
            t.Run(1500);

            var struck = t.Fx.Of("struck.str");
            Assert.AreEqual(1, struck.Count, "retido: uma vez, no pacote");
            Assert.LessOrEqual(struck[0].At - packet, 16u);
        }

        [Test]
        public void SkillTimeline_Struck_TwoResults_OneEach()
        {
            var t = BashWithStruck();
            t.Monster(Poring + 1, 151, 201);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now, count: 2), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring + 1, t.Now, count: 2), t.Now);
            t.Run(1500);

            Assert.AreEqual(2, t.Fx.Of("struck.str").Count);
        }
    }

    public class SkillTimelineInterruptedTests : SkillTimelineCastBase
    {
        SkillTimelineRig Knight(EffectDbBuilder extra = null)
        {
            var b = (extra ?? Builder())
                .Constant(SkillConstantKey.AutoCounterStanceMs, 1000)
                .Constant(SkillConstantKey.AutoCounterMsPerLevel, 400)
                .Effect(1, Part("counter.str")).Effect(2, Part("bolt-cut.str")).Effect(3, Part("casting.str"))
                .Skill(AutoCounter.Id, R(SkillEffectRole.Interrupted, 1));
            return Start(b, AutoCounter, FireBolt, Bash);
        }

        void Stance(SkillTimelineRig t, bool level = true)
        {
            t.Cast(AutoCounter, t.Own, 0);
            t.Run(100);
            if (level) t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(AutoCounter, t.Own, t.Own), t.Now);   // nível 5: 2000 ms
        }

        [Test]
        public void SkillTimeline_Interrupted_ALevel5Stance_Countered1500MsLater_PlaysOnceOnTheCaster()
        {
            var t = Knight();
            uint starts = t.Now;
            Stance(t);
            t.Run(1500 - (int)(t.Now - starts));
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(FrameMs);

            var counter = t.Fx.Of("counter.str");
            Assert.AreEqual(1, counter.Count, "o contra-ataque toca o Interrupted");
            Assert.AreEqual(t.Own, counter[0].Place.UnitId, "no lançador");
            Assert.AreEqual(SkillPlaceKind.Unit, counter[0].Place.Kind);

            t.Run(100);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(FrameMs);
            Assert.AreEqual(1, t.Fx.Of("counter.str").Count, "desarmada, um segundo 0x01B9 não toca");
        }

        [Test]
        public void SkillTimeline_Interrupted_PastTheLevelTime_PlaysNothing()
        {
            var t = Knight();
            Stance(t);
            t.Run(2100);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(FrameMs);
            Assert.AreEqual(0, t.Fx.Of("counter.str").Count, "2000 ms de postura no nível 5");
        }

        [Test]
        public void SkillTimeline_Interrupted_BeforeTheLevelArrives_UsesTheStanceTime()
        {
            var t = Knight();
            Stance(t, level: false);
            t.Run(800);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(FrameMs);
            Assert.AreEqual(1, t.Fx.Of("counter.str").Count, "AutoCounterStanceMs (1000) antes do 0x09CB");

            Stance(t, level: false);
            t.Run(1000);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(FrameMs);
            Assert.AreEqual(1, t.Fx.Of("counter.str").Count, "passado o tempo da postura, nada");
        }

        [Test]
        public void SkillTimeline_Interrupted_ACastInProgress_PlaysTheInterruptedOfTheCastSkill()
        {
            var t = Knight(Builder().Skill(FireBolt.Id, R(SkillEffectRole.Interrupted, 2), R(SkillEffectRole.Casting, 3)));
            Stance(t);
            t.Cast(FireBolt, Poring, 2000);
            t.Run(100);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(FrameMs);

            Assert.AreEqual(1, t.Fx.Of("bolt-cut.str").Count, "o Interrupted da skill do cast");
            Assert.AreEqual(t.Own, t.Fx.Of("bolt-cut.str")[0].Place.UnitId);
            Assert.AreEqual(0, t.Fx.Of("counter.str").Count, "com cast em curso não é o contra-ataque");
            Assert.IsFalse(CastOf(t.Own).Active, "o cast acabou como antes");
        }

        [Test]
        public void SkillTimeline_Interrupted_ACancelledCastWithoutAnInterruptedRow_PlaysNothing()
        {
            var t = Knight(Builder().Skill(FireBolt.Id, R(SkillEffectRole.Casting, 3)));
            t.Cast(FireBolt, Poring, 2000);
            t.Run(100);
            int before = t.Fx.Started.Count;
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(FrameMs);

            Assert.AreEqual(before, t.Fx.Started.Count, "nenhum efeito a mais");
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel }, t.Kinds());
        }
    }

    // SPEC-0015 FR-5 e FR-8 (PLAN-0015 4.4, D38, D39): o nome só no uso e a contagem de golpes negativa.
    public class SkillTimelineNameOnUseAndCountTests : SkillTimelineCastBase
    {
        static SkillSpec BrandishSpear => new SkillSpec(57, "KN_BRANDISHSPEAR", 0x01, 10, flags: SkillFlags.NameOnUse);

        [Test]
        public void SkillTimeline_NameOnUse_NoNameOnTheCast_TheNameOnTheUse()
        {
            var t = Start(Builder().Extra(BrandishSpear), BrandishSpear);
            t.Cast(BrandishSpear, Poring, 350);
            Assert.AreEqual(0, t.Timeline.Labels.Length, "sem nome no começo do cast");
            Assert.IsTrue(CastOf(t.Own).Active, "o cast segue (sem barra é a flag HideCastBar, não esta)");

            t.Run(352);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(BrandishSpear, t.Own, Poring, t.Now), t.Now);
            Assert.AreEqual(1, t.Timeline.Labels.Length, "o nome no uso");
            Assert.AreEqual((t.Own, "KN_BRANDISHSPEAR !!"), (t.Timeline.Labels[0].UnitId, t.Timeline.Labels[0].Text));
        }

        [Test]
        public void SkillTimeline_NameOnUse_ASkillWithoutTheFlag_StillShowsTheNameOnTheCastOnly()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 350);
            Assert.AreEqual(1, t.Timeline.Labels.Length);
            t.Run(352);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now), t.Now);
            Assert.AreEqual(1, t.Timeline.Labels.Length, "o uso não repete o nome do cast (D31)");
        }

        void Run(SkillTimelineRig t, int ms)
        {
            for (int i = 0; i < ms; i += FrameMs)
            {
                t.Run(FrameMs);
                t.World.Session.Timeline.Advance(t.Now);
            }
        }

        static List<int> Values(SkillTimelineRig t, uint target)
        {
            var values = new List<int>();
            foreach (var n in t.World.Session.Timeline.Numbers) if (n.TargetId == target) values.Add(n.Value);
            values.Sort();
            return values;
        }

        [Test]
        public void SkillTimeline_NegativeCount_GivesThatManyHits_WithTheSameNumbersAsThePositive()
        {
            var t = Start(Builder().Extra(BrandishSpear), BrandishSpear);
            t.Monster(Poring + 1, 151, 201);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(BrandishSpear, t.Own, Poring, t.Now + 1, count: -3, damage: 4525, action: 8), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(BrandishSpear, t.Own, Poring + 1, t.Now + 1, count: 3, damage: 4525, action: 8), t.Now);
            Run(t, 1200);

            var hits = t.Events.FindAll(e => e.Kind == SkillEventKind.Hit);
            Assert.AreEqual(3, hits.FindAll(e => e.TargetId == Poring).Count, "-3 são três golpes");
            Assert.AreEqual(3, hits.FindAll(e => e.TargetId == Poring + 1).Count);
            var negative = Values(t, Poring);
            Assert.That(negative.Count, Is.GreaterThanOrEqualTo(3), "três números");
            CollectionAssert.AreEqual(Values(t, Poring + 1), negative, "a mesma divisão do número que a contagem 3");
        }
    }
}
