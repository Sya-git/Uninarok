using NUnit.Framework;
using Uninarok.SkillData;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-2, FR-4, FR-7 (PLAN-0015 4.3, S3, S14, D12): regras puras. Teste primeiro: ignorados até T2.2.
    public class SkillRulesTests
    {
        const string Pending = "pending T2.2";

        static OwnSkill Of(in SkillSpec s) => new OwnSkill(s.Id, s.Level, s.Sp, s.Range, s.Inf, s.Up);

        // ---- tabela de inf (S3) ----

        [TestCase(0x00, SkillTarget.Passive)]
        [TestCase(0x01, SkillTarget.Unit)]
        [TestCase(0x02, SkillTarget.Ground)]
        [TestCase(0x04, SkillTarget.Self)]
        [TestCase(0x10, SkillTarget.Unit)]
        [TestCase(0x22, SkillTarget.Ground)]
        [Ignore(Pending)]
        public void SkillRules_TargetOf_ReadsTheInfBits(int inf, SkillTarget expected) =>
            Assert.AreEqual(expected, SkillRules.TargetOf(inf));

        [Test, Ignore(Pending)]
        public void SkillRules_SupportAndTrapBits()
        {
            Assert.IsTrue(SkillRules.IsSupport(0x10));
            Assert.IsFalse(SkillRules.IsSupport(0x01));
            Assert.IsTrue(SkillRules.IsTrap(0x22));
            Assert.IsFalse(SkillRules.IsTrap(0x02));
        }

        // ---- ofensiva, suporte e Shift (FR-2) ----

        [Test, Ignore(Pending)]
        public void SkillRules_Allows_Offensive_AliveMonsterOnly()
        {
            var bash = Of(Bash);
            Assert.IsTrue(SkillRules.Allows(bash, EntityKind.Monster, EntityState.Standing, false, false));
            Assert.IsTrue(SkillRules.Allows(bash, EntityKind.Monster, EntityState.Standing, false, true), "Shift não muda a ofensiva");
            Assert.IsFalse(SkillRules.Allows(bash, EntityKind.Monster, EntityState.Dead, false, false));
            Assert.IsFalse(SkillRules.Allows(bash, EntityKind.Player, EntityState.Standing, false, false));
            Assert.IsFalse(SkillRules.Allows(bash, EntityKind.Player, EntityState.Standing, true, false), "nem o próprio");
        }

        [Test, Ignore(Pending)]
        public void SkillRules_Allows_Support_OwnAndLivingPlayers_MonsterOnlyWithShift()
        {
            var agi = Of(IncreaseAgi);
            Assert.IsTrue(SkillRules.Allows(agi, EntityKind.Player, EntityState.Standing, true, false), "o próprio");
            Assert.IsTrue(SkillRules.Allows(agi, EntityKind.Player, EntityState.Standing, false, false), "outro jogador");
            Assert.IsTrue(SkillRules.Allows(agi, EntityKind.Player, EntityState.Sitting, false, false), "sentado vive");
            Assert.IsFalse(SkillRules.Allows(agi, EntityKind.Player, EntityState.Dead, false, false));
            Assert.IsFalse(SkillRules.Allows(agi, EntityKind.Monster, EntityState.Standing, false, false), "monstro sem Shift");
            Assert.IsTrue(SkillRules.Allows(agi, EntityKind.Monster, EntityState.Standing, false, true), "monstro com Shift");
            Assert.IsFalse(SkillRules.Allows(agi, EntityKind.Npc, EntityState.Standing, false, true));
        }

        // ---- Free Cast e guild (FR-7, S14) ----

        [Test, Ignore(Pending)]
        public void SkillRules_WalkLocked_OnlyWhileCasting()
        {
            Assert.IsFalse(SkillRules.WalkLocked(false, false, SkillFlags.None));
            Assert.IsTrue(SkillRules.WalkLocked(true, false, SkillFlags.None));
        }

        [Test, Ignore(Pending)]
        public void SkillRules_WalkLocked_FreeCastLearned_Unlocks()
        {
            Assert.IsFalse(SkillRules.WalkLocked(true, true, SkillFlags.None));
        }

        [Test, Ignore(Pending)]
        public void SkillRules_WalkLocked_CatalogFreeCastFlags_Unlock_WithoutFreeCast()
        {
            Assert.IsFalse(SkillRules.WalkLocked(true, false, SkillFlags.FreeCastNormal));
            Assert.IsFalse(SkillRules.WalkLocked(true, false, SkillFlags.FreeCastReduced));
        }

        [Test, Ignore(Pending)]
        public void SkillRules_WalkLocked_GuildSkillsIgnoreFreeCast()
        {
            Assert.IsTrue(SkillRules.WalkLocked(true, true, SkillFlags.Guild));
            Assert.IsTrue(SkillRules.WalkLocked(true, false, SkillFlags.Guild));
        }

        // ---- movimento do lançador (FR-4) ----

        [Test, Ignore(Pending)]
        public void SkillRules_CasterKindOf_DoramJobs_Monsters_AndTheRest()
        {
            Assert.AreEqual(CasterKind.Doram, SkillRules.CasterKindOf(EntityKind.Player, 4218), "Summoner");
            Assert.AreEqual(CasterKind.Doram, SkillRules.CasterKindOf(EntityKind.Player, 4220), "Baby Summoner");
            Assert.AreEqual(CasterKind.Player, SkillRules.CasterKindOf(EntityKind.Player, 7));
            Assert.AreEqual(CasterKind.Monster, SkillRules.CasterKindOf(EntityKind.Monster, 1002));
        }

        [Test, Ignore(Pending)]
        public void SkillRules_UseHoldMs_IsTheLongerOfAttackMtAndTheMinimum()
        {
            Assert.AreEqual(400, SkillRules.UseHoldMs(200, 400));
            Assert.AreEqual(912, SkillRules.UseHoldMs(912, 400));
            Assert.AreEqual(400, SkillRules.UseHoldMs(0, 400));
        }
    }
}
