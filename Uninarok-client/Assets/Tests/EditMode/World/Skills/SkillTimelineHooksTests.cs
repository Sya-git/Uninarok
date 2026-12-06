using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.SkillData;
using static Uninarok.World.Tests.EffectDbBuilder;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-13 (PLAN-0015 4.4 "Ganchos", 6.1): os eventos da linha do tempo, em ordem, com os ids do servidor.
    // Teste primeiro: pending T4.4.
    [Ignore("pending T4.4")]
    public class SkillTimelineHooksTests
    {
        const uint Poring = MonsterA;

        SkillTimelineRig _t;

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            _t?.Dispose();
        }

        SkillTimelineRig Start(params SkillSpec[] learned)
        {
            _t = new SkillTimelineRig(new EffectDbBuilder().Build(), learned);
            _t.Monster(Poring, 152, 200);
            return _t;
        }

        [Test]
        public void SkillTimeline_Hooks_FireBolt_CastStartEndUsedThenOneHitPerBolt_InOrder()
        {
            var t = Start(FireBolt);
            t.Cast(FireBolt, Poring, 700, element: 3);
            t.Run(750);
            uint tick = t.Now;
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, tick, count: 3), t.Now);
            t.Run(1500);

            CollectionAssert.AreEqual(new[]
            {
                SkillEventKind.CastStart, SkillEventKind.CastEnd, SkillEventKind.Used,
                SkillEventKind.Hit, SkillEventKind.Hit, SkillEventKind.Hit,
            }, t.Kinds());

            var start = t.Events[0];
            Assert.AreEqual(t.Own, start.CasterId);
            Assert.AreEqual(Poring, start.TargetId);
            Assert.AreEqual(FireBolt.Id, start.SkillId);
            Assert.AreEqual(700, start.CastMs);
            Assert.AreEqual(3, start.Element);

            var used = t.Events[2];
            Assert.AreEqual(t.Own, used.CasterId);
            Assert.AreEqual(FireBolt.Id, used.SkillId);
            Assert.AreEqual(FireBolt.Level, used.Level);

            for (int i = 0; i < 3; i++)
            {
                var hit = t.Events[3 + i];
                Assert.AreEqual(Poring, hit.TargetId, $"alvo do acerto {i}");
                Assert.AreEqual(t.Own, hit.CasterId);
                Assert.AreEqual(i, hit.HitIndex);
                Assert.AreEqual(3, hit.Hits);
                Assert.AreEqual(100, hit.Damage);
                if (i > 0) Assert.AreEqual(200, hit.At - t.Events[2 + i].At, "os acertos de uma skill de vários golpes saem de 200 em 200 ms (attackMT + i × 200)");
            }
        }

        [Test]
        public void SkillTimeline_Hooks_UseBeforeTheCastEnds_StillAnnouncesCastEndBeforeUsed()
        {
            var t = Start(FireBolt);
            t.Cast(FireBolt, Poring, 2000);
            t.Run(100);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now), t.Now);
            t.Run(500);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd, SkillEventKind.Used, SkillEventKind.Hit }, t.Kinds());
        }

        [Test]
        public void SkillTimeline_Hooks_CancelledCast_AnnouncesCastStartThenCastCancel_NoCastEnd()
        {
            var t = Start(FireBolt);
            t.Cast(FireBolt, Poring, 2000);
            t.Run(100);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(2500);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel }, t.Kinds());
            Assert.AreEqual(t.Own, t.Events[1].CasterId);
        }

        [Test]
        public void SkillTimeline_Hooks_FireWall_GroundUsedThenUnitAppeared()
        {
            const int FireWallType = 0x7F;
            var t = Start(FireWall);
            t.Timeline.OnGround(SkillTimelineRig.Ground(FireWall, t.Own, 155, 205, t.Now), t.Now);
            t.World.Rig.Client.Deliver(UnitEntry(5000, t.Own, 155, 205, FireWallType));
            Assert.IsTrue(t.World.Session.SkillUnits.TryGet(5000, out int i));
            t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
            t.Run(100);

            CollectionAssert.AreEqual(new[] { SkillEventKind.GroundUsed, SkillEventKind.UnitAppeared }, t.Kinds());
            var ground = t.Events[0];
            Assert.AreEqual(t.Own, ground.CasterId);
            Assert.AreEqual(FireWall.Id, ground.SkillId);
            Assert.AreEqual(155, ground.X);
            Assert.AreEqual(205, ground.Y);
            var unit = t.Events[1];
            Assert.AreEqual(5000u, unit.UnitId);
            Assert.AreEqual(FireWallType, unit.UnitType);
            Assert.AreEqual(t.Own, unit.CasterId);
        }

        [Test]
        public void SkillTimeline_Hooks_UnitRemoved_IsAnnounced()
        {
            var t = Start(FireWall);
            t.World.Rig.Client.Deliver(UnitEntry(5000, t.Own, 155, 205, 0x7F));
            Assert.IsTrue(t.World.Session.SkillUnits.TryGet(5000, out int i));
            var unit = t.World.Session.SkillUnits[i];
            t.Timeline.OnUnit(i, true, unit, t.Now);
            t.Timeline.OnUnit(i, false, unit, t.Now);
            CollectionAssert.AreEqual(new[] { SkillEventKind.UnitAppeared, SkillEventKind.UnitRemoved }, t.Kinds());
            Assert.AreEqual(5000u, t.Events[1].UnitId);
        }

        [Test]
        public void SkillTimeline_Hooks_Refusal_IsAnnouncedWithTheCause()
        {
            var t = Start(FireBolt);
            t.Timeline.OnRefused(Refused(FireBolt.Id, 1), t.Now);
            CollectionAssert.AreEqual(new[] { SkillEventKind.Refused }, t.Kinds());
            Assert.AreEqual(1, t.Events[0].Cause);
            Assert.AreEqual(FireBolt.Id, t.Events[0].SkillId);
        }

        [Test]
        public void SkillTimeline_Hooks_AListenerThatThrows_IsLogged_AndTheOthersStillRun()
        {
            var t = Start(FireBolt);
            var seen = new List<SkillEventKind>();
            int thrown = 0;
            var logged = new List<string>();
            void OnLog(string m, string s, LogType type) { if (type != LogType.Log) logged.Add(m); }
            t.Timeline.Event += (in SkillEvent e) => { thrown++; throw new InvalidOperationException("listener de teste"); };
            t.Timeline.Event += (in SkillEvent e) => seen.Add(e.Kind);

            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
            try
            {
                t.Cast(FireBolt, Poring, 700);
                t.Run(750);
            }
            finally { Application.logMessageReceived -= OnLog; }

            Assert.AreEqual(2, thrown, "o que lança é chamado em cada evento (início e fim do cast)");
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd }, seen, "os outros rodam, em ordem");
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd }, t.Kinds(), "o gancho do teste também");
            Assert.GreaterOrEqual(logged.Count, 2, "a exceção é registrada");
        }
    }
}
