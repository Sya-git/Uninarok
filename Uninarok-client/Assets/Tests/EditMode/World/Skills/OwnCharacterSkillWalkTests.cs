using NUnit.Framework;
using Uninarok.Networking.Packets;
using Uninarok.SkillData;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-7 (PLAN-0015 4.3, S14): sem andar durante o cast próprio, salvo Free Cast. Teste primeiro: ignorados até T3.1.
    public class OwnCharacterSkillWalkTests
    {
        const string Pending = "pending T3.1";

        SkillRig _r;

        [TearDown]
        public void TearDown() => _r?.Dispose();

        SkillRig Start(params SkillSpec[] learned) => _r = new SkillRig(null, learned);

        OwnCharacter Own => _r.Session.Own;

        [Test, Ignore(Pending)]
        public void OwnCharacter_RequestWalk_CastingLocked_SendsNothing()
        {
            Start(FireBolt);
            _r.OwnCast(FireBolt, 1500);
            Assert.AreEqual(WalkRequestResult.Casting, Own.RequestWalk(155, 200));
            Assert.AreEqual(0, _r.Rig.Client.Sent.Count, "durante o Fire Bolt o clique no chão não envia nada");
        }

        [Test, Ignore(Pending)]
        public void OwnCharacter_RequestWalk_CastingLocked_DoesNotCancelTheAttack()
        {
            Start(FireBolt);
            _r.Monster(MonsterA, 151, 200);
            _r.Session.Combat.Attack(MonsterA, true);
            _r.Rig.Client.ClearRecords();
            _r.OwnCast(FireBolt, 1500);
            Assert.AreEqual(WalkRequestResult.Casting, Own.RequestWalk(155, 200));
            Assert.AreEqual(0, _r.Rig.Client.Sent.Count, "nem o STOP_ATTACK");
            Assert.AreNotEqual(CombatState.Idle, _r.Session.Combat.State);
        }

        [Test, Ignore(Pending)]
        public void OwnCharacter_WalkFor_CastingLocked_SendsNothing()
        {
            Start(FireBolt);
            _r.OwnCast(FireBolt, 1500);
            Assert.AreEqual(WalkRequestResult.Casting, Own.WalkFor(155, 200));
            Assert.AreEqual(0, _r.Rig.Client.Sent.Count);
        }

        [Test, Ignore(Pending)]
        public void OwnCharacter_RequestWalk_CastingLocked_DoesNotCancelArmedSkill()
        {
            Start(FireBolt, FireWall);
            _r.OwnCast(FireBolt, 1500);
            _r.Session.SkillUse.Choose(FireWall.Id);
            Assert.AreEqual(WalkRequestResult.Casting, Own.RequestWalk(155, 200));
            Assert.AreEqual(SkillUseState.Armed, _r.Session.SkillUse.State);
        }

        [Test, Ignore(Pending)]
        public void OwnCharacter_RequestWalk_CastingLocked_EndsWithTheCast()
        {
            Start(FireBolt);
            _r.OwnCast(FireBolt, 1000);
            _r.Run(1100);
            Assert.AreEqual(WalkRequestResult.Sent, Own.RequestWalk(155, 200));
            Assert.AreEqual(1, _r.Count(PacketIds.REQUEST_MOVE));
        }

        [Test, Ignore(Pending)]
        public void OwnCharacter_RequestWalk_FreeCast_Sends()
        {
            Start(FireBolt, FreeCast);
            _r.OwnCast(FireBolt, 1500);
            Assert.AreEqual(WalkRequestResult.Sent, Own.RequestWalk(155, 200), "com Free Cast aprendida envia um andar");
            Assert.AreEqual(1, _r.Count(PacketIds.REQUEST_MOVE));
        }

        [Test, Ignore(Pending)]
        public void OwnCharacter_RequestWalk_FreeCast_CatalogFlagOfTheSkillAllowsItWithoutFreeCast()
        {
            Start(FreeCastFlagged);
            _r.OwnCast(FreeCastFlagged, 1500);
            Assert.AreEqual(WalkRequestResult.Sent, Own.RequestWalk(155, 200));
        }

        [Test, Ignore(Pending)]
        public void OwnCharacter_RequestWalk_FreeCast_GuildSkillsIgnoreIt()
        {
            Start(GuildSkill, FreeCast);
            _r.OwnCast(GuildSkill, 1500);
            Assert.AreEqual(WalkRequestResult.Casting, Own.RequestWalk(155, 200));
            Assert.AreEqual(0, _r.Rig.Client.Sent.Count);
        }
    }
}
