using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Packets;
using Uninarok.SkillData;
using Uninarok.World.Dev;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-3 (PLAN-0015 4.10, D18, D19): as linhas, os botões e o comando da janela dev de skills, sem cena. Escritos antes
    // da implementação (T6.1);.
    internal static class SkillDevKit
    {
        public static readonly SkillSpec BashUp = new SkillSpec(5, "SM_BASH", 0x01, 10, sp: 15, range: 1, up: true);
        public static readonly SkillSpec MagnumLearned = new SkillSpec(7, "SM_MAGNUM", 0x04, 10, sp: 30, range: 0);
        public static readonly SkillSpec MegaHeal = new SkillSpec(999, "ML_HEAL", 0x10, 5, sp: 30, range: 9);

        const int Novice = 0, Swordsman = 1;
        public const int NoviceJob = Novice, SwordsmanJob = Swordsman;

        static T Make<T>(Action<T> fill) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill(a);
            return a;
        }

        static SkillRecord Rec(int id, string idName, string name) =>
            new SkillRecord { Id = id, IdName = idName, Names = new[] { name, "", "", "" } };

        /// <summary>Novice (sem pai) com NV_BASIC; Swordsman (pai Novice) com Bash, Endure e Magnum Break; Heal duas vezes (ambíguo).</summary>
        public static SkillDatabase JobDb() =>
            SkillDatabase.Create(
                Make<SkillCatalogAsset>(c =>
                {
                    c.Skills = new[]
                    {
                        Rec(1, "NV_BASIC", "Basic Skill"), Rec(5, "SM_BASH", "Bash"), Rec(8, "SM_ENDURE", "Endure"),
                        Rec(7, "SM_MAGNUM", "Magnum Break"), Rec(28, "AL_HEAL", "Heal"), Rec(999, "ML_HEAL", "Mega Heal"),
                    };
                    c.SkillIdsByJob = new[] { 1, 5, 8, 7 };
                    c.Jobs = new[]
                    {
                        new JobRecord { Job = Novice, Name = "Novice", Parent = -1, FirstSkill = 0, SkillCount = 1 },
                        new JobRecord { Job = Swordsman, Name = "Swordsman", Parent = Novice, FirstSkill = 1, SkillCount = 3 },
                    };
                }),
                Make<SkillMotionAsset>(m => { m.Rows = new SkillMotionRow[0]; m.Defaults = new SkillMotion[3]; }),
                Make<EffectTableAsset>(e => { e.Entries = new EffectEntry[0]; e.Parts = new EffectPart[0]; e.Names = new EffectNameId[0]; }),
                Make<SkillEffectAsset>(s =>
                {
                    s.Rows = new SkillEffectRow[0]; s.Refs = new SkillEffectRef[0]; s.GroundUnits = new GroundUnitEffect[0];
                    s.CastAuraByElement = new int[10]; s.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
                }),
                Make<SkillMessageAsset>(g => g.Messages = new SkillMessage[0]),
                Make<SkillConstantsAsset>(k => k.Constants = new SkillConstant[0]));

        public static SkillDevRow Row(in OwnSkill s) =>
            new SkillDevRow { SkillId = s.Id, Learned = s.Level, Sp = s.Sp, Range = s.Range, Target = s.Target, CanLearn = s.Upgradable };
    }

    public class SkillDevRowsTests
    {
        SkillRig _r;
        SkillDatabase _db;

        [SetUp]
        public void SetUp()
        {
            _r = new SkillRig(null, SkillDevKit.BashUp, Endure);
            _db = SkillDevKit.JobDb();
        }

        [TearDown]
        public void TearDown() => _r.Dispose();

        static SkillDevRow Find(SkillDevRow[] rows, int count, int id)
        {
            for (int i = 0; i < count; i++)
                if (rows[i].SkillId == id) return rows[i];
            Assert.Fail("sem linha para a skill " + id);
            return default;
        }

        [Test]
        public void SkillDevRows_JobAndParents_ListsEverySkillOnce()
        {
            var rows = new SkillDevRow[16];
            int n = SkillDevRows.Build(_db, SkillDevKit.SwordsmanJob, _r.Session.Skills, rows);
            Assert.AreEqual(4, n, "Bash, Endure, Magnum Break e Basic Skill do pai Novice");
            var ids = new HashSet<int>();
            for (int i = 0; i < n; i++) ids.Add(rows[i].SkillId);
            CollectionAssert.AreEquivalent(new[] { 1, 5, 7, 8 }, ids);
        }

        [Test]
        public void SkillDevRows_NovicePlain_ListsOnlyItsOwn()
        {
            var rows = new SkillDevRow[16];
            Assert.AreEqual(1, SkillDevRows.Build(_db, SkillDevKit.NoviceJob, _r.Session.Skills, rows));
            Assert.AreEqual(1, rows[0].SkillId);
        }

        [Test]
        public void SkillDevRows_NotLearned_IsLevelZero_AndCannotLearn()
        {
            var rows = new SkillDevRow[16];
            int n = SkillDevRows.Build(_db, SkillDevKit.SwordsmanJob, _r.Session.Skills, rows);
            var magnum = Find(rows, n, 7);
            Assert.AreEqual(0, magnum.Learned);
            Assert.IsFalse(magnum.CanLearn, "o servidor não deu esta skill: não há como subi-la");
            Assert.AreEqual(0, Find(rows, n, 1).Learned);
        }

        [Test]
        public void SkillDevRows_Learned_CarriesTheServersValues_AndCanLearnFollowsUpgradable()
        {
            var rows = new SkillDevRow[16];
            int n = SkillDevRows.Build(_db, SkillDevKit.SwordsmanJob, _r.Session.Skills, rows);
            var bash = Find(rows, n, 5);
            Assert.AreEqual(10, bash.Learned);
            Assert.AreEqual(15, bash.Sp);
            Assert.AreEqual(1, bash.Range);
            Assert.AreEqual(SkillTarget.Unit, bash.Target);
            Assert.IsTrue(bash.CanLearn, "a skill com o byte upgradable");
            var endure = Find(rows, n, 8);
            Assert.AreEqual(SkillTarget.Self, endure.Target);
            Assert.IsFalse(endure.CanLearn);
        }

        [Test]
        public void SkillDevRows_ArrayTooSmall_ClipsToItsLength()
        {
            var rows = new SkillDevRow[2];
            Assert.AreEqual(2, SkillDevRows.Build(_db, SkillDevKit.SwordsmanJob, _r.Session.Skills, rows));
        }

        [Test]
        public void SkillDevRows_UnknownJob_ListsNothing()
        {
            Assert.AreEqual(0, SkillDevRows.Build(_db, 4999, _r.Session.Skills, new SkillDevRow[16]));
        }

        [Test]
        public void SkillDevRows_ServerAddsSkill_RowsFollowTheOwnList()
        {
            var rows = new SkillDevRow[16];
            int version = _r.Session.Skills.Version;
            _r.Rig.Client.Deliver(Add(SkillDevKit.MagnumLearned));
            Assert.AreNotEqual(version, _r.Session.Skills.Version, "a janela reconstrói quando a versão muda");
            int n = SkillDevRows.Build(_db, SkillDevKit.SwordsmanJob, _r.Session.Skills, rows);
            Assert.AreEqual(10, Find(rows, n, 7).Learned);
        }

        // Catálogo real (SPEC-0014): ignorado, com mensagem, sem os assets.
        [Test, Category("NeedsData")]
        public void SkillDevRows_RealCatalog_Swordsman_ListsBash()
        {
            var db = LoadRealCatalog();
            var rows = new SkillDevRow[128];
            int n = SkillDevRows.Build(db, 1, _r.Session.Skills, rows);
            Assert.Greater(n, 0, "o job 1 (Swordsman) tem skills no catálogo");
            Assert.AreEqual(10, Find(rows, n, 5).Learned, "Bash aprendida no nível 10");
        }

        static SkillDatabase LoadRealCatalog()
        {
            T Load<T>(string path) where T : ScriptableObject
            {
                var a = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (a == null) Assert.Ignore("NeedsData: sem " + path);
                return a;
            }
            return SkillDatabase.Create(
                Load<SkillCatalogAsset>(SkillDataKeys.Catalog), Load<SkillMotionAsset>(SkillDataKeys.Motions),
                Load<EffectTableAsset>(SkillDataKeys.Effects), Load<SkillEffectAsset>(SkillDataKeys.SkillEffects),
                Load<SkillMessageAsset>(SkillDataKeys.Messages), Load<SkillConstantsAsset>(SkillDataKeys.Constants));
        }
    }

    public class SkillDevWindowTests
    {
        SkillRig _r;
        SkillDevActions _actions;

        [SetUp]
        public void SetUp()
        {
            _r = new SkillRig(null, SkillDevKit.BashUp, Endure);
            var session = _r.Session;
            _actions = new SkillDevActions(session.SkillUse, session.Own.Command);
        }

        [TearDown]
        public void TearDown() => _r.Dispose();

        SkillDevRow RowOf(int id)
        {
            Assert.IsTrue(_r.Session.Skills.TryGet(id, out var s));
            return SkillDevKit.Row(s);
        }

        List<Uninarok.Networking.Tests.FakeNetworkClient.SentPacket> Sent => _r.Rig.Client.Sent;

        [Test]
        public void SkillDevWindow_Learn_SendsSkpointThenUpgrade()
        {
            Assert.IsTrue(_actions.Learn(RowOf(5)));
            Assert.AreEqual(2, Sent.Count);
            Assert.AreEqual(PacketIds.GLOBAL_CHAT, Sent[0].Id, "o comando de GM primeiro");
            StringAssert.Contains("@skpoint 1", Encoding.ASCII.GetString(Sent[0].Bytes));
            Assert.AreEqual(PacketIds.UPGRADE_SKILL, Sent[1].Id, "depois o pedido do servidor");
            Assert.AreEqual(Hex("1201" + Le16(5)), Sent[1].Bytes);
        }

        [Test]
        public void SkillDevWindow_Learn_WithoutUpgradable_SendsNothing()
        {
            Assert.IsFalse(_actions.Learn(RowOf(8)));
            Assert.AreEqual(0, Sent.Count);
        }

        [Test]
        public void OwnSkillUse_Learn_SendsOnlyForAnUpgradableSkill()
        {
            Assert.IsFalse(_r.Session.SkillUse.Learn(8), "não pode subir");
            Assert.IsFalse(_r.Session.SkillUse.Learn(9999), "não está na lista");
            Assert.AreEqual(0, Sent.Count);
            Assert.IsTrue(_r.Session.SkillUse.Learn(5));
            Assert.AreEqual(Hex("1201" + Le16(5)), Sent[0].Bytes);
        }

        [Test]
        public void SkillDevWindow_Use_CallsChoose()
        {
            Assert.AreEqual(SkillUseResult.Armed, _actions.Use(RowOf(5), 3));
            Assert.AreEqual(5, _r.Session.SkillUse.ArmedSkill);
            Assert.AreEqual(3, _r.Session.SkillUse.ArmedLevel, "qualquer nível aprendido, não só o maior");
        }

        [Test]
        public void SkillDevWindow_Use_LevelZeroIsTheLearned_AboveIsRefused_SelfSendsAtOnce()
        {
            Assert.AreEqual(SkillUseResult.Armed, _actions.Use(RowOf(5), 0));
            Assert.AreEqual(10, _r.Session.SkillUse.ArmedLevel);
            Assert.AreEqual(SkillUseResult.LevelTooHigh, _actions.Use(RowOf(5), 11));
            Assert.AreEqual(SkillUseResult.Sent, _actions.Use(RowOf(8), 0));
            Assert.AreEqual(1, _r.Count(PacketIds.USE_SKILL_TO_ID));
        }
    }

    public class SkillDevCommandsTests
    {
        SkillRig _r;
        SkillDevCommands _commands;

        [SetUp]
        public void SetUp()
        {
            _r = new SkillRig(null, SkillDevKit.BashUp, Endure, SkillDevKit.MagnumLearned, Heal, SkillDevKit.MegaHeal);
            _commands = new SkillDevCommands(SkillDevKit.JobDb(), _r.Session.Skills, _r.Session.SkillUse);
        }

        [TearDown]
        public void TearDown() => _r.Dispose();

        // ---- parse ----

        [TestCase("bash 11", "bash", 11)]
        [TestCase("bash", "bash", 0)]
        [TestCase("  Bash   3 ", "Bash", 3)]
        [TestCase("5 2", "5", 2)]
        [TestCase("sm_bash", "sm_bash", 0)]
        public void SkillDevCommands_Parse_KeyAndOptionalLevel(string args, string key, int level)
        {
            Assert.IsTrue(SkillDevCommands.TryParse(args, out string k, out int lv, out string error), error);
            Assert.AreEqual(key, k);
            Assert.AreEqual(level, lv);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("bash x")]
        [TestCase("bash -1")]
        [TestCase("bash 3 4")]
        public void SkillDevCommands_Parse_BadInput_SaysWhy(string args)
        {
            Assert.IsFalse(SkillDevCommands.TryParse(args, out _, out _, out string error));
            Assert.That(error, Is.Not.Empty);
        }

        [Test]
        public void SkillDevCommands_Parse_Empty_ShowsUsage() =>
            Assert.AreEqual("usage: /skill <id or name> [level]",
                SkillDevCommands.TryParse("", out _, out _, out string error) ? null : error);

        // ---- resolução ----

        [TestCase("5", 5)]
        [TestCase("SM_BASH", 5)]
        [TestCase("bash", 5)]
        [TestCase("BASH", 5)]
        [TestCase("sm_endure", 8)]
        [TestCase("magnumbreak", 7)]
        [TestCase("MagnumBreak", 7)]
        public void SkillDevCommands_Resolve_ByIdIdNameOrNameWithoutSpaces(string key, int id)
        {
            Assert.IsTrue(_commands.TryResolve(key, out int found, out string error), error);
            Assert.AreEqual(id, found);
        }

        [Test]
        public void SkillDevCommands_Resolve_Ambiguous_ListsTheOptions()
        {
            Assert.IsFalse(_commands.TryResolve("heal", out _, out string error));
            StringAssert.Contains("AL_HEAL", error);
            StringAssert.Contains("ML_HEAL", error);
            Assert.IsTrue(_commands.TryResolve("ml_heal", out int id, out _), "o IdName inteiro desfaz a ambiguidade");
            Assert.AreEqual(999, id);
        }

        [TestCase("nope")]
        [TestCase("999999")]
        [TestCase("nvbasic")] // do catálogo, mas não é uma skill própria
        public void SkillDevCommands_Resolve_NotAmongTheOwnSkills_IsUnknown(string key)
        {
            Assert.IsFalse(_commands.TryResolve(key, out _, out string error));
            StringAssert.Contains("unknown skill", error);
        }

        // ---- execução ----

        [Test]
        public void SkillDevCommands_Run_LevelAboveLearned_IsRefused()
        {
            StringAssert.Contains("level 11 above learned 10", _commands.Run("bash 11"));
            Assert.AreEqual(SkillUseState.Idle, _r.Session.SkillUse.State);
            Assert.AreEqual(0, _r.Rig.Client.Sent.Count);
        }

        [Test]
        public void SkillDevCommands_Run_UnitSkill_Arms_AtTheGivenLevel()
        {
            StringAssert.Contains("armed", _commands.Run("bash 3"));
            Assert.AreEqual(5, _r.Session.SkillUse.ArmedSkill);
            Assert.AreEqual(3, _r.Session.SkillUse.ArmedLevel);
        }

        [Test]
        public void SkillDevCommands_Run_SelfSkill_SendsTheRequest()
        {
            StringAssert.Contains("sent", _commands.Run("endure"));
            Assert.AreEqual(1, _r.Count(PacketIds.USE_SKILL_TO_ID));
        }

        [Test]
        public void SkillDevCommands_Run_BadArguments_ReturnsTheParseError()
        {
            StringAssert.Contains("usage", _commands.Run(""));
            StringAssert.Contains("unknown skill", _commands.Run("nope"));
            Assert.AreEqual(0, _r.Rig.Client.Sent.Count);
        }
    }
}
