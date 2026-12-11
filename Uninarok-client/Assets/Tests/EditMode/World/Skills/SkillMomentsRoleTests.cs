using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Audio.Testing;
using Uninarok.SkillData;
using static Uninarok.World.Tests.EffectDbBuilder;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-10, FR-11 (PLAN-0015 4.4, 4.6, 6.1): os papéis da tabela skill→efeito nos momentos da skill e as unidades de
    // chão, pelo SkillTimeline com efeitos, palco e som falsos..
    public class SkillMomentsRoleTests
    {
        const uint Poring = MonsterA;

        SkillTimelineRig _t;
        readonly List<string> _info = new List<string>();

        [SetUp]
        public void SetUp() => Application.logMessageReceived += OnLog;

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            _info.Clear();
            _t?.Dispose();
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log) _info.Add(message);
        }

        SkillTimelineRig Start(EffectDbBuilder b, params SkillSpec[] learned)
        {
            _t = new SkillTimelineRig(b.Build(), learned);
            _t.Monster(Poring, 152, 200);
            return _t;
        }

        static RoleRef R(SkillEffectRole role, int effect, byte level = 0) => new RoleRef(role, effect, level);

        // ---- Fire Bolt (FR-10) ----

        [Test]
        public void SkillMoments_FireBolt_StartsCasting_Travelling_AndOneHitEffectAndSoundPerBolt()
        {
            var hitCue = MomentsRig.Cue("firebolt hit");
            var b = new EffectDbBuilder()
                .Effect(1, Part("casting.str", loop: true))
                .Effect(2, Part("travel.str"))
                .Effect(3, Part("hit.str", cue: hitCue))
                .Skill(FireBolt.Id, R(SkillEffectRole.Casting, 1), R(SkillEffectRole.ToTarget, 2), R(SkillEffectRole.Hit, 3));
            var t = Start(b, FireBolt);

            t.Cast(FireBolt, Poring, 700);
            t.Run(32);
            Assert.AreEqual(1, t.Fx.Of("casting.str").Count, "casting no início do cast");
            Assert.IsTrue(t.Fx.Of("casting.str")[0].Loop);

            t.Run(700);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now, count: 3), t.Now);
            t.Run(1500);

            Assert.AreEqual(1, t.Fx.Of("travel.str").Count, "um travelling do lançador ao alvo");
            Assert.AreEqual(SkillPlaceKind.Travel, t.Fx.Of("travel.str")[0].Place.Kind);
            Assert.AreEqual(t.Own, t.Fx.Of("travel.str")[0].Place.FromId);
            Assert.AreEqual(Poring, t.Fx.Of("travel.str")[0].Place.UnitId);
            Assert.AreEqual(3, t.Fx.Of("hit.str").Count, "um efeito de acerto por bolt");
            Assert.AreEqual(3, t.Sound.Calls.FindAll(c => c.Cue == hitCue).Count, "e um som por bolt");
        }

        [Test]
        public void SkillMoments_BeforeHit_StartsTwoHundredMsBeforeEachHit_WithinAFrame()
        {
            var b = new EffectDbBuilder()
                .Effect(1, Part("before.str"))
                .Effect(2, Part("hit.str"))
                .Skill(FireBolt.Id, R(SkillEffectRole.BeforeHit, 1), R(SkillEffectRole.Hit, 2));
            var t = Start(b, FireBolt);

            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now, count: 3), t.Now);
            t.Run(2000);

            var befores = t.Fx.Of("before.str");
            var hits = t.Fx.Of("hit.str");
            Assert.AreEqual(3, befores.Count);
            Assert.AreEqual(3, hits.Count);
            for (int i = 0; i < 3; i++)
                Assert.LessOrEqual(Mathf.Abs((int)(hits[i].At - befores[i].At) - 200), FrameMs, $"before-hit do acerto {i}");
        }

        [Test]
        public void SkillMoments_CancelledCast_EndsTheCastingEffects_AndSkipsRelease()
        {
            var b = new EffectDbBuilder()
                .Effect(1, Part("casting.str", loop: true))
                .Effect(2, Part("release.str"))
                .Skill(FireBolt.Id, R(SkillEffectRole.Casting, 1), R(SkillEffectRole.Release, 2));
            var t = Start(b, FireBolt);

            t.Cast(FireBolt, Poring, 2000);
            t.Run(100);
            Assert.AreEqual(0, t.Fx.Stopped.Count);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(32);
            CollectionAssert.AreEqual(new[] { t.Fx.Of("casting.str")[0].Token }, t.Fx.Stopped);
            Assert.AreEqual(0, t.Fx.Of("release.str").Count, "release só no fim normal");
        }

        [Test]
        public void SkillMoments_NormalEnd_EndsCasting_AndPlaysRelease()
        {
            var b = new EffectDbBuilder()
                .Effect(1, Part("casting.str", loop: true))
                .Effect(2, Part("release.str"))
                .Skill(FireBolt.Id, R(SkillEffectRole.Casting, 1), R(SkillEffectRole.Release, 2));
            var t = Start(b, FireBolt);

            t.Cast(FireBolt, Poring, 500);
            t.Run(700);
            Assert.AreEqual(1, t.Fx.Stopped.Count, "o casting acabou com o cast");
            Assert.AreEqual(1, t.Fx.Of("release.str").Count);
        }

        // ---- demais papéis ----

        [Test]
        public void SkillMoments_MagnumBreakOnFiveMonsters_AsksTheCueFiveTimes()
        {
            var cue = MomentsRig.Cue("magnum hit");
            var b = new EffectDbBuilder()
                .Effect(1, Part("magnum.str", cue: cue, attached: true))
                .Skill(MagnumBreak.Id, R(SkillEffectRole.Target, 1));
            var t = Start(b, MagnumBreak);
            for (uint i = 1; i <= 5; i++)
            {
                t.Monster(Poring + i, 150 + (int)i, 201);
                t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + i, t.Now), t.Now);
            }
            t.Run(1000);
            Assert.AreEqual(5, t.Sound.Calls.FindAll(c => c.Cue == cue).Count, "o centro de som junta, não os momentos");
        }

        [Test]
        public void SkillMoments_Roles_AreFilteredByLevel()
        {
            var b = new EffectDbBuilder()
                .Effect(1, Part("any.str"))
                .Effect(2, Part("lv10.str"))
                .Effect(3, Part("lv3.str"))
                .Skill(FireBolt.Id, R(SkillEffectRole.Hit, 1), R(SkillEffectRole.Hit, 2, 10), R(SkillEffectRole.Hit, 3, 3));
            var t = Start(b, FireBolt);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now), t.Now); // nível 10
            t.Run(1000);
            Assert.AreEqual(1, t.Fx.Of("any.str").Count, "nível 0: todos");
            Assert.AreEqual(1, t.Fx.Of("lv10.str").Count);
            Assert.AreEqual(0, t.Fx.Of("lv3.str").Count, "outro nível");
        }

        [Test]
        public void SkillMoments_Caster_PlaysOnTheCasterAtUse()
        {
            var b = new EffectDbBuilder()
                .Effect(1, Part("caster.str"))
                .Skill(FireBolt.Id, R(SkillEffectRole.Caster, 1));
            var t = Start(b, FireBolt);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now), t.Now);
            t.Run(300);
            Assert.AreEqual(1, t.Fx.Of("caster.str").Count);
            Assert.AreEqual(t.Own, t.Fx.Of("caster.str")[0].Place.UnitId);
        }

        [Test]
        public void SkillMoments_Ground_PlaysOnTheCell()
        {
            var b = new EffectDbBuilder()
                .Effect(1, Part("ground.str"))
                .Skill(FireWall.Id, R(SkillEffectRole.Ground, 1));
            var t = Start(b, FireWall);
            t.Timeline.OnGround(SkillTimelineRig.Ground(FireWall, t.Own, 155, 205, t.Now), t.Now);
            t.Run(300);
            var started = t.Fx.Of("ground.str");
            Assert.AreEqual(1, started.Count);
            Assert.AreEqual(SkillPlaceKind.Cell, started[0].Place.Kind);
            Assert.AreEqual(155, started[0].Place.X);
            Assert.AreEqual(205, started[0].Place.Y);
        }

        [Test]
        public void SkillMoments_Success_PlaysWhenTheServerConfirmsAUseWithoutDamage()
        {
            var b = new EffectDbBuilder()
                .Effect(1, Part("success.str"))
                .Skill(IncreaseAgi.Id, R(SkillEffectRole.Success, 1));
            var t = Start(b, IncreaseAgi);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(IncreaseAgi, t.Own, t.Own), t.Now);
            t.Run(300);
            Assert.AreEqual(1, t.Fx.Of("success.str").Count);
        }

        [Test]
        public void SkillMoments_PerBlow_PlaysOnTheCasterForEachDamagePacket_ExceptListedSkills()
        {
            var b = new EffectDbBuilder()
                .Effect(1, Part("perblow.str"))
                .PerBlow(1, exceptSkills: Bash.Id)
                .Skill(FireBolt.Id).Skill(Bash.Id);
            var t = Start(b, FireBolt, Bash);
            t.Monster(Poring + 1, 153, 200);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring + 1, t.Now), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now);
            t.Run(1000);
            var started = t.Fx.Of("perblow.str");
            Assert.AreEqual(2, started.Count, "um por pacote, menos a skill da exceção");
            Assert.AreEqual(t.Own, started[0].Place.UnitId);
        }

        [Test]
        public void SkillMoments_SkillWithoutRow_PlaysNothing_AndLogsOneInfoLinePerId()
        {
            var t = Start(new EffectDbBuilder().Effect(1, Part("x.str")), Bash);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now + 100), t.Now + 100);
            t.Run(1000);
            Assert.AreEqual(0, t.Fx.Started.Count);
            Assert.AreEqual(0, t.Sound.Calls.Count);
            Assert.AreEqual(1, _info.FindAll(l => l.Contains(Bash.Id.ToString()) && l.ToLowerInvariant().Contains("effect")).Count, "uma linha por id");
        }

        // ---- unidades de chão (FR-11) ----

        [Test]
        public void SkillMoments_Unit_Visible_PlaysTheTypeEffectInLoop_RemovalEnds()
        {
            const int FireWallType = 0x7F;
            var b = new EffectDbBuilder().Effect(1, Part("firewall.str", loop: true)).Ground(FireWallType, 1);
            var t = Start(b, FireWall);
            t.World.Rig.Client.Deliver(UnitEntry(5000, t.Own, 153, 200, FireWallType));
            Assert.IsTrue(t.World.Session.SkillUnits.TryGet(5000, out int i));
            t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
            t.Run(100);
            var started = t.Fx.Of("firewall.str");
            Assert.AreEqual(1, started.Count);
            Assert.IsTrue(started[0].Loop);
            Assert.AreEqual(0, t.Fx.Stopped.Count);

            t.Timeline.OnUnit(i, false, t.World.Session.SkillUnits[i], t.Now);
            t.Run(32);
            CollectionAssert.AreEqual(new[] { started[0].Token }, t.Fx.Stopped, "a remoção termina o efeito");
        }

        [Test]
        public void SkillMoments_Unit_FireWall_StaysLitUntilTheUnitLeaves()
        {
            // Revisão 2026-12-10 (D34): o 25 tem 640 ms (`length 25 40`); na unidade ele recomeça a cada 512 ms em vez de apagar.
            const int FireWallType = 0x7F;
            var b = new EffectDbBuilder().Effect(25, Part("firewall.str", duration: 640)).Ground(FireWallType, 25);
            var t = Start(b, FireWall);
            t.World.Rig.Client.Deliver(UnitEntry(5003, t.Own, 153, 200, FireWallType));
            Assert.IsTrue(t.World.Session.SkillUnits.TryGet(5003, out int i));
            t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
            for (int step = 0; step < 300; step++)
            {
                t.Run(16);
                if (step == 0) continue;
                int lit = t.Fx.Of("firewall.str").FindAll(s => !t.Fx.Stopped.Contains(s.Token)).Count;
                Assert.GreaterOrEqual(lit, 1, "aceso em " + (step * 16) + " ms");
            }
            Assert.Greater(t.Fx.Of("firewall.str").Count, 8, "recomeçou");

            t.Timeline.OnUnit(i, false, t.World.Session.SkillUnits[i], t.Now);
            t.Run(32);
            Assert.AreEqual(0, t.Fx.Of("firewall.str").FindAll(s => !t.Fx.Stopped.Contains(s.Token)).Count, "a saída apaga tudo");
        }

        [Test]
        public void SkillMoments_Unit_Hidden_PlaysNoEffect()
        {
            const int FireWallType = 0x7F;
            var b = new EffectDbBuilder().Effect(1, Part("firewall.str", loop: true)).Ground(FireWallType, 1);
            var t = Start(b, FireWall);
            t.World.Rig.Client.Deliver(UnitEntry(5001, t.Own, 153, 200, FireWallType, visible: false));
            Assert.IsTrue(t.World.Session.SkillUnits.TryGet(5001, out int i));
            t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
            t.Run(100);
            Assert.AreEqual(0, t.Fx.Started.Count, "oculta: sem desenho");
        }

        // Revisão 2026-12-10 (D35, SPEC-0014 D38): o tipo autorado `none` (0x86, UNT_DUMMYSKILL) não tem desenho nem marcador;
        // o tipo sem linha segue com o marcador.
        [Test]
        public void SkillUnit_HiddenType_NoEffectAndNoMarker_TypeWithoutRow_KeepsTheMarker()
        {
            const int Dummy = 0x86, NoRow = 0x99;
            var db = new EffectDbBuilder().Effect(1, Part("x.str")).Ground(Dummy, -1).Build();
            _t = new SkillTimelineRig(db, FireWall);
            var t = _t;
            var settings = ScriptableObject.CreateInstance<SkillSettings>();
            var root = new GameObject("markers root");
            var markers = new Uninarok.World.View.SkillUnitMarkers(root.transform, null, settings, t.Stage);
            try
            {
                markers.Use(t.World.Session.SkillUnits, db);
                t.World.Rig.Client.Deliver(UnitEntry(5010, t.Own, 153, 200, Dummy));
                Assert.IsTrue(t.World.Session.SkillUnits.TryGet(5010, out int i));
                t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
                t.Run(100);
                markers.Refresh();
                Assert.AreEqual(0, t.Fx.Started.Count, "sem efeito");
                Assert.AreEqual(0, markers.Count, "sem marcador");

                t.World.Rig.Client.Deliver(UnitEntry(5011, t.Own, 154, 200, NoRow));
                markers.Refresh();
                Assert.AreEqual(1, markers.Count, "o tipo sem linha mostra o marcador");
            }
            finally
            {
                // Dispose usa Object.Destroy, que o modo de edição recusa: o mesh e o objeto saem à mão.
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(filter.sharedMesh);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void SkillMoments_Unit_WithoutEffect_StartsNoEffect_LeavingTheMarker()
        {
            // O quad de SkillUnitMarkers (T5.1) cobre a unidade sem efeito; aqui só se vê que o jogador de efeitos não é chamado.
            var t = Start(new EffectDbBuilder().Effect(1, Part("x.str")), FireWall);
            t.World.Rig.Client.Deliver(UnitEntry(5002, t.Own, 153, 200, 0x99));
            Assert.IsTrue(t.World.Session.SkillUnits.TryGet(5002, out int i));
            t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
            t.Run(100);
            Assert.AreEqual(0, t.Fx.Started.Count);
        }
    }
}
