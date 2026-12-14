using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Packets;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-2, FR-3 (uso), FR-9 (PLAN-0015 4.3): o uso de skills do personagem próprio pela conexão simulada, sem cena.
    // O personagem entra em (150, 200), a skill da lista vem do servidor.
    public class OwnSkillUseTests
    {
        const uint Poring = MonsterA;
        readonly SkillSpec _identify = new SkillSpec(40, "MC_IDENTIFY", 0x04, 1, sp: 10, range: 0);

        SkillRig _r;
        readonly List<string> _info = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _r = Start();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            _info.Clear();
            _r.Dispose();
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log) _info.Add(message);
        }

        static SkillRig Start(Func<Uninarok.Networking.Data.CharInfo, Uninarok.Networking.Data.CharInfo> character = null) =>
            new SkillRig(character, Bash, FireBolt, FireWall, Endure, IncreaseAgi, Heal, Sword, LandMine);

        OwnSkillUse Use => _r.Session.SkillUse;
        int SkillPackets => _r.Count(PacketIds.USE_SKILL_TO_ID) + _r.Count(PacketIds.USE_SKILL_TO_POS);
        int Walks => _r.Count(PacketIds.REQUEST_MOVE);
        List<Uninarok.Networking.Tests.FakeNetworkClient.SentPacket> Sent => _r.Rig.Client.Sent;
        int SkillLines() => _info.FindAll(l => l.IndexOf("skill", StringComparison.OrdinalIgnoreCase) >= 0).Count;

        // ---- si mesmo (FR-2) ----

        [Test]
        public void OwnSkillUse_Self_SendsAtOnce_WithoutArming()
        {
            Assert.AreEqual(SkillUseResult.Sent, Use.Choose(Endure.Id));
            Assert.AreEqual(1, Sent.Count);
            Assert.AreEqual(UseOnIdBytes(10, Endure.Id, _r.Own), Sent[0].Bytes, "o nível aprendido, o próprio id");
            Assert.AreNotEqual(SkillUseState.Armed, Use.State, "o cursor não muda");
        }

        [Test]
        public void OwnSkillUse_ExplicitLevel_BelowLearned_IsSent_AboveIsRefused()
        {
            Assert.AreEqual(SkillUseResult.Sent, Use.Choose(Endure.Id, 4));
            Assert.AreEqual(UseOnIdBytes(4, Endure.Id, _r.Own), Sent[0].Bytes);
            _r.Rig.Client.ClearRecords();
            Use.Cancel();
            Assert.AreEqual(SkillUseResult.LevelTooHigh, Use.Choose(Bash.Id, 11), "/skill bash 11 com nível 10 (FR-3)");
            Assert.AreEqual(0, Sent.Count);
            Assert.AreEqual(SkillUseState.Idle, Use.State);
        }

        // ---- bloqueios: nada é enviado ----

        [Test]
        public void OwnSkillUse_NotLearned_Passive_AndUnknown_SendNothing()
        {
            Assert.AreEqual(SkillUseResult.NotLearned, Use.Choose(MagnumBreak.Id));
            Assert.AreEqual(SkillUseResult.NotLearned, Use.Choose(9999));
            Assert.AreEqual(SkillUseResult.Passive, Use.Choose(Sword.Id));
            Assert.AreEqual(0, Sent.Count);
            Assert.AreEqual(SkillUseState.Idle, Use.State);
        }

        [Test]
        public void OwnSkillUse_Dead_SendsNothing()
        {
            _r.Dispose();
            _r = Start(c => { c.Hp = 0; return c; });
            Assert.AreEqual(SkillUseResult.Dead, Use.Choose(Endure.Id));
            Assert.AreEqual(0, Sent.Count);
        }

        [Test]
        public void OwnSkillUse_Sitting_SendsNothing()
        {
            _r.Rig.Client.Deliver(Act(_r.Own, 2));
            Assert.AreEqual(EntityState.Sitting, _r.Rig.Get(_r.Own).State);
            Assert.AreEqual(SkillUseResult.Sitting, Use.Choose(Endure.Id));
            Assert.AreEqual(0, Sent.Count);
        }

        [Test]
        public void OwnSkillUse_WhileCasting_SendsNothing()
        {
            _r.OwnCast(FireBolt, 1500);
            Assert.AreEqual(SkillUseResult.Casting, Use.Choose(Endure.Id));
            Assert.AreEqual(0, Sent.Count);
        }

        [Test]
        public void OwnSkillUse_DuringTheAfterCastDelay_SendsNothing_UntilItEnds()
        {
            _r.Rig.Client.Deliver(PostDelay(_r.Own, 700));
            Assert.AreEqual(SkillUseResult.Delay, Use.Choose(Endure.Id));
            Assert.AreEqual(0, Sent.Count);
            _r.Run(750);
            Assert.AreEqual(SkillUseResult.Sent, Use.Choose(Endure.Id));
            Assert.AreEqual(1, Sent.Count);
        }

        [Test]
        public void OwnSkillUse_DuringASkillCooldown_SendsNothing_OnlyForThatSkill()
        {
            _r.Rig.Client.Deliver(Cooldown(Endure.Id, 1000));
            Assert.AreEqual(SkillUseResult.Delay, Use.Choose(Endure.Id));
            Assert.AreEqual(0, Sent.Count);
            Assert.AreEqual(SkillUseResult.Armed, Use.Choose(IncreaseAgi.Id), "outra skill não espera");
            Use.Cancel();
            _r.Run(1050);
            Assert.AreEqual(SkillUseResult.Sent, Use.Choose(Endure.Id));
        }

        // ---- unidade: Increase AGI (FR-2) ----

        [Test]
        public void OwnSkillUse_IncreaseAgi_Choose_Arms_AndSendsNothing()
        {
            Assert.AreEqual(SkillUseResult.Armed, Use.Choose(IncreaseAgi.Id));
            Assert.AreEqual((SkillUseState.Armed, IncreaseAgi.Id, 10, SkillTarget.Unit), (Use.State, Use.ArmedSkill, Use.ArmedLevel, Use.ArmedTarget));
            Assert.AreEqual(0, Sent.Count);
        }

        [Test]
        public void OwnSkillUse_IncreaseAgi_OnSelf_SendsOne()
        {
            Use.Choose(IncreaseAgi.Id);
            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(_r.Own, false));
            Assert.AreEqual(1, Sent.Count);
            Assert.AreEqual(UseOnIdBytes(10, IncreaseAgi.Id, _r.Own), Sent[0].Bytes);
            Assert.AreEqual(SkillUseState.Requested, Use.State);
        }

        [Test]
        public void OwnSkillUse_IncreaseAgi_OnAnotherPlayer_SendsOne()
        {
            _r.Player(PlayerB, 152, 200);
            Use.Choose(IncreaseAgi.Id);
            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(PlayerB, false));
            Assert.AreEqual(1, Sent.Count);
            Assert.AreEqual(UseOnIdBytes(10, IncreaseAgi.Id, PlayerB), Sent[0].Bytes);
        }

        [Test]
        public void OwnSkillUse_IncreaseAgi_OnAMonster_NeedsShift()
        {
            _r.Monster(Poring, 152, 200);
            Use.Choose(IncreaseAgi.Id);
            Assert.AreEqual(SkillUseResult.NotAllowedTarget, Use.UseOnUnit(Poring, false));
            Assert.AreEqual(0, Sent.Count);
            Assert.AreEqual(SkillUseState.Armed, Use.State, "segue armada");
            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(Poring, true));
            Assert.AreEqual(1, Sent.Count);
            Assert.AreEqual(UseOnIdBytes(10, IncreaseAgi.Id, Poring), Sent[0].Bytes);
        }

        [Test]
        public void OwnSkillUse_OffensiveSkill_OnAPlayer_IsNotAllowed()
        {
            _r.Player(PlayerB, 151, 200);
            Use.Choose(Bash.Id);
            Assert.AreEqual(SkillUseResult.NotAllowedTarget, Use.UseOnUnit(PlayerB, true));
            Assert.AreEqual(0, Sent.Count);
            Assert.AreEqual(SkillUseState.Armed, Use.State);
        }

        // ---- chão ----

        [Test]
        public void OwnSkillUse_FireWall_Armed_ClickOnACell_SendsGroundRequest()
        {
            Assert.AreEqual(SkillUseResult.Armed, Use.Choose(FireWall.Id));
            Assert.AreEqual(SkillTarget.Ground, Use.ArmedTarget);
            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnCell(152, 203));
            Assert.AreEqual(1, Sent.Count);
            Assert.AreEqual(UseOnPosBytes(5, FireWall.Id, 152, 203), Sent[0].Bytes);
        }

        [Test]
        public void OwnSkillUse_TrapSkill_OnACell_IsNotAllowed()
        {
            Assert.AreEqual(SkillUseResult.Armed, Use.Choose(LandMine.Id));
            Assert.AreEqual(SkillUseResult.NotAllowedTarget, Use.UseOnCell(152, 201), "R9");
            Assert.AreEqual(0, Sent.Count);
        }

        [Test]
        public void OwnSkillUse_UnitSkill_OnACell_IsNotAllowed_GroundSkill_OnAUnit_IsNotAllowed()
        {
            _r.Monster(Poring, 151, 200);
            Use.Choose(Bash.Id);
            Assert.AreEqual(SkillUseResult.NotAllowedTarget, Use.UseOnCell(151, 200));
            Use.Cancel();
            Use.Choose(FireWall.Id);
            Assert.AreEqual(SkillUseResult.NotAllowedTarget, Use.UseOnUnit(Poring, false));
            Assert.AreEqual(0, Sent.Count);
        }

        [Test]
        public void OwnSkillUse_Cancel_DisarmsAndSendsNothing()
        {
            Use.Choose(FireWall.Id);
            Use.Cancel();
            Assert.AreEqual(SkillUseState.Idle, Use.State);
            Assert.AreEqual(0, Sent.Count);
        }

        // ---- aproximação (S4) ----

        [Test]
        public void OwnSkillUse_Bash_OutOfRange_Walks_ThenRequestsAsSoonAsInRange()
        {
            _r.Monster(Poring, 156, 200);
            Use.Choose(Bash.Id);
            Assert.AreEqual(SkillUseResult.Approaching, Use.UseOnUnit(Poring, false));
            Assert.AreEqual(SkillUseState.Approaching, Use.State);
            Assert.AreEqual(1, Walks, "anda até o alcance");
            Assert.AreEqual(0, SkillPackets, "fora do alcance o servidor descartaria o pedido");

            var own = _r.Rig.Get(_r.Own);
            _r.Rig.Client.Deliver(OwnMove(own.CellX, own.CellY, 155, 200, _r.Now));
            _r.Run(200);
            Assert.AreEqual(0, SkillPackets, "ainda andando fora do alcance");
            _r.Run(900);
            Assert.AreEqual(1, SkillPackets);
            Assert.AreEqual(UseOnIdBytes(10, Bash.Id, Poring), Sent[Sent.Count - 1].Bytes);
            Assert.AreEqual(SkillUseState.Requested, Use.State);
        }

        [Test]
        public void OwnSkillUse_Approach_WalksAgain_AtMostEveryApproachRepeat()
        {
            _r.Monster(Poring, 156, 200);
            Use.Choose(Bash.Id);
            Use.UseOnUnit(Poring, false);
            Assert.AreEqual(1, Walks);
            _r.Run(100);
            Assert.AreEqual(1, Walks, "antes de ApproachRepeatMs nada de novo");
            _r.Run(200);
            Assert.AreEqual(2, Walks, "o servidor não andou: pede de novo");
        }

        [Test]
        public void OwnSkillUse_InRange_RequestsWithoutWalking()
        {
            _r.Monster(Poring, 151, 200);
            Use.Choose(Bash.Id);
            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(Poring, false));
            Assert.AreEqual(0, Walks);
            Assert.AreEqual(1, SkillPackets);
        }

        [Test]
        public void OwnSkillUse_Approach_NoPath_IsRefused()
        {
            // o alvo está fora do mapa conhecido: nenhum caminho
            _r.Monster(Poring, 5000, 5000);
            Use.Choose(Bash.Id);
            Assert.AreEqual(SkillUseResult.NoPath, Use.UseOnUnit(Poring, false));
            Assert.AreEqual(0, Sent.Count);
        }

        // ---- watchdog (D4) ----

        [Test]
        public void OwnSkillUse_Reply_Cast_Use_EndTheWait()
        {
            Use.Choose(IncreaseAgi.Id);
            Use.UseOnUnit(_r.Own, false);
            Assert.AreEqual(SkillUseState.Requested, Use.State);
            Use.OnCast(Cast(_r.Own, _r.Own, IncreaseAgi.Id, 800), _r.Now);
            Assert.AreEqual(SkillUseState.Idle, Use.State, "a skill foi aceita");

            Use.Choose(Heal.Id);
            Use.UseOnUnit(_r.Own, false);
            Use.OnUse(_r.Own, Heal.Id, _r.Now);
            Assert.AreEqual(SkillUseState.Idle, Use.State);
        }

        [Test]
        public void OwnSkillUse_Reply_OfAnotherCasterOrSkill_DoesNotEndTheWait()
        {
            Use.Choose(IncreaseAgi.Id);
            Use.UseOnUnit(_r.Own, false);
            Use.OnUse(PlayerB, IncreaseAgi.Id, _r.Now);
            Use.OnUse(_r.Own, Heal.Id, _r.Now);
            Assert.AreEqual(SkillUseState.Requested, Use.State);
        }

        [Test]
        public void OwnSkillUse_Silence_AsksAgain_ThenGivesUp_WithOneInfoLine()
        {
            Use.Choose(IncreaseAgi.Id);
            Use.UseOnUnit(_r.Own, false);
            Assert.AreEqual(1, SkillPackets);
            _r.Run(650);
            Assert.AreEqual(2, SkillPackets, "ReplyWatchMs de silêncio: pede de novo");
            _r.Run(650);
            Assert.AreEqual(3, SkillPackets, "ReplyRetries = 2");
            _info.Clear();
            _r.Run(650);
            Assert.AreEqual(3, SkillPackets, "sem novo pedido");
            Assert.AreEqual(SkillUseState.Idle, Use.State);
            Assert.AreEqual(1, SkillLines(), "uma linha info");
        }

        // ---- combate e andar (S14) ----

        [Test]
        public void OwnSkillUse_SendCancelsCombat()
        {
            _r.Monster(Poring, 151, 200);
            _r.Session.Combat.Attack(Poring, true);
            Assert.AreNotEqual(CombatState.Idle, _r.Session.Combat.State);
            Use.Choose(Bash.Id);
            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(Poring, false));
            Assert.AreEqual(CombatState.Idle, _r.Session.Combat.State);
        }

        [Test]
        public void OwnSkillUse_AttackCancelsArmed()
        {
            _r.Monster(Poring, 151, 200);
            Use.Choose(Heal.Id);
            _r.Session.Combat.Attack(Poring, false);
            Assert.AreEqual(SkillUseState.Idle, Use.State);
        }

        [Test]
        public void OwnSkillUse_WalkCancelsArmed_AndApproaching()
        {
            Use.Choose(FireWall.Id);
            Assert.AreEqual(WalkRequestResult.Sent, _r.Session.Own.RequestWalk(155, 200));
            Assert.AreEqual(SkillUseState.Idle, Use.State);

            _r.Monster(Poring, 160, 200);
            Use.Choose(Bash.Id);
            Use.UseOnUnit(Poring, false);
            Assert.AreEqual(SkillUseState.Approaching, Use.State);
            Assert.AreEqual(WalkRequestResult.Sent, _r.Session.Own.RequestWalk(150, 205));
            Assert.AreEqual(SkillUseState.Idle, Use.State);
        }

        [Test]
        public void OwnSkillUse_WalkLocked_FollowsTheOwnCast()
        {
            Assert.IsFalse(Use.WalkLocked(_r.Now));
            _r.OwnCast(FireBolt, 1500);
            Assert.IsTrue(Use.WalkLocked(_r.Now));
            Assert.IsFalse(Use.WalkLocked(_r.Now + 1600), "o cast terminou");
        }

        // ---- recusa (FR-9) ----

        [Test]
        public void OwnSkillUse_Refused_ShowsTheTableText_OnceInInfo_AndLeavesNothingArmedOrCasting()
        {
            _r.OwnCast(FireBolt, 1500);
            Use.Choose(IncreaseAgi.Id);
            _info.Clear();
            Use.OnRefused(Refused(IncreaseAgi.Id, 1), _r.Now);
            Assert.AreEqual(SkillUseState.Idle, Use.State);
            Assert.IsFalse(_r.Session.Casts.OwnCasting(_r.Now), "cast próprio terminado");
            Assert.AreEqual(1, _info.FindAll(l => l.Contains("Insufficient SP")).Count);
        }

        [Test]
        public void OwnSkillUse_Refused_WithACauseOutsideTheTable_SaysSkillFailed()
        {
            Use.Choose(IncreaseAgi.Id);
            Use.UseOnUnit(_r.Own, false);
            _info.Clear();
            Use.OnRefused(Refused(IncreaseAgi.Id, 99), _r.Now);
            Assert.AreEqual(1, _info.FindAll(l => l.Contains("skill failed (cause 99)")).Count);
            Assert.AreEqual(SkillUseState.Idle, Use.State);
        }

        // ---- skill vinda de item (SPEC-0026 FR-16, PLAN-0026 4.11) ----

        [Test]
        [Ignore("pending T2.5")]
        public void OwnSkillUse_UseFromItem_NotLearned_SendsOnSelf()
        {
            Assert.AreEqual(SkillUseResult.Sent, Use.UseFromItem(_identify.Id, 1));
            Assert.AreEqual(1, Sent.Count);
            Assert.AreEqual(UseOnIdBytes(1, _identify.Id, _r.Own), Sent[0].Bytes);
        }

        [Test]
        [Ignore("pending T2.5")]
        public void OwnSkillUse_UseFromItem_IsNotRequested_NorAskedAgain()
        {
            Use.UseFromItem(_identify.Id, 1);

            Assert.AreEqual(SkillUseState.Idle, Use.State);
            _r.Run(3000);
            Assert.AreEqual(1, SkillPackets);
        }

        [Test]
        [Ignore("pending T2.5")]
        public void OwnSkillUse_UseFromItem_DuringTheAfterCastDelay_IsSent()
        {
            _r.Rig.Client.Deliver(PostDelay(_r.Own, 700));

            Assert.AreEqual(SkillUseResult.Sent, Use.UseFromItem(_identify.Id, 1));
            Assert.AreEqual(1, SkillPackets);
        }

        [Test]
        [Ignore("pending T2.5")]
        public void OwnSkillUse_UseFromItem_CancelsCombat()
        {
            _r.Monster(Poring, 151, 200);
            _r.Session.Combat.Attack(Poring, true);

            Use.UseFromItem(_identify.Id, 1);

            Assert.AreEqual(CombatState.Idle, _r.Session.Combat.State);
        }

        [Test]
        [Ignore("pending T2.5")]
        public void OwnSkillUse_UseFromItem_Locked_SendsNothing()
        {
            _r.Session.Own.SetLock(ActionLock.NpcDialog, true);

            Assert.AreEqual(SkillUseResult.Locked, Use.UseFromItem(_identify.Id, 1));
            Assert.AreEqual(0, SkillPackets);
        }

        [Test]
        [Ignore("pending T2.5")]
        public void OwnSkillUse_UseFromItem_Sitting_SendsNothing()
        {
            _r.Rig.Client.Deliver(Act(_r.Own, 2));

            Assert.AreEqual(SkillUseResult.Sitting, Use.UseFromItem(_identify.Id, 1));
            Assert.AreEqual(0, SkillPackets);
        }

        [Test]
        [Ignore("pending T2.5")]
        public void OwnSkillUse_Identify_Learned_IsNotAskedAgainByTick()
        {
            _r.Dispose();
            _r = new SkillRig(null, _identify);

            Assert.AreEqual(SkillUseResult.Sent, Use.Choose(_identify.Id));
            Assert.AreEqual(SkillUseState.Idle, Use.State);
            _r.Run(3000);

            Assert.AreEqual(1, SkillPackets);
            Assert.AreEqual(UseOnIdBytes(1, _identify.Id, _r.Own), Sent[0].Bytes);
        }
    }
}
