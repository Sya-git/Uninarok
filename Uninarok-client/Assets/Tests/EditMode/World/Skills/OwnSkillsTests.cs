using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Data;
using Uninarok.SkillData;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-1, FR-9 (PLAN-0015 4.2): as skills do personagem próprio. Teste primeiro: ignorados até T2.2.
    public class OwnSkillsTests
    {
        const string Pending = "pending T2.2";

        SkillDatabase _db;
        readonly List<string> _warnings = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _db = Db();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            _warnings.Clear();
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning) _warnings.Add(message);
        }

        OwnSkills Skills(params SkillSpec[] learned)
        {
            var skills = new OwnSkills(_db);
            skills.Replace(List(learned));
            return skills;
        }

        // ---- lista, add, update, level-up, remove (FR-1) ----

        [Test, Ignore(Pending)]
        public void OwnSkills_List_HoldsEachSkillAsTheServerGaveIt()
        {
            var skills = Skills(Bash, IncreaseAgi, FireWall, Sword);
            Assert.AreEqual(4, skills.Count);
            Assert.IsTrue(skills.TryGet(Bash.Id, out var bash));
            Assert.AreEqual((5, 10, 15, 1, 0x01, false), (bash.Id, bash.Level, bash.Sp, bash.Range, bash.Inf, bash.Upgradable));
            Assert.AreEqual(SkillTarget.Unit, bash.Target);
            Assert.IsFalse(bash.IsSupport);
            Assert.IsTrue(skills.TryGet(IncreaseAgi.Id, out var agi));
            Assert.IsTrue(agi.IsSupport);
            Assert.AreEqual(SkillTarget.Ground, skills[2].Target, "o índice segue a ordem da lista");
            Assert.IsTrue(skills.TryGet(Sword.Id, out var sword));
            Assert.AreEqual(SkillTarget.Passive, sword.Target);
            Assert.IsFalse(skills.TryGet(MagnumBreak.Id, out _), "não aprendida");
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_List_UpgradableComesFromTheUpFlag()
        {
            var skills = Skills(new SkillSpec(Bash.Id, Bash.IdName, Bash.Inf, 3, up: true));
            Assert.IsTrue(skills.TryGet(Bash.Id, out var bash));
            Assert.IsTrue(bash.Upgradable);
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_ANewList_ReplacesTheOldOne()
        {
            var skills = Skills(Bash, Endure, Heal);
            skills.Replace(List(FireBolt));
            Assert.AreEqual(1, skills.Count);
            Assert.IsTrue(skills.TryGet(FireBolt.Id, out _));
            Assert.IsFalse(skills.TryGet(Bash.Id, out _));
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_Add_AddsAnUnknownSkill_AndUpdatesAKnownOne()
        {
            var skills = Skills(Bash);
            skills.Upsert(new OwnSkill(Endure.Id, 1, 10, 0, Endure.Inf, false));
            Assert.AreEqual(2, skills.Count);
            skills.Upsert(new OwnSkill(Bash.Id, 4, 18, 1, Bash.Inf, true));
            Assert.AreEqual(2, skills.Count, "o mesmo id é atualizado no lugar");
            Assert.IsTrue(skills.TryGet(Bash.Id, out var bash));
            Assert.AreEqual((4, 18, true), (bash.Level, bash.Sp, bash.Upgradable));
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_LevelUp_ChangesLevelSpRangeAndFlag_KeepsInf()
        {
            var skills = Skills(FireBolt);
            skills.SetLevel(LevelUp(FireBolt.Id, 7, 21, 10, true));
            Assert.IsTrue(skills.TryGet(FireBolt.Id, out var s));
            Assert.AreEqual((7, 21, 10, true, FireBolt.Inf), (s.Level, s.Sp, s.Range, s.Upgradable, s.Inf));
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_LevelUp_OfAnUnknownSkill_AddsIt()
        {
            var skills = Skills(Bash);
            skills.SetLevel(LevelUp(FireBolt.Id, 1, 12, 9, true));
            Assert.AreEqual(2, skills.Count);
            Assert.IsTrue(skills.TryGet(FireBolt.Id, out var s));
            Assert.AreEqual(1, s.Level);
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_Remove_DropsTheSkill_AndIgnoresAnUnknownId()
        {
            var skills = Skills(Bash, Endure);
            skills.Remove(Bash.Id);
            Assert.AreEqual(1, skills.Count);
            Assert.IsFalse(skills.TryGet(Bash.Id, out _));
            Assert.IsTrue(skills.TryGet(Endure.Id, out _));
            skills.Remove(9999);
            Assert.AreEqual(1, skills.Count);
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_Version_ChangesWithTheList_NotWithDelays()
        {
            var skills = new OwnSkills(_db);
            int v = skills.Version;
            skills.Replace(List(Bash));
            Assert.AreNotEqual(v, skills.Version);
            v = skills.Version;
            skills.Upsert(new OwnSkill(Endure.Id, 1, 10, 0, Endure.Inf, false));
            Assert.AreNotEqual(v, skills.Version);
            v = skills.Version;
            skills.SetLevel(LevelUp(Endure.Id, 2, 10, 0, false));
            Assert.AreNotEqual(v, skills.Version);
            v = skills.Version;
            skills.Remove(Endure.Id);
            Assert.AreNotEqual(v, skills.Version);
            v = skills.Version;
            skills.SetDelay(5000);
            skills.SetCooldown(Bash.Id, 4000);
            Assert.AreEqual(v, skills.Version, "delays não mudam a lista");
        }

        // ---- delays (FR-9) ----

        [Test, Ignore(Pending)]
        public void OwnSkills_Delay_IsSetAndCleared()
        {
            var skills = Skills(Bash);
            Assert.AreEqual(0u, skills.DelayUntil);
            skills.SetDelay(5700);
            Assert.AreEqual(5700u, skills.DelayUntil);
            skills.SetDelay(0);
            Assert.AreEqual(0u, skills.DelayUntil);
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_Cooldown_IsPerSkill()
        {
            var skills = Skills(Bash, Endure);
            skills.SetCooldown(Bash.Id, 4200);
            Assert.IsTrue(skills.TryGetCooldown(Bash.Id, out uint until));
            Assert.AreEqual(4200u, until);
            Assert.IsFalse(skills.TryGetCooldown(Endure.Id, out _));
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_Delay46_OfTheOwnCharacter_SetsNowPlusLeft_AndZeroClears()
        {
            using var rig = new SkillRig(null, Bash);
            rig.Rig.Client.Deliver(PostDelay(rig.Own, 700));
            Assert.AreEqual(rig.Now + 700, rig.Session.Skills.DelayUntil);
            rig.Rig.Client.Deliver(PostDelay(rig.Own, 0));
            Assert.AreEqual(0u, rig.Session.Skills.DelayUntil);
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_Delay46_OfAnotherUnit_IsIgnored()
        {
            using var rig = new SkillRig(null, Bash);
            rig.Rig.Client.Deliver(PostDelay(rig.Own + 1, 700));
            Assert.AreEqual(0u, rig.Session.Skills.DelayUntil);
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_Cooldown_PacketSetsNowPlusDelay()
        {
            using var rig = new SkillRig(null, Bash);
            rig.Rig.Client.Deliver(Cooldown(Bash.Id, 3000));
            Assert.IsTrue(rig.Session.Skills.TryGetCooldown(Bash.Id, out uint until));
            Assert.AreEqual(rig.Now + 3000, until);
        }

        // ---- sessão: entre mapas, reset (S1) ----

        [Test, Ignore(Pending)]
        public void OwnSkills_AreKeptAcrossMaps_AndAWarpOnTheSameMapServer()
        {
            using var rig = new SkillRig(null, Bash, Endure);
            rig.Rig.Client.Deliver(new Uninarok.Networking.Packets.In.Map.MAP_CHANGE(new byte[20]));
            rig.Session.BeginMap(rig.Rig.Grid);
            rig.Rig.Flow.MapLoaded();
            Assert.AreEqual(2, rig.Session.Skills.Count, "o servidor não reenvia 0x010F no warp");
            rig.Session.EndMap();
            Assert.AreEqual(2, rig.Session.Skills.Count);
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_AnotherCharacter_StartsOver()
        {
            using var rig = new SkillRig(null, Bash, Endure);
            rig.Rig.Client.RaiseDisconnected(new Uninarok.Networking.Core.Transport.CloseInfo(Uninarok.Networking.Core.Transport.CloseReason.RemoteClosed, "gone"), Uninarok.Networking.Core.Transport.ConnectionRole.Map);
            rig.Rig.Flow.Reset();
            rig.Rig.ToInGame(OwnCharacterTests.Character(c => { c.Class = 4; return c; }));
            Assert.AreEqual(0, rig.Session.Skills.Count);
            Assert.AreEqual(0u, rig.Session.Skills.DelayUntil);
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_Reset_EmptiesListDelayAndCooldowns()
        {
            var skills = Skills(Bash, Endure);
            skills.SetDelay(900);
            skills.SetCooldown(Bash.Id, 800);
            skills.Reset();
            Assert.AreEqual(0, skills.Count);
            Assert.AreEqual(0u, skills.DelayUntil);
            Assert.IsFalse(skills.TryGetCooldown(Bash.Id, out _));
        }

        // ---- catálogo: id ausente (FR-1) e Free Cast ----

        [Test, Ignore(Pending)]
        public void OwnSkills_UnknownId_IsHeldById_WithOneWarningPerId()
        {
            var unknown = new SkillSpec(9999, "", 0x01, 3);
            var skills = new OwnSkills(_db);
            skills.Replace(List(unknown, Bash));
            Assert.IsTrue(skills.TryGet(9999, out var s));
            Assert.AreEqual(3, s.Level);
            int first = _warnings.FindAll(w => w.Contains("9999")).Count;
            Assert.AreEqual(1, first, "um aviso para o id fora do catálogo");
            skills.Replace(List(unknown));
            skills.Upsert(new OwnSkill(9999, 4, 5, 1, 0x01, false));
            Assert.AreEqual(1, _warnings.FindAll(w => w.Contains("9999")).Count, "nunca de novo para o mesmo id");
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_HasFreeCast_WhenSaFreecastIsLearned()
        {
            Assert.IsFalse(Skills(Bash).HasFreeCast);
            var skills = Skills(Bash, FreeCast);
            Assert.IsTrue(skills.HasFreeCast);
            skills.Remove(FreeCast.Id);
            Assert.IsFalse(skills.HasFreeCast);
        }

        [Test, Ignore(Pending)]
        public void OwnSkills_WithoutACatalog_HasNoFreeCast_AndNoWarning()
        {
            var skills = new OwnSkills(null);
            skills.Replace(List(FreeCast, new SkillSpec(9999, "", 0, 1)));
            Assert.AreEqual(2, skills.Count);
            Assert.IsFalse(skills.HasFreeCast);
            Assert.AreEqual(0, _warnings.Count);
        }
    }
}
