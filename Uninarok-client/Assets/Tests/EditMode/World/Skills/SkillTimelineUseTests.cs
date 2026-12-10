using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.SkillData;
using static Uninarok.World.Tests.EffectDbBuilder;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-6, FR-8 a FR-11, FR-13 (PLAN-0015 4.4 "Uso", "Fast move", 6.1): o lado de uso do SkillTimeline, com efeitos, palco
    // e som falsos. O golpe sai pelo CombatTimeline da sessão (D5): os números e o hurt se veem nele. A cura é de T7.2 (R3, D16).

    public class SkillTimelineBlowTests : SkillTimelineCastBase
    {
        static readonly SkillSpec DoubleStrafe = new SkillSpec(46, "AC_DOUBLE", 0x01, 5, range: 9);

        // O relógio, o modelo, a linha do tempo de skills e a de combate, em quadros de 16 ms.
        static void Run(SkillTimelineRig t, int ms)
        {
            for (int i = 0; i < ms; i += FrameMs)
            {
                t.Run(FrameMs);
                t.World.Session.Timeline.Advance(t.Now);
            }
        }

        static List<DamageNumber> Numbers(SkillTimelineRig t)
        {
            var list = new List<DamageNumber>();
            foreach (var n in t.World.Session.Timeline.Numbers) list.Add(n);
            return list;
        }

        // ---- um golpe de skill é um golpe da SPEC-0011 (FR-8) ----

        [Test]
        public void SkillTimeline_Blow_Bash_NumberAndHurtAtTheHitMoment_CasterShowsTheSkillMotion()
        {
            var t = Start(Builder(), Bash);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now, damage: 220, attackMt: 400), t.Now);

            Assert.AreEqual(MotionKind.SkillUse, CombatMotion(t.Own).Kind, "o movimento de uso do lançador começa no golpe");
            Run(t, 300);
            Assert.AreEqual(0, Numbers(t).Count, "o número espera o momento do acerto (attackMT)");
            Run(t, 200);
            var numbers = Numbers(t);
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual((Poring, 220, NumberKind.Normal), (numbers[0].TargetId, numbers[0].Value, numbers[0].Kind));
            Assert.AreEqual(MotionKind.Hurt, CombatMotion(Poring).Kind, "o alvo se machuca com o acerto");
            CollectionAssert.AreEqual(new[] { SkillEventKind.Used, SkillEventKind.Hit }, t.Kinds());
        }

        [Test]
        public void SkillTimeline_Blow_DoubleStrafe_TwoNumbersAndTheTotal()
        {
            var t = Start(Builder().Extra(DoubleStrafe), DoubleStrafe);
            // Hercules manda a skill de dois golpes como multi-hit (8): 2 números e o total na soma.
            t.Timeline.OnDamage(SkillTimelineRig.Damage(DoubleStrafe, t.Own, Poring, t.Now, count: 2, damage: 300, action: 8), t.Now);
            Run(t, 1000);

            var numbers = Numbers(t);
            var parts = numbers.FindAll(n => n.Kind == NumberKind.Normal);
            var totals = numbers.FindAll(n => n.Kind == NumberKind.Total);
            Assert.AreEqual(2, parts.Count, "um número por golpe");
            Assert.AreEqual(300, parts[0].Value + parts[1].Value);
            Assert.IsNotEmpty(totals, "o total do multi-hit");
            Assert.AreEqual(300, totals[totals.Count - 1].Value);
            var hits = t.Events.FindAll(e => e.Kind == SkillEventKind.Hit);
            Assert.AreEqual(2, hits.Count);
            Assert.AreEqual(1, t.Events.FindAll(e => e.Kind == SkillEventKind.Used).Count);
        }

        [Test]
        public void SkillTimeline_Blow_MagnumBreak_OneNumberPerMonster_OneUsed()
        {
            var t = Start(Builder(), MagnumBreak);
            uint tick = t.Now;
            for (uint i = 1; i <= 3; i++)
            {
                t.Monster(Poring + i, 150 + (int)i, 201);
                t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + i, tick, damage: 100 * (int)i), t.Now);
            }
            Run(t, 600);

            var numbers = Numbers(t);
            Assert.AreEqual(3, numbers.Count, "um número por monstro");
            for (uint i = 1; i <= 3; i++)
                Assert.IsTrue(numbers.Exists(n => n.TargetId == Poring + i && n.Value == 100 * (int)i), $"monstro {i}");
            Assert.AreEqual(1, t.Events.FindAll(e => e.Kind == SkillEventKind.Used).Count, "um Used por lançador e startTime");
            Assert.AreEqual(3, t.Events.FindAll(e => e.Kind == SkillEventKind.Hit).Count, "um Hit por alvo");
        }

        [Test]
        public void SkillTimeline_Blow_UsedAgain_WhenTheStartTimeChanges()
        {
            var t = Start(Builder(), Bash);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now);
            t.Run(1000);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now);
            Assert.AreEqual(2, t.Events.FindAll(e => e.Kind == SkillEventKind.Used).Count, "o mesmo startTime é um uso; outro é outro uso");
        }

        // ---- um uso, dois pacotes (FR-10, D30) ----

        const uint ServerClockOffset = 50000;

        // Magnum Break com a cúpula no papel Caster: o servidor manda um SKILL_DAMAGE por alvo e um SKILL_NO_DAMAGE para o mesmo uso.
        SkillTimelineRig MagnumWithDome()
        {
            var b = Builder().Effect(1, Part("dome.str")).Skill(MagnumBreak.Id, R(SkillEffectRole.Caster, 1));
            var t = Start(b, MagnumBreak);
            for (uint i = 1; i <= 3; i++) t.Monster(Poring + i, 150 + (int)i, 201);
            return t;
        }

        int UsedCount(SkillTimelineRig t) => t.Events.FindAll(e => e.Kind == SkillEventKind.Used).Count;

        [Test]
        public void SkillTimeline_OneUse_DamageThenNoDamage_OneCasterAndOneUsed()
        {
            var t = MagnumWithDome();
            uint tick = t.Now + ServerClockOffset; // o startTime é do relógio do servidor, não o momento de chegada
            for (uint i = 1; i <= 3; i++) t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + i, tick), t.Now);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(MagnumBreak, t.Own, t.Own), t.Now);
            Run(t, 600);

            Assert.AreEqual(1, t.Fx.Of("dome.str").Count, "a cúpula uma vez por uso");
            Assert.AreEqual(1, UsedCount(t), "um Used por uso");
            Assert.AreEqual(3, t.Events.FindAll(e => e.Kind == SkillEventKind.Hit).Count, "os acertos continuam um por alvo");
        }

        [Test]
        public void SkillTimeline_OneUse_NoDamageThenDamage_OneCasterAndOneUsed()
        {
            var t = MagnumWithDome();
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(MagnumBreak, t.Own, t.Own), t.Now);
            t.Run(32); // o segundo pacote chega dentro de UsedMergeMs
            uint tick = t.Now + ServerClockOffset;
            for (uint i = 1; i <= 3; i++) t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + i, tick), t.Now);
            Run(t, 600);

            Assert.AreEqual(1, t.Fx.Of("dome.str").Count, "a cúpula uma vez por uso");
            Assert.AreEqual(1, UsedCount(t), "um Used por uso");
        }

        [Test]
        public void SkillTimeline_OneUse_NoTarget_OnlyNoDamage_StillOneCaster()
        {
            var t = MagnumWithDome();
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(MagnumBreak, t.Own, t.Own), t.Now);
            Run(t, 600);

            Assert.AreEqual(1, t.Fx.Of("dome.str").Count, "sem alvos a cúpula ainda toca");
            Assert.AreEqual(1, UsedCount(t));
        }

        [Test]
        public void SkillTimeline_OneUse_PacketsFartherThanTheWindow_AreTwoUses()
        {
            var t = MagnumWithDome();
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(MagnumBreak, t.Own, t.Own), t.Now);
            t.Run(t.World.Settings.UsedMergeMs + 100);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + 1, t.Now), t.Now);
            t.Run(32);

            Assert.AreEqual(2, t.Fx.Of("dome.str").Count);
            Assert.AreEqual(2, UsedCount(t));
        }

        [Test]
        public void SkillTimeline_TwoUses_SamePacketKind_StayTwo()
        {
            var t = MagnumWithDome();
            // Dois sem dano seguidos, dentro da janela: a chave pelo tick (aqui, o momento de chegada) os separa.
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(MagnumBreak, t.Own, t.Own), t.Now);
            t.Run(32);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(MagnumBreak, t.Own, t.Own), t.Now);
            Assert.AreEqual(2, UsedCount(t), "dois SKILL_NO_DAMAGE são dois usos");

            // Dois com dano de startTime diferente, no mesmo quadro.
            t.Run(t.World.Settings.UsedMergeMs + 100);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + 1, t.Now), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + 1, t.Now + 1), t.Now);
            Assert.AreEqual(4, UsedCount(t), "dois SKILL_DAMAGE de startTime diferente são dois usos");
            t.Run(32);
            Assert.AreEqual(4, t.Fx.Of("dome.str").Count);
        }

        [Test]
        public void SkillTimeline_OneUse_AThirdPacketOfTheOtherKind_IsANewUse()
        {
            var t = MagnumWithDome();
            // Um par já juntado não junta de novo: um segundo sem dano na janela é outro uso.
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(MagnumBreak, t.Own, t.Own), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + 1, t.Now), t.Now);
            t.Run(32);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(MagnumBreak, t.Own, t.Own), t.Now);
            Assert.AreEqual(2, UsedCount(t));
        }

        [Test]
        public void SkillSettings_UsedMergeMs_DefaultsTo200()
        {
            var s = ScriptableObject.CreateInstance<SkillSettings>();
            try { Assert.AreEqual(200, s.UsedMergeMs); }
            finally { Object.DestroyImmediate(s); }
        }

        [Test]
        public void SkillTimeline_Blow_Miss_ShowsMissOverTheCaster_NoHurt()
        {
            var t = Start(Builder(), Bash);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now, damage: 0), t.Now);
            Run(t, 500);
            var numbers = Numbers(t);
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual((t.Own, NumberKind.Miss), (numbers[0].TargetId, numbers[0].Kind), "o miss aparece sobre quem errou (SPEC-0011 D31)");
            Assert.AreNotEqual(MotionKind.Hurt, CombatMotion(Poring).Kind);
        }

        [Test]
        public void SkillTimeline_Blow_Endure_ShowsTheNumber_TargetDoesNotFlinch()
        {
            var t = Start(Builder(), Bash);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now, damage: 150, action: 4), t.Now);
            Run(t, 500);
            var numbers = Numbers(t);
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual(150, numbers[0].Value);
            Assert.AreNotEqual(MotionKind.Hurt, CombatMotion(Poring).Kind, "o endure não recua");
        }

        [Test]
        public void SkillTimeline_Blow_IncreaseAgi_NoDamage_OnlyMotionAndEffects()
        {
            var b = Builder()
                .Effect(1, Part("caster.str")).Effect(2, Part("success.str"))
                .Skill(IncreaseAgi.Id, R(SkillEffectRole.Caster, 1), R(SkillEffectRole.Success, 2));
            var t = Start(b, IncreaseAgi);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(IncreaseAgi, t.Own, Poring), t.Now);
            Assert.AreEqual(MotionKind.SkillUse, CombatMotion(t.Own).Kind);
            Run(t, 600);

            Assert.AreEqual(0, Numbers(t).Count, "nenhum número: nem dano nem cura (R3)");
            Assert.AreEqual(1, t.Fx.Of("caster.str").Count);
            var success = t.Fx.Of("success.str");
            Assert.AreEqual(1, success.Count, "o servidor confirmou o uso sem dano");
            Assert.AreEqual(Poring, success[0].Place.UnitId, "o sucesso fica sobre quem recebeu");
            CollectionAssert.AreEqual(new[] { SkillEventKind.Used }, t.Kinds());
        }

        [Test]
        public void SkillTimeline_Heal_GreenNumber()
        {
            // FR-8, D16, R3: com a flag HealAmount o campo level do pacote é a quantidade curada; sem ela nenhum número.
            var heal = new SkillSpec(28, "AL_HEAL", 0x10, 250, sp: 40, range: 9, flags: SkillFlags.HealAmount);
            var t = Start(Builder().Flags(heal.Id, SkillFlags.HealAmount), heal, IncreaseAgi);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(heal, t.Own, Poring), t.Now);
            Run(t, 100);
            var numbers = Numbers(t);
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual((Poring, 250, NumberKind.Heal), (numbers[0].TargetId, numbers[0].Value, numbers[0].Kind));

            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(IncreaseAgi, t.Own, Poring), t.Now);
            Run(t, 100);
            Assert.AreEqual(1, Numbers(t).Count, "sem a flag HealAmount nenhum número de cura a mais");
        }

        [Test]
        public void SkillTimeline_Blow_NoDamage_ResultNotOne_PlaysNothing()
        {
            var b = Builder().Effect(2, Part("success.str")).Skill(IncreaseAgi.Id, R(SkillEffectRole.Success, 2));
            var t = Start(b, IncreaseAgi);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(IncreaseAgi, t.Own, Poring, result: 0), t.Now);
            Run(t, 300);
            Assert.AreEqual(0, t.Fx.Started.Count);
            Assert.AreEqual(0, t.Events.Count);
        }

        // ---- o uso acaba o cast (FR-6) ----

        [Test]
        public void SkillTimeline_UseEndsCast_CastEndBeforeUsed()
        {
            var b = Builder()
                .Effect(1, Part("casting.str", loop: true)).Effect(2, Part("release.str"))
                .Skill(FireBolt.Id, R(SkillEffectRole.Casting, 1), R(SkillEffectRole.Release, 2));
            var t = Start(b, FireBolt);
            t.Cast(FireBolt, Poring, 2000);
            t.Run(100);
            Assert.IsTrue(CastOf(t.Own).Active);

            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now), t.Now);
            t.Run(32);

            Assert.IsFalse(CastOf(t.Own).Active, "o cast acabou com o uso, sem esperar o tempo");
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd, SkillEventKind.Used }, t.Kinds().GetRange(0, 3));
            Assert.LessOrEqual(t.Events[1].At, t.Events[2].At);
            Assert.AreEqual(1, t.Fx.Stopped.Count, "o casting parou");
            Assert.AreEqual(1, t.Fx.Of("release.str").Count, "e o fim normal toca o release");

            t.Run(2500);
            Assert.AreEqual(1, t.Events.FindAll(e => e.Kind == SkillEventKind.CastEnd).Count, "o tempo do cast não acaba de novo");
        }

        [Test]
        public void SkillTimeline_UseEndsCast_AlsoOnGroundAndNoDamageUses()
        {
            var t = Start(Builder(), FireWall, IncreaseAgi);
            t.Cast(FireWall, 0, 2000, x: 155, y: 205);
            t.Run(50);
            t.Timeline.OnGround(SkillTimelineRig.Ground(FireWall, t.Own, 155, 205, t.Now), t.Now);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd, SkillEventKind.GroundUsed }, t.Kinds());

            t.Events.Clear();
            t.Cast(IncreaseAgi, t.Own, 2000);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(IncreaseAgi, t.Own, t.Own), t.Now);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd, SkillEventKind.Used }, t.Kinds());
        }

        // ---- recusa do personagem próprio (FR-9) ----

        [Test]
        public void SkillTimeline_Refused_ShowsTheTableTextOverTheCharacter_AndCancelsTheCast()
        {
            var t = Start(Builder().Refusal(1, "Insufficient SP"), FireBolt);
            t.Cast(FireBolt, Poring, 2000);
            t.Run(50);
            t.Timeline.OnRefused(Refused(FireBolt.Id, 1), t.Now);

            var labels = t.Timeline.Labels; // o nome da skill do cast e o texto da recusa
            Assert.AreEqual(2, labels.Length);
            Assert.AreEqual((t.Own, "Insufficient SP"), (labels[1].UnitId, labels[1].Text));
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel, SkillEventKind.Refused }, t.Kinds());
            Assert.IsFalse(CastOf(t.Own).Active);
        }

        [Test]
        public void SkillTimeline_Refused_UnknownCause_ShowsTheGenericText()
        {
            var t = Start(Builder(), FireBolt);
            t.Timeline.OnRefused(Refused(FireBolt.Id, 99), t.Now);
            Assert.AreEqual("skill failed (cause 99)", t.Timeline.Labels[0].Text);
        }

        // ---- fast move (S13, FR-8) ----

        static EffectDbBuilder FastMoveDb() =>
            Builder().Motion(BodyRelocation.Id, CasterKind.Player, Row(SkillAction.Skill, SkillAction.Idle, fast: true));

        [Test]
        public void SkillTimeline_FastMove_TheNextJumpOfTheCaster_GlidesToTheServerCell()
        {
            var t = Start(FastMoveDb(), BodyRelocation);
            t.Timeline.OnGround(SkillTimelineRig.Ground(BodyRelocation, t.Own, 155, 200, t.Now), t.Now);

            Assert.IsTrue(t.Timeline.OnPositionJump(t.Own, 155, 200, t.Now), "o deslize é do pulo rápido");
            var e = t.World.Rig.Get(t.Own);
            Assert.AreEqual(155, e.CellX, "a célula do servidor é a nova de uma vez");
            Assert.IsTrue(e.Gliding);
            Assert.Less(e.PosX, 155f, "o desenho ainda está a caminho");
            t.Run(1200);
            e = t.World.Rig.Get(t.Own);
            Assert.IsFalse(e.Gliding, "chegou");
            Assert.AreEqual(155f, e.PosX, 0.001f);
            Assert.IsFalse(t.Timeline.OnPositionJump(t.Own, 150, 200, t.Now), "um só pulo por uso: o seguinte é um salto");
        }

        [Test]
        public void SkillTimeline_FastMove_KnockBackAndOtherUnits_AreJumps()
        {
            var t = Start(FastMoveDb(), BodyRelocation);
            Assert.IsFalse(t.Timeline.OnPositionJump(t.Own, 155, 200, t.Now), "sem uso de pulo rápido: salto");
            t.Timeline.OnGround(SkillTimelineRig.Ground(BodyRelocation, t.Own, 155, 200, t.Now), t.Now);
            Assert.IsFalse(t.Timeline.OnPositionJump(Poring, 160, 200, t.Now), "outra unidade: salto");
        }

        [Test]
        public void SkillTimeline_FastMove_AfterTheWindow_IsAJump()
        {
            var t = Start(FastMoveDb(), BodyRelocation);
            t.Timeline.OnGround(SkillTimelineRig.Ground(BodyRelocation, t.Own, 155, 200, t.Now), t.Now);
            t.Run(t.World.Settings.FastMoveWindowMs + 100);
            Assert.IsFalse(t.Timeline.OnPositionJump(t.Own, 155, 200, t.Now), "fora da janela o pulo é de outra origem");
        }

        [Test]
        public void SkillTimeline_FastMove_NotAFastMoveSkill_NeverArms()
        {
            var t = Start(Builder(), Bash);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now);
            Assert.IsFalse(t.Timeline.OnPositionJump(t.Own, 155, 200, t.Now));
        }

        // ---- unidades de chão: marcador sem efeito, escondida e atualizada (FR-11) ----

        [Test]
        public void SkillTimeline_Unit_UpdatedInPlace_AnnouncesOnce_AndHidingEndsIt()
        {
            const int Type = 0x7F;
            var b = Builder().Effect(1, Part("wall.str", loop: true)).Ground(Type, 1);
            var t = Start(b, FireWall);
            t.World.Rig.Client.Deliver(UnitEntry(5000, t.Own, 155, 205, Type));
            Assert.IsTrue(t.World.Session.SkillUnits.TryGet(5000, out int i));
            t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
            t.Run(50);
            t.World.Rig.Client.Deliver(UnitEntry(5000, t.Own, 155, 205, Type));
            t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
            t.Run(50);
            Assert.AreEqual(1, t.Events.FindAll(e => e.Kind == SkillEventKind.UnitAppeared).Count, "a atualização no lugar não anuncia de novo");

            t.World.Rig.Client.Deliver(UnitEntry(5000, t.Own, 155, 205, Type, visible: false));
            t.Timeline.OnUnit(i, true, t.World.Session.SkillUnits[i], t.Now);
            t.Run(50);
            Assert.AreEqual(t.Fx.Started.Count, t.Fx.Stopped.Count, "escondida: o efeito acabou");
            Assert.AreEqual(1, t.Events.FindAll(e => e.Kind == SkillEventKind.UnitRemoved).Count);
        }
    }

    // FR-5, D31: a skill sem tempo de cast mostra o nome no uso, uma vez; a com tempo de cast já o mostrou no cast e não repete.
    public class SkillTimelineUseNameTests : SkillTimelineCastBase
    {
        static List<string> Texts(SkillTimelineRig t)
        {
            var list = new List<string>();
            foreach (var l in t.Timeline.Labels) list.Add(l.Text);
            return list;
        }

        [Test]
        public void SkillTimeline_UseName_DamageWithoutCast_ShowsTheNameOnce()
        {
            var t = Start(Builder(), Bash);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now);
            Assert.AreEqual(1, t.Timeline.Labels.Length);
            Assert.AreEqual((t.Own, "SM_BASH !!"), (t.Timeline.Labels[0].UnitId, t.Timeline.Labels[0].Text));
            Assert.AreEqual(3000, t.Timeline.Labels[0].Ends - t.Timeline.Labels[0].Starts, "SkillNameSeconds da SPEC-0014");
            t.Run(500);
            Assert.AreEqual(1, t.Timeline.Labels.Length, "o golpe não mostra o nome de novo");
        }

        [Test]
        public void SkillTimeline_UseName_NoDamageWithoutCast_ShowsTheNameOnce()
        {
            var t = Start(Builder(), IncreaseAgi);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(IncreaseAgi, t.Own, Poring), t.Now);
            CollectionAssert.AreEqual(new[] { "AL_INCAGI !!" }, Texts(t));
        }

        [Test]
        public void SkillTimeline_UseName_GroundWithoutCast_ShowsTheNameOnce()
        {
            var t = Start(Builder(), FireWall);
            t.Timeline.OnGround(SkillTimelineRig.Ground(FireWall, t.Own, 155, 205, t.Now), t.Now);
            CollectionAssert.AreEqual(new[] { "MG_FIREWALL !!" }, Texts(t));
        }

        [Test]
        public void SkillTimeline_UseName_AreaSkill_OnePacketPerTarget_ShowsOneName()
        {
            var t = Start(Builder(), MagnumBreak);
            uint tick = t.Now + 50000;
            for (uint i = 1; i <= 3; i++)
            {
                t.Monster(Poring + i, 150 + (int)i, 201);
                t.Timeline.OnDamage(SkillTimelineRig.Damage(MagnumBreak, t.Own, Poring + i, tick), t.Now);
            }
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(MagnumBreak, t.Own, t.Own), t.Now); // o mesmo uso em outro pacote (D30)
            CollectionAssert.AreEqual(new[] { "SM_MAGNUM !!" }, Texts(t));
        }

        [Test]
        public void SkillTimeline_UseName_TwoUses_ShowTwoNames()
        {
            var t = Start(Builder(), Bash);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now);
            t.Run(1000);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, t.Own, Poring, t.Now), t.Now);
            Assert.AreEqual(2, t.Timeline.Labels.Length);
        }

        [Test]
        public void SkillTimeline_UseName_CastWithTimeThenUse_DoesNotRepeat()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 2000);
            t.Run(100);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now), t.Now);
            CollectionAssert.AreEqual(new[] { "MG_FIREBOLT !!" }, Texts(t), "o nome do cast, uma vez");
        }

        [Test]
        public void SkillTimeline_UseName_CastEndsByTimeThenUseArrives_DoesNotRepeat()
        {
            var t = Start(Builder(), FireBolt, FireWall);
            t.Cast(FireBolt, Poring, 500);
            t.Run(600); // o cast acaba pelo tempo antes de o pacote de uso chegar
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now), t.Now);
            Assert.AreEqual(1, t.Timeline.Labels.Length);

            t.Cast(FireWall, 0, 500, x: 155, y: 205);
            t.Run(600);
            t.Timeline.OnGround(SkillTimelineRig.Ground(FireWall, t.Own, 155, 205, t.Now), t.Now);
            CollectionAssert.AreEqual(new[] { "MG_FIREBOLT !!", "MG_FIREWALL !!" }, Texts(t), "o chão também não repete");
        }

        [Test]
        public void SkillTimeline_UseName_CancelledCastThenAnotherUse_ShowsTheName()
        {
            var t = Start(Builder(), FireBolt);
            t.Cast(FireBolt, Poring, 2000);
            t.Run(100);
            t.Timeline.OnCancel(t.Own, t.Now);
            t.Run(100);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(FireBolt, t.Own, Poring, t.Now), t.Now);
            CollectionAssert.AreEqual(new[] { "MG_FIREBOLT !!", "MG_FIREBOLT !!" }, Texts(t), "o cast cancelado não vale pelo uso seguinte");
        }

        [Test]
        public void SkillTimeline_UseName_HiddenNameSkill_ShowsNoName()
        {
            var t = Start(Builder(), Hiding);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(Hiding, t.Own, t.Own), t.Now);
            Assert.AreEqual(1, t.Events.FindAll(e => e.Kind == SkillEventKind.Used).Count);
            Assert.AreEqual(0, t.Timeline.Labels.Length);
        }

        [Test]
        public void SkillTimeline_UseName_Monster_ShowsNoName()
        {
            var t = Start(Builder(), Bash);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(Bash, Poring, t.Own, t.Now), t.Now);
            t.Timeline.OnNoDamage(SkillTimelineRig.NoDamage(IncreaseAgi, Poring, Poring), t.Now);
            t.Timeline.OnGround(SkillTimelineRig.Ground(FireWall, Poring, 155, 205, t.Now), t.Now);
            Assert.AreEqual(0, t.Timeline.Labels.Length, "monstro não mostra nome");
        }
    }

    // FR-8, D32: o pacote de abertura (dano -30000) que o servidor manda antes de algumas skills de área não é um golpe.
    public class SkillTimelineOpeningTests : SkillTimelineCastBase
    {
        const int Opening = -30000;
        static readonly SkillSpec CartRevolution = new SkillSpec(153, "MC_CARTREVOLUTION", 0x01, 1, range: 1);

        SkillTimelineRig CartWithEffects()
        {
            var b = Builder().Extra(CartRevolution)
                .Effect(1, Part("caster.str")).Effect(2, Part("travel.str")).Effect(3, Part("before.str"))
                .Effect(4, Part("target.str")).Effect(5, Part("hit.str")).Effect(6, Part("blow.str"))
                .Skill(CartRevolution.Id, R(SkillEffectRole.Caster, 1), R(SkillEffectRole.ToTarget, 2), R(SkillEffectRole.BeforeHit, 3),
                       R(SkillEffectRole.Target, 4), R(SkillEffectRole.Hit, 5))
                .PerBlow(6);
            var t = Start(b, CartRevolution);
            t.Monster(Poring + 1, 151, 201);
            return t;
        }

        void Run(SkillTimelineRig t, int ms)
        {
            for (int i = 0; i < ms; i += FrameMs)
            {
                t.Run(FrameMs);
                t.World.Session.Timeline.Advance(t.Now);
            }
        }

        static int NumberCount(SkillTimelineRig t) => t.World.Session.Timeline.Numbers.Length;

        static int HitEffects(SkillTimelineRig t) =>
            t.Fx.Of("travel.str").Count + t.Fx.Of("before.str").Count + t.Fx.Of("target.str").Count + t.Fx.Of("hit.str").Count;

        [Test]
        public void SkillTimeline_Opening_AnnouncesTheUseAndTheMotion_WithoutABlow()
        {
            var t = CartWithEffects();
            t.Timeline.OnDamage(SkillTimelineRig.Damage(CartRevolution, t.Own, Poring, t.Now + 50000, damage: Opening), t.Now);
            Assert.AreEqual(MotionKind.SkillUse, CombatMotion(t.Own).Kind, "o lançador faz o movimento de uso");
            Run(t, 800);

            CollectionAssert.AreEqual(new[] { SkillEventKind.Used }, t.Kinds(), "um Used e nenhum Hit");
            Assert.AreEqual(1, t.Fx.Of("caster.str").Count);
            Assert.AreEqual(0, HitEffects(t), "nenhum efeito de acerto");
            Assert.AreEqual(0, t.Fx.Of("blow.str").Count, "nenhum efeito por golpe");
            Assert.AreEqual(0, NumberCount(t), "nenhum número (nem 30000)");
            Assert.AreNotEqual(MotionKind.Hurt, CombatMotion(Poring).Kind, "o alvo não se machuca");
        }

        [Test]
        public void SkillTimeline_Opening_TheNextDamagePacketIsANormalBlow()
        {
            var t = CartWithEffects();
            uint tick = t.Now + 50000;
            t.Timeline.OnDamage(SkillTimelineRig.Damage(CartRevolution, t.Own, Poring, tick, damage: Opening), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(CartRevolution, t.Own, Poring, tick, damage: 120), t.Now);
            t.Timeline.OnDamage(SkillTimelineRig.Damage(CartRevolution, t.Own, Poring + 1, tick, damage: 80), t.Now);
            Run(t, 800);

            Assert.AreEqual(1, t.Events.FindAll(e => e.Kind == SkillEventKind.Used).Count, "a abertura e os golpes são um uso");
            Assert.AreEqual(1, t.Fx.Of("caster.str").Count);
            Assert.AreEqual(2, t.Events.FindAll(e => e.Kind == SkillEventKind.Hit).Count, "um Hit por golpe de verdade");
            Assert.AreEqual(2, t.Fx.Of("target.str").Count, "o efeito de acerto uma vez em cada alvo, sem repetir no primeiro");
            Assert.AreEqual(2, t.Fx.Of("hit.str").Count);
            Assert.AreEqual(2, t.Fx.Of("blow.str").Count, "um efeito por golpe de verdade");
            var values = new List<int>();
            foreach (var n in t.World.Session.Timeline.Numbers) values.Add(n.Value);
            CollectionAssert.AreEquivalent(new[] { 120, 80 }, values);
        }
    }

    // O fio da sessão (PLAN-0015 4.9): os pacotes chegam pelo cliente de rede falso e vão à linha do tempo da sessão.
    public class SkillTimelineSessionTests
    {
        const uint Poring = MonsterA;

        SkillRig _w;
        readonly List<SkillEvent> _events = new List<SkillEvent>();

        [SetUp]
        public void SetUp() => _events.Clear();

        [TearDown]
        public void TearDown() => _w?.Dispose();

        SkillRig Start(SkillDatabase db = null)
        {
            _w = new SkillRig(null, FireBolt, SkillTimelineCastBase.BodyRelocation);
            if (db != null) _w.Session.UseSkills(_w.Settings, db, new FakeSoundCentre());
            _w.Session.SkillEvent += (in SkillEvent e) => _events.Add(e);
            _w.Monster(Poring, 152, 200);
            return _w;
        }

        List<SkillEventKind> Kinds() => _events.ConvertAll(e => e.Kind);

        void Run(int ms)
        {
            for (int t = 0; t < ms; t += 16)
            {
                _w.Rig.Local.AdvanceMs(16);
                _w.Rig.Model.Advance(_w.Now);
                _w.Session.SkillTimeline.Advance(_w.Now);
            }
        }

        [Test]
        public void WorldSession_SkillCast_StartsTheCast_AndTheModelHoldsIt()
        {
            var w = Start();
            w.Rig.Client.Deliver(Cast(w.Own, Poring, FireBolt.Id, 700, element: 3));
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart }, Kinds());
            Assert.AreEqual(FireBolt.Id, _events[0].SkillId);
            Assert.IsTrue(w.Rig.Model.TryGetSlot(w.Own, out int slot));
            Assert.IsTrue(w.Session.Casts.Of(slot).Active);
            Assert.IsNotNull(w.Session.Preloads, "o preload do mapa nasce com o centro de som");
        }

        [Test]
        public void WorldSession_SkillCastCancel_EndsTheCast()
        {
            var w = Start();
            w.Rig.Client.Deliver(Cast(w.Own, Poring, FireBolt.Id, 2000));
            w.Rig.Client.Deliver(new SKILL_CAST_CANCEL(Hex(Le(w.Own))));
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel }, Kinds());
            Assert.IsTrue(w.Rig.Model.TryGetSlot(w.Own, out int slot));
            Assert.IsFalse(w.Session.Casts.Of(slot).Active);
        }

        [Test]
        public void WorldSession_SkillDamage_EndsTheCast_AnnouncesUsed_AndTheHitLater()
        {
            var w = Start();
            w.Rig.Client.Deliver(Cast(w.Own, Poring, FireBolt.Id, 2000));
            w.Rig.Client.Deliver(SkillTimelineRig.Damage(FireBolt, w.Own, Poring, w.Now));
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd, SkillEventKind.Used }, Kinds());
            Run(600);
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastEnd, SkillEventKind.Used, SkillEventKind.Hit }, Kinds());
        }

        [Test]
        public void WorldSession_UnitVanish_EndsTheCastOfThatUnit()
        {
            var w = Start();
            w.Rig.Client.Deliver(Cast(Poring, w.Own, FireBolt.Id, 2000));
            w.Rig.Client.Deliver(VanishPacket(Poring, 0));
            CollectionAssert.AreEqual(new[] { SkillEventKind.CastStart, SkillEventKind.CastCancel }, Kinds());
            Assert.AreEqual(Poring, _events[1].CasterId);
        }

        [Test]
        public void WorldSession_SkillRefused_AnnouncesAndLabelsTheOwnCharacter()
        {
            var w = Start();
            w.Rig.Client.Deliver(Refused(FireBolt.Id, 1));
            CollectionAssert.AreEqual(new[] { SkillEventKind.Refused }, Kinds());
            Assert.AreEqual(1, w.Session.SkillTimeline.Labels.Length);
        }

        [Test]
        public void WorldSession_SkillUnitEntryAndRemove_AnnounceTheUnit()
        {
            var w = Start();
            w.Rig.Client.Deliver(UnitEntry(5000, w.Own, 155, 205, 0x7F));
            w.Rig.Client.Deliver(new SKILL_UNIT_REMOVE(Hex(Le(5000u))));
            CollectionAssert.AreEqual(new[] { SkillEventKind.UnitAppeared, SkillEventKind.UnitRemoved }, Kinds());
            Assert.AreEqual(0, w.Session.SkillUnits.Count);
        }

        [Test]
        public void WorldSession_EndMap_ForgetsTheCastsUnitsAndLabels_AndLaterPacketsAreIgnored()
        {
            var w = Start();
            w.Rig.Client.Deliver(Cast(w.Own, Poring, FireBolt.Id, 2000));
            w.Rig.Client.Deliver(UnitEntry(5000, w.Own, 155, 205, 0x7F));
            w.Rig.Client.Deliver(Refused(FireBolt.Id, 1));
            _events.Clear();

            w.Session.EndMap();

            Assert.AreEqual(0, w.Session.SkillUnits.Count);
            Assert.AreEqual(0, w.Session.SkillTimeline.Labels.Length);
            Assert.AreEqual(0, _events.Count, "trocar de mapa não anuncia nada");
            w.Rig.Client.Deliver(Cast(w.Own, Poring, FireBolt.Id, 700));
            Assert.AreEqual(0, _events.Count, "sem mundo, nada é lançado");
        }

        [Test]
        public void WorldSession_UnitSnap_AfterAFastMoveUse_GlidesButAKnockBackJumps()
        {
            var db = new EffectDbBuilder().Extra(SkillTimelineCastBase.BodyRelocation)
                .Motion(SkillTimelineCastBase.BodyRelocation.Id, CasterKind.Player, SkillTimelineCastBase.Row(SkillAction.Skill, SkillAction.Idle, fast: true))
                .Build();
            var w = Start(db);

            // sem uso: um pulo (knock-back)
            w.Rig.Client.Deliver(new UNIT_SNAP(Hex(Le(Poring) + Le16(160) + Le16(200))));
            var jumped = w.Rig.Get(Poring);
            Assert.AreEqual(160, jumped.CellX);
            Assert.IsFalse(jumped.Gliding);

            // com o uso: um deslize
            w.Rig.Client.Deliver(SkillTimelineRig.Ground(SkillTimelineCastBase.BodyRelocation, w.Own, 155, 200, w.Now));
            w.Rig.Client.Deliver(new UNIT_SNAP(Hex(Le(w.Own) + Le16(155) + Le16(200))));
            var glided = w.Rig.Get(w.Own);
            Assert.AreEqual(155, glided.CellX);
            Assert.IsTrue(glided.Gliding);
            Assert.Less(glided.PosX, 155f);
        }

        [Test]
        public void WorldSession_UnitSlide_AfterAFastMoveUse_Glides()
        {
            var db = new EffectDbBuilder().Extra(SkillTimelineCastBase.BodyRelocation)
                .Motion(SkillTimelineCastBase.BodyRelocation.Id, CasterKind.Player, SkillTimelineCastBase.Row(SkillAction.Skill, SkillAction.Idle, fast: true))
                .Build();
            var w = Start(db);
            w.Rig.Client.Deliver(SkillTimelineRig.Ground(SkillTimelineCastBase.BodyRelocation, w.Own, 155, 200, w.Now));
            w.Rig.Client.Deliver(new UNIT_SLIDE(Hex(Le(w.Own) + Le16(155) + Le16(200))));
            Assert.IsTrue(w.Rig.Get(w.Own).Gliding, "Shadow Jump e companhia chegam por 0x01FF");
        }
    }
}
