using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Data;
using Uninarok.SkillData;
using static Uninarok.World.Tests.EffectDbBuilder;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-4, FR-5, FR-6, FR-13 (PLAN-0015 4.4 "Cast" e "Fim", 4.5): o lado de cast e movimento do SkillTimeline, com efeitos,
    // palco e som falsos e sem a sessão de rede. O uso (SKILL_DAMAGE etc.) é de T4.4.

    /// <summary>A base dos três grupos: o catálogo de teste com linhas de movimento e a montagem do <see cref="SkillTimelineRig"/>.</summary>
    public abstract class SkillTimelineCastBase
    {
        internal const uint Poring = MonsterA;
        // Skills a mais do catálogo de teste: monge, Body Relocation, Auto Counter e uma de nome oculto.
        internal static SkillSpec FingerOffensive => new SkillSpec(266, "MO_FINGEROFFENSIVE", 0x01, 5);
        internal static SkillSpec BodyRelocation => new SkillSpec(264, "MO_BODYRELOCATION", 0x02, 1);
        internal static SkillSpec AutoCounter => new SkillSpec(61, "KN_AUTOCOUNTER", 0x04, 5, range: 0);
        internal static SkillSpec Hiding => new SkillSpec(51, "TF_HIDING", 0x04, 5, range: 0, flags: SkillFlags.HideName);

        internal static SkillMotion Row(SkillAction cast, SkillAction use, bool frozen = true, byte first = 0, byte count = 0, bool fast = false) =>
            new SkillMotion { Cast = cast, CastFrozen = frozen, Use = use, SliceFirst = first, SliceCount = count, FastMove = fast };

        internal static EffectDbBuilder Builder() =>
            new EffectDbBuilder()
                .Extra(FingerOffensive).Extra(BodyRelocation).Extra(AutoCounter).Extra(Hiding)
                .DefaultMotion(CasterKind.Player, Row(SkillAction.Skill, SkillAction.Skill))
                .DefaultMotion(CasterKind.Doram, Row(SkillAction.Skill, SkillAction.Attack2))
                .DefaultMotion(CasterKind.Monster, Row(SkillAction.None, SkillAction.Attack, frozen: false))
                .Constant(SkillConstantKey.SkillNameSeconds, 3)
                .Constant(SkillConstantKey.AutoCounterStanceMs, 1000);

        internal SkillTimelineRig _t;
        internal readonly List<string> _info = new List<string>();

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

        internal SkillTimelineRig Start(EffectDbBuilder b, params SkillSpec[] learned)
        {
            _t = new SkillTimelineRig(b.Build(), learned);
            _t.Monster(Poring, 152, 200);
            return _t;
        }

        internal int SlotOf(uint id)
        {
            Assert.IsTrue(_t.World.Rig.Model.TryGetSlot(id, out int slot));
            return slot;
        }

        internal SkillCast CastOf(uint id) => _t.World.Session.Casts.Of(SlotOf(id));

        internal UnitMotion CombatMotion(uint id) => _t.World.Session.Timeline.MotionOf(SlotOf(id));

        internal void MonsterCasts(SkillSpec skill, uint target, uint ms) =>
            _t.Timeline.OnCast(SkillTestKit.Cast(Poring, target, skill.Id, ms), _t.Now);

        internal static RoleRef R(SkillEffectRole role, int effect, byte level = 0) => new RoleRef(role, effect, level);
    }

    // ---- FR-4: a escolha do movimento ----

    public class SkillTimelineMotionTests : SkillTimelineCastBase
    {
        [Test]
        public void SkillTimeline_Motion_Bash_IsAnAttackAction_HeldForAtLeast400Ms()
        {
            var t = Start(Builder().Motion(Bash.Id, CasterKind.Player, Row(SkillAction.Skill, SkillAction.Attack)), Bash);
            var m = t.Timeline.MotionOf(t.Own, Bash.Id);
            Assert.AreEqual(SkillAction.Attack, m.Use);
            Assert.AreEqual(0, m.SliceFirst);
            Assert.AreEqual(0, m.SliceCount, "a ação inteira");
            Assert.AreEqual(400, t.Timeline.UseHoldMs(300), "max(attackMT, 400): abaixo de 400, 400");
            Assert.AreEqual(400, t.Timeline.UseHoldMs(400));
            Assert.AreEqual(650, t.Timeline.UseHoldMs(650), "acima de 400, o attackMT");
        }

        [Test]
        public void SkillTimeline_Motion_HoldMinimum_ComesFromTheConstant()
        {
            var t = Start(Builder().Constant(SkillConstantKey.UseHoldMinMs, 500), Bash);
            Assert.AreEqual(500, t.Timeline.UseHoldMs(300));
            Assert.AreEqual(600, t.Timeline.UseHoldMs(600));
        }

        [Test]
        public void SkillTimeline_Motion_FireBolt_UsesThePlayerDefault_CastPoseFrozenThenSkillAction()
        {
            var t = Start(Builder(), FireBolt);
            var m = t.Timeline.MotionOf(t.Own, FireBolt.Id);
            Assert.AreEqual(SkillAction.Skill, m.Cast);
            Assert.IsTrue(m.CastFrozen, "congelada no frame 0");
            Assert.AreEqual(SkillAction.Skill, m.Use);
        }

        [Test]
        public void SkillTimeline_Motion_Monk_HoldsAnIdleStance_AndFingerOffensiveHoldsOneFrame()
        {
            var t = Start(Builder()
                .Motion(MonkSkill(BodyRelocation), CasterKind.Player, Row(SkillAction.Skill, SkillAction.Idle, fast: true))
                .Motion(FingerOffensive.Id, CasterKind.Player, Row(SkillAction.Skill, SkillAction.Skill, first: 4, count: 1)), BodyRelocation, FingerOffensive);
            Assert.AreEqual(SkillAction.Idle, t.Timeline.MotionOf(t.Own, BodyRelocation.Id).Use, "monge: idle");
            var f = t.Timeline.MotionOf(t.Own, FingerOffensive.Id);
            Assert.AreEqual((SkillAction.Skill, (byte)4, (byte)1), (f.Use, f.SliceFirst, f.SliceCount), "um recorte de frames");
        }

        static int MonkSkill(SkillSpec s) => s.Id;

        [Test]
        public void SkillTimeline_Motion_BodyRelocation_IsAFastMove_WithAnIdleAction()
        {
            var t = Start(Builder().Motion(BodyRelocation.Id, CasterKind.Player, Row(SkillAction.Skill, SkillAction.Idle, fast: true)), BodyRelocation);
            var m = t.Timeline.MotionOf(t.Own, BodyRelocation.Id);
            Assert.IsTrue(m.FastMove);
            Assert.AreEqual(SkillAction.Idle, m.Use);
        }

        [Test]
        public void SkillTimeline_Motion_Doram_UsesItsOwnRow_NotThePlayers()
        {
            var t = Start(Builder().Motion(Bash.Id, CasterKind.Player, Row(SkillAction.Skill, SkillAction.Attack)), Bash);
            t.World.Rig.Client.Deliver(Stand(DoramId, 151, 200, type: 0, gid: DoramId, job: 4218));
            Assert.AreEqual(CasterKind.Doram, t.Timeline.CasterKindOf(DoramId));
            Assert.AreEqual(SkillAction.Attack2, t.Timeline.MotionOf(DoramId, FireBolt.Id).Use, "linha padrão do doram");
            Assert.AreEqual(SkillAction.Attack, t.Timeline.MotionOf(t.Own, Bash.Id).Use, "o jogador segue a sua");
        }

        const uint DoramId = 2000004;

        [Test]
        public void SkillTimeline_Motion_Monster_UsesTheMonsterRow_AndKeepsNoCastPose()
        {
            var t = Start(Builder(), FireBolt);
            Assert.AreEqual(CasterKind.Monster, t.Timeline.CasterKindOf(Poring));
            var m = t.Timeline.MotionOf(Poring, FireBolt.Id);
            Assert.AreEqual((SkillAction.None, SkillAction.Attack), (m.Cast, m.Use));

            MonsterCasts(FireBolt, t.Own, 700);
            Assert.AreNotEqual(MotionKind.Cast, CombatMotion(Poring).Kind, "monstro não mantém pose de cast");
            Assert.IsTrue(CastOf(Poring).Active, "mas o cast existe, para a barra");
        }

        [Test]
        public void SkillTimeline_Motion_SkillWithoutARow_UsesTheDefaultRow()
        {
            var t = Start(Builder(), FireBolt);
            var m = t.Timeline.MotionOf(t.Own, 9999);
            Assert.AreEqual((SkillAction.Skill, SkillAction.Skill, true), (m.Cast, m.Use, m.CastFrozen));
        }

        [Test]
        public void SkillTimeline_Motion_EditingARow_ChangesTheMotion_WithoutChangingCode()
        {
            var a = Start(Builder().Motion(Bash.Id, CasterKind.Player, Row(SkillAction.Skill, SkillAction.Attack)), Bash);
            Assert.AreEqual(SkillAction.Attack, a.Timeline.MotionOf(a.Own, Bash.Id).Use);
            _t.Dispose();
            var b = Start(Builder().Motion(Bash.Id, CasterKind.Player, Row(SkillAction.Skill, SkillAction.Attack3)), Bash);
            Assert.AreEqual(SkillAction.Attack3, b.Timeline.MotionOf(b.Own, Bash.Id).Use);
        }

        [Test]
        public void SkillTimeline_Motion_CastPose_IsTheCastActionForTheWholeCastTime()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            var m = CombatMotion(t.Own);
            Assert.AreEqual(MotionKind.Cast, m.Kind);
            Assert.AreEqual(SkillAction.Skill, m.Action);
            Assert.AreEqual(700, m.DurationMs);
            Assert.AreEqual(t.Now, m.Starts);
        }

        [Test]
        public void SkillTimeline_Motion_CastPose_ForADoram_IsAlsoKept()
        {
            var t = Start(Builder(), FireBolt);
            t.World.Rig.Client.Deliver(Stand(DoramId, 151, 200, type: 0, gid: DoramId, job: 4218));
            t.Timeline.OnCast(SkillTestKit.Cast(DoramId, Poring, FireBolt.Id, 500), t.Now);
            Assert.AreEqual(MotionKind.Cast, CombatMotion(DoramId).Kind);
        }

        [Test]
        public void SkillTimeline_Motion_RowWithoutCastAction_KeepsNoPose()
        {
            var t = Start(Builder().Motion(FireBolt.Id, CasterKind.Player, Row(SkillAction.None, SkillAction.Skill)), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            Assert.AreNotEqual(MotionKind.Cast, CombatMotion(t.Own).Kind);
            Assert.IsTrue(CastOf(t.Own).Active);
        }

        // PLAN-0015 4.4 (D33): o CastFrozen da linha chega ao combate; Procurar Pedras se abaixa uma vez, Fire Bolt fica no frame 0.
        [Test]
        public void SkillTimeline_Motion_RowNotFrozen_PlaysTheCastActionOnce_FrozenRowsStayAtFrameZero()
        {
            var t = Start(Builder().Motion(FireBolt.Id, CasterKind.Player, Row(SkillAction.PickUp, SkillAction.None, frozen: false)), FireBolt);
            t.Cast(FireBolt, Poring, 500);
            var m = CombatMotion(t.Own);
            Assert.AreEqual((MotionKind.Cast, SkillAction.PickUp, 500, false), (m.Kind, m.Action, m.DurationMs, m.Frozen));
            _t.Dispose();

            var f = Start(Builder(), FireBolt);
            f.Cast(FireBolt, Poring, 700);
            var frozen = CombatMotion(f.Own);
            Assert.AreEqual((MotionKind.Cast, SkillAction.Skill, true), (frozen.Kind, frozen.Action, frozen.Frozen), "a linha padrão segue congelada");
        }
    }

    // ---- FR-5: o cast ----

    public class SkillTimelineCastTests : SkillTimelineCastBase
    {
        [Test]
        public void SkillTimeline_Cast_FireBolt_BeginsTheCastWithTheServerTimes()
        {
            var t = Start(Builder(), FireBolt);
            uint start = t.Now;
            t.Cast(FireBolt, Poring, 700, element: 3);
            var c = CastOf(t.Own);
            Assert.IsTrue(c.Active);
            Assert.AreEqual((t.Own, Poring, FireBolt.Id, 3, 700), (c.CasterId, c.TargetId, c.SkillId, c.Element, c.CastMs));
            Assert.AreEqual(start, c.Starts);
            Assert.AreEqual(start + 700, c.Ends, "pelo tempo do servidor");
            Assert.IsTrue(t.World.Session.Casts.OwnCasting(t.Now));
        }

        [Test]
        public void SkillTimeline_Cast_Begin_StaysActiveUntilTheEnd_WithinAFrame()
        {
            var t = Start(Builder(), FireBolt);
            uint start = t.Now;
            t.Cast(FireBolt, Poring, 700);
            t.Run(700 - FrameMs);
            Assert.IsTrue(CastOf(t.Own).Active, "um quadro antes do fim");
            t.Run(2 * FrameMs);
            Assert.IsFalse(CastOf(t.Own).Active, "um quadro depois do fim");
            Assert.LessOrEqual(t.Now - start, 700 + 3 * FrameMs);
        }

        [Test]
        public void SkillTimeline_Cast_TurnsTheCasterToTheTarget()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 700); // alvo a leste: (152, 200) visto de (150, 200)
            Assert.AreEqual(UninarokDirection.East, t.World.Rig.Get(t.Own).Facing);
        }

        // PLAN-0015 D41: um uso sem cast (Perfurar, Estocada) também vira o lançador para o alvo, como o rustnarok no SkillUsed.
        [Test]
        public void SkillTimeline_UseWithoutCast_Damage_TurnsTheCasterToTheTarget()
        {
            var t = Start(Builder(), Bash);
            t.World.Rig.Model.Turn(t.Own, UninarokDirection.West, HeadDirection.Straight);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now); // alvo a leste
            Assert.AreEqual(UninarokDirection.East, t.World.Rig.Get(t.Own).Facing);
        }

        [Test]
        public void SkillTimeline_UseWithoutCast_NoDamage_TurnsToAnotherUnit_NotToItself()
        {
            var t = Start(Builder(), Heal);
            t.World.Rig.Model.Turn(t.Own, UninarokDirection.West, HeadDirection.Straight);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(Heal, t.Own, t.Own), t.Now);
            Assert.AreEqual(UninarokDirection.West, t.World.Rig.Get(t.Own).Facing, "em si mesmo não vira");
            t.Run(1000);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(Heal, t.Own, Poring), t.Now);
            Assert.AreEqual(UninarokDirection.East, t.World.Rig.Get(t.Own).Facing);
        }

        [Test]
        public void SkillTimeline_UseWithoutCast_TheSecondPacketOfTheSameUse_DoesNotTurnAgain()
        {
            var t = Start(Builder(), Bash);
            var p = SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now);
            t.Timeline.OnDamage(p, t.Now);
            t.World.Rig.Model.Turn(t.Own, UninarokDirection.South, HeadDirection.Straight);
            t.Timeline.OnDamage(p, t.Now);   // mesmo tick: o mesmo uso, já anunciado
            Assert.AreEqual(UninarokDirection.South, t.World.Rig.Get(t.Own).Facing);
        }

        [Test]
        public void SkillTimeline_Cast_OnTheGround_TurnsToTheCell()
        {
            var t = Start(Builder(), FireWall);
            t.Cast(FireWall, 0, 800, x: 150, y: 205);
            Assert.AreEqual(UninarokDirection.North, t.World.Rig.Get(t.Own).Facing, "y maior é norte");
        }

        [Test]
        public void SkillTimeline_Cast_Aura_OfTheElement_PlaysOnTheCasterInLoop()
        {
            var t = Start(Builder().Effect(1, Part("fireaura.str")).Aura(3, 1), FireBolt);
            t.Cast(FireBolt, Poring, 700, element: 3);
            t.Run(2 * FrameMs);
            var started = t.Fx.Of("fireaura.str");
            Assert.AreEqual(1, started.Count);
            Assert.AreEqual(SkillPlaceKind.Unit, started[0].Place.Kind);
            Assert.AreEqual(t.Own, started[0].Place.UnitId);
            Assert.IsTrue(started[0].Loop, "dura o cast todo");
        }

        [Test]
        public void SkillTimeline_Cast_Aura_OfAnElementWithoutOne_PlaysNothing()
        {
            var t = Start(Builder().Effect(1, Part("fireaura.str")).Aura(3, 1), FireBolt);
            t.Cast(FireBolt, Poring, 700, element: 0);
            t.Run(2 * FrameMs);
            Assert.AreEqual(0, t.Fx.Started.Count);
        }

        [Test]
        public void SkillTimeline_Cast_HideCastAura_SuppressesTheAura_ButNotTheCastingRole()
        {
            var t = Start(Builder()
                .Effect(1, Part("fireaura.str")).Effect(2, Part("casting.str", loop: true))
                .Aura(3, 1).Skill(FireBolt.Id, R(SkillEffectRole.Casting, 2)).Flags(FireBolt.Id, SkillFlags.HideCastAura), FireBolt);
            t.Cast(FireBolt, Poring, 700, element: 3);
            t.Run(2 * FrameMs);
            Assert.AreEqual(0, t.Fx.Of("fireaura.str").Count);
            Assert.AreEqual(1, t.Fx.Of("casting.str").Count);
        }

        [Test]
        public void SkillTimeline_Cast_CastingRole_StartsWithTheCast_InLoop_OnTheCaster()
        {
            var t = Start(Builder().Effect(1, Part("casting.str", loop: true)).Skill(FireBolt.Id, R(SkillEffectRole.Casting, 1)), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            t.Run(2 * FrameMs);
            var started = t.Fx.Of("casting.str");
            Assert.AreEqual(1, started.Count);
            Assert.IsTrue(started[0].Loop);
            Assert.AreEqual(t.Own, started[0].Place.UnitId);
        }

        [Test]
        public void SkillTimeline_Cast_CastingRole_OfALevelOtherThanTheCasts_IsLeftOut()
        {
            var t = Start(Builder().Effect(1, Part("any.str")).Effect(2, Part("lv5.str"))
                .Skill(FireBolt.Id, R(SkillEffectRole.Casting, 1), R(SkillEffectRole.Casting, 2, 5)), FireBolt);
            t.Cast(FireBolt, Poring, 700); // o pacote de cast não traz o nível: só as referências de todos os níveis
            t.Run(2 * FrameMs);
            Assert.AreEqual(1, t.Fx.Of("any.str").Count);
            Assert.AreEqual(0, t.Fx.Of("lv5.str").Count);
        }

        // ---- o papel casting sem laço forçado (FR-5, D29) ----

        [Test]
        public void SkillTimeline_Cast_CastingRole_PartWithoutLoop_PlaysOnce_NotForcedIntoALoop()
        {
            // O clarão do início de Disparo Violento: uma parte sem laço toca uma vez, mesmo num cast longo.
            var t = Start(Builder().Effect(1, Part("flash.str")).Skill(FireBolt.Id, R(SkillEffectRole.Casting, 1)), FireBolt);
            t.Cast(FireBolt, Poring, 1500);
            t.Run(1600);
            var started = t.Fx.Of("flash.str");
            Assert.AreEqual(1, started.Count, "uma vez no cast");
            Assert.IsFalse(started[0].Loop, "a referência casting não força laço");
            Assert.IsFalse(t.Fx.Stopped.Contains(started[0].Token), "um efeito de uma vez não é parado: termina sozinho");
        }

        [Test]
        public void SkillTimeline_Cast_CastingRole_LoopPart_LastsUntilTheCastEnds()
        {
            var t = Start(Builder().Effect(1, Part("flash.str"), Part("hold.str", loop: true)).Skill(FireBolt.Id, R(SkillEffectRole.Casting, 1)),
                          FireBolt);
            t.Cast(FireBolt, Poring, 700);
            t.Run(2 * FrameMs);
            var hold = t.Fx.Of("hold.str");
            Assert.AreEqual(1, hold.Count);
            Assert.IsTrue(hold[0].Loop, "a parte marcada Loop segue em laço");
            Assert.IsFalse(t.Fx.Of("flash.str")[0].Loop, "a outra parte do mesmo efeito não");
            Assert.IsFalse(t.Fx.Stopped.Contains(hold[0].Token), "ainda no cast");

            t.Run(800);
            Assert.IsTrue(t.Fx.Stopped.Contains(hold[0].Token), "o laço termina no fim do cast");
        }

        [Test]
        public void SkillTimeline_Cast_AuraLockOnAndCellMarker_StayInLoop_UntilTheCastEnds()
        {
            // Partes sem laço: aura, lock-on e marcador continuam em laço forçado pelo cast todo.
            var t = Start(Builder().Effect(1, Part("aura.str")).Effect(2, Part("lockon.str")).Effect(3, Part("cell.str"))
                .Aura(3, 1).LockOn(2).CellMarker(3), FireBolt, FireWall);
            t.Cast(FireBolt, Poring, 700, element: 3);
            t.Run(2 * FrameMs);
            var aura = t.Fx.Of("aura.str");
            var lockOn = t.Fx.Of("lockon.str");
            Assert.AreEqual((1, 1), (aura.Count, lockOn.Count));
            Assert.IsTrue(aura[0].Loop && lockOn[0].Loop);
            t.Run(800);
            Assert.IsTrue(t.Fx.Stopped.Contains(aura[0].Token) && t.Fx.Stopped.Contains(lockOn[0].Token), "terminam no fim do cast");

            t.Cast(FireWall, 0, 700, x: 155, y: 205);
            t.Run(2 * FrameMs);
            var cell = t.Fx.Of("cell.str");
            Assert.AreEqual(1, cell.Count);
            Assert.IsTrue(cell[0].Loop);
            t.Run(800);
            Assert.IsTrue(t.Fx.Stopped.Contains(cell[0].Token));
        }

        [Test]
        public void SkillTimeline_Cast_LockOn_PlaysOnTheTarget()
        {
            var t = Start(Builder().Effect(2, Part("lockon.str")).LockOn(2), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            t.Run(2 * FrameMs);
            var started = t.Fx.Of("lockon.str");
            Assert.AreEqual(1, started.Count);
            Assert.AreEqual((SkillPlaceKind.Unit, Poring), (started[0].Place.Kind, started[0].Place.UnitId));
            Assert.IsTrue(started[0].Loop);
        }

        [Test]
        public void SkillTimeline_Cast_OnYourself_ShowsNoLockOn()
        {
            var t = Start(Builder().Effect(2, Part("lockon.str")).LockOn(2), Heal);
            t.Cast(Heal, t.Own, 500);
            t.Run(2 * FrameMs);
            Assert.AreEqual(0, t.Fx.Of("lockon.str").Count);
        }

        [Test]
        public void SkillTimeline_Cast_OnTheGround_ShowsTheCellMarker_AndNoLockOn()
        {
            var t = Start(Builder().Effect(2, Part("lockon.str")).Effect(3, Part("cell.str")).LockOn(2).CellMarker(3), FireWall);
            t.Cast(FireWall, 0, 800, x: 155, y: 205);
            t.Run(2 * FrameMs);
            var started = t.Fx.Of("cell.str");
            Assert.AreEqual(1, started.Count);
            Assert.AreEqual((SkillPlaceKind.Cell, 155, 205), (started[0].Place.Kind, (int)started[0].Place.X, (int)started[0].Place.Y));
            Assert.AreEqual(0, t.Fx.Of("lockon.str").Count);
        }

        [Test]
        public void SkillTimeline_Cast_WithoutCastTime_ShowsNothing()
        {
            var t = Start(Builder().Effect(1, Part("fireaura.str")).Effect(2, Part("lockon.str")).Aura(0, 1).LockOn(2), Heal);
            t.Cast(Heal, Poring, 0);
            t.Run(2 * FrameMs);
            Assert.IsFalse(CastOf(t.Own).Active, "nada de barra");
            Assert.AreEqual(0, t.Fx.Started.Count);
            Assert.AreNotEqual(MotionKind.Cast, CombatMotion(t.Own).Kind);
            Assert.AreEqual(0, t.Timeline.Labels.Length);
            Assert.AreEqual(0, t.Events.Count);
        }

        [Test]
        public void SkillTimeline_Cast_PlayerCast_ShowsTheSkillNameWithTwoExclamationMarks()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            Assert.AreEqual(1, t.Timeline.Labels.Length);
            var label = t.Timeline.Labels[0];
            Assert.AreEqual("MG_FIREBOLT !!", label.Text);
            Assert.AreEqual(t.Own, label.UnitId);
            Assert.AreEqual(3000, label.Ends - label.Starts, "SkillNameSeconds da SPEC-0014");
        }

        [Test]
        public void SkillTimeline_Cast_Label_GoesAwayAfterSkillNameSeconds()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            t.Run(2900);
            Assert.AreEqual(1, t.Timeline.Labels.Length);
            t.Run(200);
            Assert.AreEqual(0, t.Timeline.Labels.Length);
        }

        [Test]
        public void SkillTimeline_Cast_MonsterCast_ShowsTheBarButNoName()
        {
            var t = Start(Builder(), FireBolt);
            MonsterCasts(FireBolt, t.Own, 700);
            Assert.IsTrue(CastOf(Poring).Active, "barra: o cast está registrado");
            Assert.AreEqual(0, t.Timeline.Labels.Length, "monstro não mostra nome");
        }

        [Test]
        public void SkillTimeline_Cast_HiddenNameSkill_ShowsNoName()
        {
            var t = Start(Builder(), Hiding);
            t.Cast(Hiding, t.Own, 500);
            Assert.IsTrue(CastOf(t.Own).Active);
            Assert.AreEqual(0, t.Timeline.Labels.Length);
        }

        [Test]
        public void SkillTimeline_Cast_Doram_ShowsTheName()
        {
            var t = Start(Builder(), FireBolt);
            t.World.Rig.Client.Deliver(Stand(2000004, 151, 200, type: 0, gid: 2000004, job: 4218));
            t.Timeline.OnCast(SkillTestKit.Cast(2000004, Poring, FireBolt.Id, 500), t.Now);
            Assert.AreEqual(1, t.Timeline.Labels.Length);
            Assert.AreEqual(2000004u, t.Timeline.Labels[0].UnitId);
        }

        [Test]
        public void SkillTimeline_Cast_AutoCounter_HoldsTheStanceForTheConstant_WithoutABar()
        {
            var t = Start(Builder().Constant(SkillConstantKey.AutoCounterStanceMs, 1200)
                .Motion(AutoCounter.Id, CasterKind.Player, Row(SkillAction.Skill, SkillAction.Attack)), AutoCounter);
            t.Cast(AutoCounter, t.Own, 0);
            var m = CombatMotion(t.Own);
            Assert.AreEqual(MotionKind.SkillUse, m.Kind);
            Assert.AreEqual(1200, m.DurationMs, "AutoCounterStanceMs");
            Assert.AreEqual(SkillAction.Attack, m.Action);
            Assert.IsFalse(CastOf(t.Own).Active, "sem barra");
            Assert.AreEqual(0, t.Timeline.Labels.Length);
        }

        [Test]
        public void SkillTimeline_Cast_AutoCounter_WithAServerCastTime_StillShowsNoBar()
        {
            var t = Start(Builder().Motion(AutoCounter.Id, CasterKind.Player, Row(SkillAction.Skill, SkillAction.Attack)), AutoCounter);
            t.Cast(AutoCounter, t.Own, 700);
            Assert.IsFalse(CastOf(t.Own).Active);
            Assert.AreEqual(1000, CombatMotion(t.Own).DurationMs);
        }

        [Test]
        public void SkillTimeline_Cast_ASkillWithoutAnEffectRow_LogsOneInfoLinePerId()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            t.Cast(FireBolt, Poring, 700);
            Assert.AreEqual(1, _info.FindAll(l => l.Contains(FireBolt.Id.ToString()) && l.ToLowerInvariant().Contains("effect")).Count);
        }

        [Test]
        public void SkillTimeline_Cast_ANewCastOnTheSameUnit_ReplacesTheOldOne()
        {
            var t = Start(Builder().Effect(1, Part("casting.str", loop: true)).Skill(FireBolt.Id, R(SkillEffectRole.Casting, 1)).Skill(Bash.Id), FireBolt, Bash);
            t.Cast(FireBolt, Poring, 2000);
            t.Run(2 * FrameMs);
            t.Cast(Bash, Poring, 900);
            t.Run(2 * FrameMs);
            Assert.AreEqual(Bash.Id, CastOf(t.Own).SkillId);
            Assert.AreEqual(1, t.Fx.Stopped.Count, "os efeitos do primeiro acabaram");
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel, SkillEventKind.CastStart }, t.Kinds());
        }

        [Test]
        public void SkillTimeline_Cast_Hook_CastStart_CarriesTheServerIds()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 700, element: 3);
            Assert.AreEqual(1, t.Events.Count);
            var e = t.Events[0];
            Assert.AreEqual(SkillEventKind.CastStart, e.Kind);
            Assert.AreEqual((t.Own, Poring, FireBolt.Id, 700, 3), (e.CasterId, e.TargetId, e.SkillId, e.CastMs, e.Element));
        }

        [Test]
        public void SkillTimeline_Cast_Hook_ASkillOnTheGround_CarriesTheCell()
        {
            var t = Start(Builder(), FireWall);
            t.Cast(FireWall, 0, 800, x: 155, y: 205);
            Assert.AreEqual((155, 205), ((int)t.Events[0].X, (int)t.Events[0].Y));
        }

        [Test]
        public void SkillTimeline_Cast_Hook_AListenerThatThrows_IsLogged_AndTheOthersStillRun()
        {
            var t = Start(Builder(), FireBolt);
            var seen = new List<SkillEventKind>();
            t.Timeline.Event += (in SkillEvent e) => throw new System.InvalidOperationException("listener de teste");
            t.Timeline.Event += (in SkillEvent e) => seen.Add(e.Kind);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("listener de teste"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("listener de teste"));
            t.Cast(FireBolt, Poring, 300);
            t.Run(400);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd }, seen);
        }
    }

    // ---- FR-6: o fim do cast ----

    public class SkillTimelineEndTests : SkillTimelineCastBase
    {
        EffectDbBuilder WithAura() =>
            Builder().Effect(1, Part("aura.str")).Effect(2, Part("lockon.str")).Effect(3, Part("release.str")).Effect(4, Part("casting.str", loop: true))
                .Aura(3, 1).LockOn(2)
                .Skill(FireBolt.Id, R(SkillEffectRole.Casting, 4), R(SkillEffectRole.Release, 3));

        [Test]
        public void SkillTimeline_End_AtTheEndTime_BarPoseAuraAndLockOnEnd_AndReleasePlays()
        {
            var t = Start(WithAura(), FireBolt);
            t.Cast(FireBolt, Poring, 700, element: 3);
            t.Run(2 * FrameMs);
            Assert.AreEqual(3, t.Fx.Started.Count, "casting, aura e lock-on");
            Assert.AreEqual(0, t.Fx.Stopped.Count);

            t.Run(750);
            Assert.IsFalse(CastOf(t.Own).Active, "a barra acabou");
            Assert.AreEqual(3, t.Fx.Stopped.Count, "os três efeitos de laço pararam");
            Assert.AreEqual(1, t.Fx.Of("release.str").Count, "release só no fim normal");
            Assert.IsFalse(t.World.Session.Casts.OwnCasting(t.Now));
        }

        [Test]
        public void SkillTimeline_End_AtTheEndTime_AnnouncesOneCastEnd_AndNoCancel()
        {
            var t = Start(WithAura(), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            t.Run(1500);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd }, t.Kinds());
            Assert.AreEqual((t.Own, FireBolt.Id, 700), (t.Events[1].CasterId, t.Events[1].SkillId, t.Events[1].CastMs));
        }

        [Test]
        public void SkillTimeline_End_NotYetDue_KeepsEverythingRunning()
        {
            var t = Start(WithAura(), FireBolt);
            t.Cast(FireBolt, Poring, 700, element: 3);
            t.Run(600);
            Assert.IsTrue(CastOf(t.Own).Active);
            Assert.AreEqual(0, t.Fx.Stopped.Count);
            Assert.AreEqual(1, t.Events.Count);
        }

        [Test]
        public void SkillTimeline_End_Cancel_EndsEverything_AndSkipsRelease()
        {
            var t = Start(WithAura(), FireBolt);
            t.Cast(FireBolt, Poring, 2000, element: 3);
            t.Run(100);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(2 * FrameMs);

            Assert.IsFalse(CastOf(t.Own).Active, "barra");
            Assert.AreNotEqual(MotionKind.Cast, CombatMotion(t.Own).Kind, "pose");
            Assert.AreEqual(3, t.Fx.Stopped.Count, "aura, lock-on e casting");
            Assert.AreEqual(0, t.Fx.Of("release.str").Count);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel }, t.Kinds());
            Assert.AreEqual(t.Own, t.Events[1].CasterId);
        }

        [Test]
        public void SkillTimeline_End_Cancel_ThenTheTimeRuns_AnnouncesNoCastEnd()
        {
            var t = Start(WithAura(), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            t.Run(100);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(2500);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel }, t.Kinds());
        }

        [Test]
        public void SkillTimeline_End_OwnCancel_IsLoggedOnceAtInfoLevel()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 2000);
            _info.Clear();
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Timeline.OnCancel(t.Own, t.Now); // o segundo não tem cast para cancelar
            t.Run(100);
            var lines = _info.FindAll(l => l.Contains("cancel") && l.Contains(FireBolt.Id.ToString()));
            Assert.AreEqual(1, lines.Count, string.Join(" | ", _info));
        }

        [Test]
        public void SkillTimeline_End_CancelOfAnotherUnit_LogsNothing()
        {
            var t = Start(Builder(), FireBolt);
            MonsterCasts(FireBolt, t.Own, 2000);
            _info.Clear();
            t.Timeline.OnCancel(Poring, t.Now);
            Assert.IsFalse(CastOf(Poring).Active);
            Assert.AreEqual(0, _info.FindAll(l => l.Contains("cancel")).Count);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel }, t.Kinds());
        }

        [Test]
        public void SkillTimeline_End_CancelWithoutACast_DoesNothing()
        {
            var t = Start(Builder(), FireBolt);
            _info.Clear();
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Timeline.OnCancel(999999, t.Now);
            Assert.AreEqual(0, t.Events.Count);
            Assert.AreEqual(0, _info.Count);
        }

        [Test]
        public void SkillTimeline_End_EndedFromOutside_IsAnnouncedAsCancelled_AndStopsTheEffects()
        {
            var t = Start(WithAura(), FireBolt);
            t.Cast(FireBolt, Poring, 2000, element: 3);
            t.Run(100);
            t.World.Session.Casts.EndOwn(); // uma recusa do servidor (FR-9)
            t.Run(2 * FrameMs);
            Assert.AreEqual(3, t.Fx.Stopped.Count);
            Assert.AreEqual(0, t.Fx.Of("release.str").Count);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel }, t.Kinds());
        }

        [Test]
        public void SkillTimeline_End_Clear_StopsEverythingAndAnnouncesNothing()
        {
            var t = Start(WithAura(), FireBolt);
            t.Cast(FireBolt, Poring, 2000, element: 3);
            t.Run(100);
            t.Timeline.Clear();
            Assert.AreEqual(3, t.Fx.Stopped.Count);
            Assert.AreEqual(0, t.Timeline.Labels.Length);
            t.Run(2500);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart }, t.Kinds(), "nada novo depois do Clear");
        }

        [Test]
        public void SkillTimeline_End_TwoCasters_EndIndependently()
        {
            var t = Start(WithAura(), FireBolt);
            t.Cast(FireBolt, Poring, 700);
            MonsterCasts(FireBolt, t.Own, 1500);
            t.Run(800);
            Assert.IsFalse(CastOf(t.Own).Active);
            Assert.IsTrue(CastOf(Poring).Active);
            t.Timeline.OnCancel(Poring, t.Now);
            Assert.IsFalse(CastOf(Poring).Active);
        }
    }
}
