using NUnit.Framework;
using Uninarok.Networking.Packets;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0028 FR-8 (plano §4.3, §6): personagem travado não anda, não ataca, não pega item e não usa skill, e nada é enviado.
    // O próprio entra em (150, 200); o relógio anda em passos de 50 ms.
    public class ActionLockTests
    {
        const uint Item = 9001;
        const int Near = 151, Far = 165;

        SkillRig _r;

        [SetUp]
        public void SetUp() => _r = new SkillRig(null, Bash, FireWall, Endure);

        [TearDown]
        public void TearDown() => _r.Dispose();

        OwnCharacter Own => _r.Session.Own;
        OwnCombat Combat => _r.Session.Combat;
        OwnSkillUse Skills => _r.Session.SkillUse;
        int SentCount => _r.Rig.Client.Sent.Count;

        void Lock(bool on = true) => Own.SetLock(ActionLock.NpcDialog, on);

        void GroundItem(int x) => _r.Rig.Model.AddItem(Item, 501, true, x, 200, 6, 6, 1);

        /// <summary>O relógio, o modelo, o combate e o uso de skills.</summary>
        void Run(int ms)
        {
            for (int t = 0; t < ms; t += 50)
            {
                _r.Rig.Local.AdvanceMs(50);
                _r.Rig.Model.Advance(_r.Now);
                Combat.Tick(_r.Now);
                Skills.Tick(_r.Now);
            }
        }

        // ---- andar ----

        [Test]
        public void ActionLock_Walk_Locked_SendsNothing()
        {
            Lock();
            Assert.IsTrue(Own.Locked);
            Assert.AreEqual(WalkRequestResult.Locked, Own.CheckWalk(155, 200));
            Assert.AreEqual(WalkRequestResult.Locked, Own.RequestWalk(155, 200));
            Assert.AreEqual(WalkRequestResult.Locked, Own.WalkFor(155, 200), "a aproximação também");
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ActionLock_Walk_Unlocked_SendsAgain()
        {
            Lock();
            Lock(false);
            Assert.IsFalse(Own.Locked);
            Assert.AreEqual(WalkRequestResult.Sent, Own.RequestWalk(155, 200));
            Assert.AreEqual(1, _r.Count(PacketIds.REQUEST_MOVE));
        }

        [Test]
        public void ActionLock_Flags_LockedWhileAnyIsOn()
        {
            Assert.IsFalse(Own.Locked);
            Lock();
            Own.SetLock(ActionLock.ChatRoom, true);
            Lock(false);
            Assert.IsTrue(Own.Locked, "a sala de chat ainda trava");
            Lock(false);
            Assert.IsTrue(Own.Locked, "soltar de novo o que não está ligado não destrava");
            Own.SetLock(ActionLock.ChatRoom, false);
            Assert.IsFalse(Own.Locked);
        }

        // ---- atacar e pegar ----

        [Test]
        public void ActionLock_Attack_Locked_SendsNothing()
        {
            _r.Monster(MonsterA, Near, 200);
            _r.Monster(MonsterA + 1, Far, 200);
            Lock();
            Assert.AreEqual(AttackResult.Locked, Combat.Attack(MonsterA, false), "ao alcance");
            Assert.AreEqual(AttackResult.Locked, Combat.Attack(MonsterA + 1, true), "fora do alcance");
            Assert.AreEqual(CombatState.Idle, Combat.State);
            Run(1000);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ActionLock_Attack_Unlocked_SendsAgain()
        {
            _r.Monster(MonsterA, Near, 200);
            Lock();
            Lock(false);
            Assert.AreEqual(AttackResult.Sent, Combat.Attack(MonsterA, false));
            Assert.AreEqual(1, _r.Count(PacketIds.REQUEST_ACT));
        }

        [TestCase(Near, TestName = "ActionLock_PickUp_Locked_SendsNothing_InReach")]
        [TestCase(160, TestName = "ActionLock_PickUp_Locked_SendsNothing_FarItem")]
        public void ActionLock_PickUp_Locked_SendsNothing(int x)
        {
            GroundItem(x);
            Lock();
            Assert.IsFalse(Combat.PickUp(Item));
            Assert.AreEqual(CombatState.Idle, Combat.State);
            Run(1000);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ActionLock_PickUp_Unlocked_SendsAgain()
        {
            GroundItem(Near);
            Lock();
            Lock(false);
            Assert.IsTrue(Combat.PickUp(Item));
            Assert.AreEqual(1, _r.Count(PacketIds.PICKUP_ITEM));
        }

        // ---- skill ----

        [Test]
        public void ActionLock_Skill_Locked_SendsNothing()
        {
            _r.Monster(MonsterA, Near, 200);
            Lock();
            Assert.AreEqual(SkillUseResult.Locked, Skills.Choose(Endure.Id), "em si mesmo");
            Assert.AreEqual(SkillUseResult.Locked, Skills.Choose(Bash.Id), "em unidade: nem arma");
            Assert.AreEqual(SkillUseResult.Locked, Skills.Choose(FireWall.Id), "no chão: nem arma");
            Assert.AreEqual(SkillUseState.Idle, Skills.State);
            Assert.AreNotEqual(SkillUseResult.Sent, Skills.UseOnUnit(MonsterA, false));
            Assert.AreNotEqual(SkillUseResult.Sent, Skills.UseOnCell(155, 200));
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ActionLock_Skill_Unlocked_SendsAgain()
        {
            Lock();
            Lock(false);
            Assert.AreEqual(SkillUseResult.Sent, Skills.Choose(Endure.Id));
            Assert.AreEqual(1, _r.Count(PacketIds.USE_SKILL_TO_ID));
        }

        // ---- a passagem de livre para travado ----

        [Test]
        public void ActionLock_Locking_StopsTheRequestedAttackOnce()
        {
            _r.Monster(MonsterA, Near, 200);
            Combat.Attack(MonsterA, true);
            _r.Rig.Client.ClearRecords();
            Lock();
            Assert.AreEqual(1, SentCount);
            Assert.AreEqual(1, _r.Count(PacketIds.STOP_ATTACK));
            Assert.AreEqual(CombatState.Idle, Combat.State);

            Own.SetLock(ActionLock.ChatRoom, true);
            Lock();
            Run(5000);
            Assert.AreEqual(1, SentCount, "já travado: nada mais");
        }

        [Test]
        public void ActionLock_Locking_WithoutAttackRequest_SendsNoStop()
        {
            Lock();
            Assert.AreEqual(0, SentCount, "parado");
            Lock(false);

            _r.Monster(MonsterA, Far, 200);
            Assert.AreEqual(AttackResult.Approaching, Combat.Attack(MonsterA, true));
            _r.Rig.Client.ClearRecords();
            Lock();
            Assert.AreEqual(CombatState.Idle, Combat.State, "a aproximação é cancelada");
            Run(1000);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ActionLock_Locking_CancelsTheFetch()
        {
            GroundItem(160);
            Assert.IsTrue(Combat.PickUp(Item));
            _r.Rig.Client.ClearRecords();
            Lock();
            Assert.AreEqual(CombatState.Idle, Combat.State);
            Run(1000);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ActionLock_Locking_CancelsTheArmedSkill()
        {
            Assert.AreEqual(SkillUseResult.Armed, Skills.Choose(FireWall.Id));
            Lock();
            Assert.AreEqual(SkillUseState.Idle, Skills.State);
            Assert.AreEqual(0, SentCount);
        }

        // ---- loja (SPEC-0029 FR-10) ----

        [Test]
        public void ActionLock_Shop_Locked_SendsNothing()
        {
            _r.Monster(MonsterA, Near, 200);
            GroundItem(Near);
            Own.SetLock(ActionLock.Shop, true);
            Assert.IsTrue(Own.Locked);
            Assert.AreEqual(WalkRequestResult.Locked, Own.RequestWalk(155, 200), "andar");
            Assert.AreEqual(AttackResult.Locked, Combat.Attack(MonsterA, false), "atacar");
            Assert.IsFalse(Combat.PickUp(Item), "pegar");
            Assert.AreEqual(SkillUseResult.Locked, Skills.Choose(Endure.Id), "skill");
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ActionLock_Shop_Off_Unlocks()
        {
            Own.SetLock(ActionLock.Shop, true);
            Own.SetLock(ActionLock.Shop, false);
            Assert.IsFalse(Own.Locked);
            Assert.AreEqual(WalkRequestResult.Sent, Own.RequestWalk(155, 200));
        }

        [TestCase(Near, SkillUseState.Requested, TestName = "ActionLock_Locking_CancelsTheSkill_Requested")]
        [TestCase(Far, SkillUseState.Approaching, TestName = "ActionLock_Locking_CancelsTheSkill_Approaching")]
        public void ActionLock_Locking_CancelsTheSkill(int x, SkillUseState state)
        {
            _r.Monster(MonsterA, x, 200);
            Skills.Choose(Bash.Id);
            Skills.UseOnUnit(MonsterA, false);
            Assert.AreEqual(state, Skills.State);
            _r.Rig.Client.ClearRecords();
            Lock();
            Assert.AreEqual(SkillUseState.Idle, Skills.State);
            Run(3000);
            Assert.AreEqual(0, SentCount, "nem repetição nem aproximação");
        }
    }
}
