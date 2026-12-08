using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.SkillData;
using static Uninarok.World.Tests.EffectDbBuilder;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-10, FR-11 (PLAN-0015 4.6, 6.1): as partes de um efeito (atraso, duplicatas, loop, fixação), o som e os grupos,
    // pelo SkillMoments sozinho, com efeitos, palco e centro de som falsos.
    public class SkillMomentsTests
    {
        const uint Caster = 2000000, TargetA = 0x068EB5EC;

        MomentsRig _r;

        [TearDown]
        public void TearDown() => _r?.Dispose();

        MomentsRig Start(EffectDbBuilder b, int pending = 4096) => _r = new MomentsRig(b.Build(), pendingParts: pending);

        static SkillPlace OnUnit(uint id) => new SkillPlace(SkillPlaceKind.Unit, unitId: id);
        static SkillPlace OnCell(int x, int y) => new SkillPlace(SkillPlaceKind.Cell, x: (short)x, y: (short)y);

        // ---- momento e atraso ----

        [Test]
        public void SkillMoments_StartEffect_StartsAtTheGivenTime_NotBefore()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("a.str")));
            uint at = r.Now + 500;
            r.Moments.StartEffect(1, OnUnit(Caster), at);
            r.Step(480);
            Assert.AreEqual(0, r.Fx.Started.Count, "ainda antes do momento");
            r.Step(64);
            Assert.AreEqual(1, r.Fx.Started.Count);
            Assert.AreEqual("a.str", r.Fx.Started[0].Asset);
            Assert.AreEqual(Caster, r.Fx.Started[0].Place.UnitId);
            Assert.LessOrEqual(r.Fx.Started[0].At, at + FrameMs, "no máximo um quadro depois");
        }

        [Test]
        public void SkillMoments_BeforeHit_StartsTwoHundredMsBeforeTheHit_WithinAFrame()
        {
            // O acerto cai em hit; o efeito de before-hit é pedido para hit - 200 (BeforeHitLeadMs, SPEC-0014).
            var r = Start(new EffectDbBuilder().Effect(1, Part("before.str")));
            uint hit = r.Now + 1000;
            r.Moments.StartEffect(1, OnUnit(TargetA), hit - 200);
            r.Step(1200);
            Assert.AreEqual(1, r.Fx.Started.Count);
            Assert.LessOrEqual(Mathf.Abs((int)r.Fx.Started[0].At - (int)(hit - 200)), FrameMs, "200 ms antes do acerto, mais ou menos um quadro");
        }

        [Test]
        public void SkillMoments_PartDelay_AddsToTheStart()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("now.str"), Part("late.str", delay: 300)));
            uint at = r.Now + 100;
            r.Moments.StartEffect(1, OnUnit(Caster), at);
            r.Step(160);
            Assert.AreEqual(1, r.Fx.Started.Count, "só a parte sem atraso");
            Assert.AreEqual("now.str", r.Fx.Started[0].Asset);
            r.Step(320);
            Assert.AreEqual(2, r.Fx.Started.Count);
            Assert.GreaterOrEqual(r.Fx.Of("late.str")[0].At, at + 300 - FrameMs);
            Assert.LessOrEqual(r.Fx.Of("late.str")[0].At, at + 300 + FrameMs);
        }

        // ---- duplicatas ----

        [Test]
        public void SkillMoments_Duplicates_StartsEachCopyAtItsInterval_SoundOnlyOnTheFirst()
        {
            // Duplicates = o total de cópias (0 e 1 = uma só); a primeira toca o som, as outras não.
            var cue = MomentsRig.Cue("dup");
            var r = Start(new EffectDbBuilder().Effect(1, Part("dup.str", cue: cue, duplicates: 3, interval: 100)));
            r.Stage.Place(Caster, Vector3.zero); // sem a unidade no palco não há onde tocar o som
            uint at = r.Now + 50;
            r.Moments.StartEffect(1, OnUnit(Caster), at);
            r.Step(500);
            Assert.AreEqual(3, r.Fx.Started.Count);
            for (int i = 0; i < 3; i++)
                Assert.LessOrEqual(Mathf.Abs((int)r.Fx.Started[i].At - (int)(at + i * 100)), FrameMs, $"cópia {i}");
            Assert.AreEqual(1, r.Plays().Count, "o som toca uma vez");
        }

        [Test]
        public void SkillMoments_NoDuplicates_StartsOnce()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("one.str")));
            r.Moments.StartEffect(1, OnUnit(Caster), r.Now);
            r.Step(1000);
            Assert.AreEqual(1, r.Fx.Started.Count);
        }

        // ---- loop e grupos ----

        [Test]
        public void SkillMoments_Loop_RunsUntilTheGroupEnds()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("loop.str", loop: true)));
            int group = r.Moments.BeginGroup();
            r.Moments.StartEffect(1, OnUnit(Caster), r.Now, group, loop: true);
            r.Step(2000);
            Assert.AreEqual(1, r.Fx.Started.Count);
            Assert.IsTrue(r.Fx.Started[0].Loop);
            Assert.AreEqual(0, r.Fx.Stopped.Count, "enquanto o grupo vive");
            r.Moments.EndGroup(group);
            r.Step(32);
            CollectionAssert.AreEqual(new[] { r.Fx.Started[0].Token }, r.Fx.Stopped);
        }

        [Test]
        public void SkillMoments_Loop_WithDuration_EndsAfterIt()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("loop.str", loop: true, duration: 500)));
            r.Moments.StartEffect(1, OnUnit(Caster), r.Now, loop: true);
            r.Step(400);
            Assert.AreEqual(0, r.Fx.Stopped.Count);
            r.Step(200);
            Assert.AreEqual(1, r.Fx.Stopped.Count, "a duração acabou, sem grupo");
        }

        [Test]
        public void SkillMoments_EndGroup_BeforeThePartStarts_CancelsIt()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("late.str", delay: 500)));
            int group = r.Moments.BeginGroup();
            r.Moments.StartEffect(1, OnUnit(Caster), r.Now, group);
            r.Step(100);
            r.Moments.EndGroup(group);
            r.Step(800);
            Assert.AreEqual(0, r.Fx.Started.Count, "o grupo acabou antes da parte");
        }

        [Test]
        public void SkillMoments_Clear_StopsActiveLoops_AndDropsPending()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("loop.str", loop: true)).Effect(2, Part("later.str", delay: 5000)));
            r.Moments.StartEffect(1, OnUnit(Caster), r.Now, loop: true);
            r.Moments.StartEffect(2, OnUnit(Caster), r.Now);
            r.Step(100);
            r.Moments.Clear();
            Assert.AreEqual(1, r.Fx.Stopped.Count);
            r.Step(6000);
            Assert.AreEqual(0, r.Fx.Of("later.str").Count);
        }

        // ---- som ----

        [Test]
        public void SkillMoments_Sound_OnACell_PlaysAtTheCell_InTheEffectsCategory()
        {
            var cue = MomentsRig.Cue("ground");
            var r = Start(new EffectDbBuilder().Effect(1, Part("g.str", cue: cue)));
            r.Moments.StartEffect(1, OnCell(7, 9), r.Now);
            r.Step(64);
            var plays = r.Plays();
            Assert.AreEqual(1, plays.Count);
            Assert.AreEqual(SoundCallKind.PlayAt, plays[0].Kind);
            Assert.AreSame(cue, plays[0].Cue);
            Assert.AreEqual(new Vector3(7, 0, 9), plays[0].Position);
            Assert.AreSame(r.Settings.EffectsCategory, plays[0].Category);
        }

        [Test]
        public void SkillMoments_Sound_AttachedPart_PlaysOnTheUnit()
        {
            var cue = MomentsRig.Cue("attached");
            var r = Start(new EffectDbBuilder().Effect(1, Part("a.str", cue: cue, attached: true)));
            var unit = r.Stage.Place(TargetA, new Vector3(3, 0, 4));
            r.Moments.StartEffect(1, OnUnit(TargetA), r.Now);
            r.Step(64);
            var plays = r.Plays();
            Assert.AreEqual(1, plays.Count);
            Assert.AreEqual(SoundCallKind.PlayOn, plays[0].Kind);
            Assert.AreSame(unit, plays[0].Unit);
        }

        [Test]
        public void SkillMoments_Sound_NotAttached_OnAUnit_PlaysAtItsPosition()
        {
            var cue = MomentsRig.Cue("free");
            var r = Start(new EffectDbBuilder().Effect(1, Part("a.str", cue: cue)));
            r.Stage.Place(TargetA, new Vector3(3, 0, 4));
            r.Moments.StartEffect(1, OnUnit(TargetA), r.Now);
            r.Step(64);
            var plays = r.Plays();
            Assert.AreEqual(1, plays.Count);
            Assert.AreEqual(SoundCallKind.PlayAt, plays[0].Kind);
            Assert.AreEqual(new Vector3(3, 0, 4), plays[0].Position);
        }

        [Test]
        public void SkillMoments_Sound_PartWithoutCue_PlaysNoSound_ButTheEffectStarts()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("silent.str")));
            r.Moments.StartEffect(1, OnUnit(Caster), r.Now);
            r.Step(64);
            Assert.AreEqual(1, r.Fx.Started.Count);
            Assert.AreEqual(0, r.Sound.Calls.Count);
        }

        [Test]
        public void SkillMoments_Sound_FiveTargets_FiveRequests_DedupeIsTheCentres()
        {
            // Magnum Break em 5 monstros: o mesmo cue 5 vezes; quem junta é o centro de som (SPEC-0013).
            var cue = MomentsRig.Cue("magnum");
            var r = Start(new EffectDbBuilder().Effect(1, Part("hit.str", cue: cue, attached: true)));
            for (uint i = 0; i < 5; i++)
            {
                r.Stage.Place(TargetA + i, new Vector3(i, 0, 0));
                r.Moments.StartEffect(1, OnUnit(TargetA + i), r.Now);
            }
            r.Step(64);
            Assert.AreEqual(5, r.Plays().Count);
            foreach (var call in r.Plays()) Assert.AreSame(cue, call.Cue);
        }

        [Test]
        public void SkillMoments_EndGroup_DoesNotStopSounds()
        {
            var cue = MomentsRig.Cue("cast");
            var r = Start(new EffectDbBuilder().Effect(1, Part("cast.str", cue: cue, loop: true)));
            r.Stage.Place(Caster, Vector3.zero);
            int group = r.Moments.BeginGroup();
            r.Moments.StartEffect(1, OnUnit(Caster), r.Now, group, loop: true);
            r.Step(100);
            r.Moments.EndGroup(group);
            r.Step(100);
            Assert.AreEqual(1, r.Plays().Count);
            Assert.AreEqual(0, r.Sound.Calls.FindAll(c => c.Kind == SoundCallKind.Stop).Count, "o som é de uma só vez; não se interrompe");
        }

        // ---- limites ----

        [Test]
        public void SkillMoments_UnknownEffect_StartsNothing()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("a.str")));
            Assert.DoesNotThrow(() => r.Moments.StartEffect(404, OnUnit(Caster), r.Now));
            r.Step(64);
            Assert.AreEqual(0, r.Fx.Started.Count);
        }

        [Test]
        public void SkillMoments_Advance_ZeroAllocation()
        {
            // FR-15: com laços ativos e partes esperando, um quadro não aloca nada.
            var r = Start(new EffectDbBuilder().Effect(1, Part("loop.str", loop: true)).Effect(2, Part("later.str", delay: 60000)));
            for (uint i = 0; i < 20; i++)
            {
                r.Moments.StartEffect(1, OnUnit(Caster + i), r.Now, loop: true);
                r.Moments.StartEffect(2, OnUnit(Caster + i), r.Now);
            }
            r.Step(64); // os laços começam aqui (a lista do efeito falso aloca)
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            r.Step(1600);
            long after = System.GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0, after - before);
        }

        [Test]
        public void SkillMoments_FullPendingList_DropsTheNewest_WithOneWarning()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("a.str")), pending: 2);
            LogAssert.Expect(LogType.Warning, new Regex("."));
            for (uint i = 0; i < 5; i++) r.Moments.StartEffect(1, OnUnit(Caster + i), r.Now + 100);
            r.Step(200);
            Assert.AreEqual(2, r.Fx.Started.Count);
            CollectionAssert.AreEquivalent(new[] { Caster, Caster + 1 }, r.Fx.Started.ConvertAll(s => s.Place.UnitId), "ficam os mais antigos");
        }

        // ---- FR-16: filtro de partes, momentos de chegada e parte de som (PLAN-0015 4.11) ----

        static SkillPlace Aligned(int align, short hits = 3) =>
            new SkillPlace(SkillPlaceKind.Unit, unitId: TargetA, fromId: Caster, hits: hits, align: align);

        static EffectPart HitPart(string asset, int delay = 0, byte duplicates = 0, int interval = 0) =>
            Part(asset, delay: delay, duplicates: duplicates, interval: interval, kind: EffectPartKind.Procedural);

        // O efeito 1 tem uma parte que usa golpes ("bolt.proc") e uma que não ("flash.str").
        MomentsRig StartMixed()
        {
            var r = Start(new EffectDbBuilder().Effect(1, HitPart("bolt.proc"), Part("flash.str")));
            r.Fx.HitAssets.Add("bolt.proc");
            return r;
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_Filter_HitsOnly_StartsOnlyTheHitParts()
        {
            var r = StartMixed();
            r.Moments.StartEffect(1, Aligned(1), r.Now, filter: SkillPartFilter.HitsOnly);
            r.Step(64);
            CollectionAssert.AreEqual(new[] { "bolt.proc" }, r.Fx.Started.ConvertAll(s => s.Asset));
            Assert.AreEqual(3, r.Fx.Started[0].Place.Hits);
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_Filter_NoHits_StartsOnlyTheOtherParts()
        {
            var r = StartMixed();
            r.Moments.StartEffect(1, OnUnit(TargetA), r.Now, filter: SkillPartFilter.NoHits);
            r.Step(64);
            CollectionAssert.AreEqual(new[] { "flash.str" }, r.Fx.Started.ConvertAll(s => s.Asset));
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_Filter_UsesHits_TrueWhenAnyPartDoes()
        {
            var r = Start(new EffectDbBuilder().Effect(1, Part("flash.str"), HitPart("bolt.proc")).Effect(2, Part("flash.str")));
            r.Fx.HitAssets.Add("bolt.proc");
            Assert.IsTrue(r.Moments.UsesHits(1));
            Assert.IsFalse(r.Moments.UsesHits(2));
            Assert.IsFalse(r.Moments.UsesHits(404), "um efeito que não está na tabela");
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_HitTimes_WaitingUntilThePartStarts()
        {
            var r = StartMixed();
            r.Fx.Arrivals["bolt.proc"] = new[] { 0.5f, 0.75f, 1f };
            var into = new uint[3];
            r.Moments.StartEffect(1, Aligned(7), r.Now + 200, filter: SkillPartFilter.HitsOnly);
            Assert.AreEqual(SkillHitTimes.Waiting, r.Moments.HitTimes(7, into));
            r.Step(100);
            Assert.AreEqual(SkillHitTimes.Waiting, r.Moments.HitTimes(7, into), "a parte ainda não começou");
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_HitTimes_Ready_ConvertsSecondsToServerTime()
        {
            var r = StartMixed();
            r.Fx.Arrivals["bolt.proc"] = new[] { 0.5f, 0.75f, 1f };
            r.Moments.StartEffect(1, Aligned(7), r.Now, filter: SkillPartFilter.HitsOnly);
            r.Step(64);
            var into = new uint[3];
            Assert.AreEqual(SkillHitTimes.Ready, r.Moments.HitTimes(7, into));
            uint start = r.Fx.Started[0].At;
            CollectionAssert.AreEqual(new[] { start + 500, start + 750, start + 1000 }, into);
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_HitTimes_Waiting_WhileTheFirstHitHasNoTime()
        {
            var r = StartMixed(); // sem Arrivals: o efeito ainda não sabe quando chega
            r.Moments.StartEffect(1, Aligned(7), r.Now, filter: SkillPartFilter.HitsOnly);
            r.Step(64);
            Assert.AreEqual(SkillHitTimes.Waiting, r.Moments.HitTimes(7, new uint[3]));
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_HitTimes_Failed_WhenTheStartFails()
        {
            var r = StartMixed();
            r.Fx.FailAssets.Add("bolt.proc");
            r.Moments.StartEffect(1, Aligned(7), r.Now, filter: SkillPartFilter.HitsOnly);
            r.Step(64);
            Assert.AreEqual(SkillHitTimes.Failed, r.Moments.HitTimes(7, new uint[3]));
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_HitTimes_OnlyTheFirstCopyOfTheFirstHitPartCounts()
        {
            var r = Start(new EffectDbBuilder().Effect(1, HitPart("a.proc", duplicates: 3, interval: 100), HitPart("b.proc", delay: 48)));
            r.Fx.HitAssets.Add("a.proc");
            r.Fx.HitAssets.Add("b.proc");
            r.Fx.Arrivals["a.proc"] = new[] { 0.5f };
            r.Fx.Arrivals["b.proc"] = new[] { 2f };
            r.Moments.StartEffect(1, Aligned(7, hits: 1), r.Now, filter: SkillPartFilter.HitsOnly);
            r.Step(400);
            var into = new uint[1];
            Assert.AreEqual(SkillHitTimes.Ready, r.Moments.HitTimes(7, into));
            Assert.AreEqual(r.Fx.Of("a.proc")[0].At + 500, into[0]);
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_HitTimes_Forget_ReleasesTheRecord()
        {
            var r = StartMixed();
            r.Fx.Arrivals["bolt.proc"] = new[] { 0.5f };
            r.Moments.StartEffect(1, Aligned(7, hits: 1), r.Now, filter: SkillPartFilter.HitsOnly);
            r.Step(64);
            r.Moments.Forget(7);
            Assert.AreEqual(SkillHitTimes.Waiting, r.Moments.HitTimes(7, new uint[1]));
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_HitTimes_Failed_WhenTheRecordsAreFull()
        {
            const int Records = 512;
            var r = StartMixed();
            r.Fx.Arrivals["bolt.proc"] = new[] { 0.5f };
            for (int align = 1; align <= Records + 1; align++)
                r.Moments.StartEffect(1, Aligned(align, hits: 1), r.Now, filter: SkillPartFilter.HitsOnly);
            r.Step(64);
            var into = new uint[1];
            Assert.AreEqual(SkillHitTimes.Ready, r.Moments.HitTimes(1, into));
            Assert.AreEqual(SkillHitTimes.Failed, r.Moments.HitTimes(Records + 1, into));
        }

        [Test]
        [Ignore("pending T8.3")]
        public void SkillMoments_SoundPart_DoesNotCallEffect()
        {
            // R16: uma parte Sound só toca o cue; o efeito nunca é pedido para ela.
            var cue = MomentsRig.Cue("only");
            var r = Start(new EffectDbBuilder().Effect(1, Part(null, cue: cue, kind: EffectPartKind.Sound)));
            r.Stage.Place(Caster, Vector3.zero);
            r.Moments.StartEffect(1, OnUnit(Caster), r.Now);
            r.Step(64);
            Assert.AreEqual(0, r.Fx.Started.Count);
            var plays = r.Plays();
            Assert.AreEqual(1, plays.Count);
            Assert.AreSame(cue, plays[0].Cue);
        }
    }
}
