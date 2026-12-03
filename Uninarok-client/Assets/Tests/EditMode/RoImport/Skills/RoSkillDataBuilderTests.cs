using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;
using UnityEngine;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 4.5 (FR-2, FR-3, FR-6, FR-7, FR-8): the builder's catalog, jobs, flags, motions, messages and constants
    /// over a synthetic client, server db and authored CSVs (the effect parts of the builder are T4.3).
    /// </summary>
    public class RoSkillDataBuilderTests
    {
        const int Basic = 1, Bash = 5, Hiding = 51, ExceedBreak = 2000, EmergencyCall = 2052, Jyumonji = 3000, NewA = 3001, NewB = 3002, ServerOnly = 4000;

        const string ServerDb = @"
skill_db: (
{
	Id: 5
	Name: ""SM_BASH""
}, {
	Id: 2000
	Name: ""LG_EXEEDBREAK""
}, {
	Id: 2052
	Name: ""GD_EMERGENCYCALL""
	SkillInfo: {
		Guild: true
	}
}, {
	Id: 3000
	Name: ""KO_JYUMONJIKIRI""
	SkillInfo: {
		FreeCastNormal: true
	}
}, {
	Id: 4000
	Name: ""SV_ONLY""
}
)
";

        sealed class MemSource : IRoSkillCsvSource
        {
            readonly Dictionary<string, List<KeyValuePair<string, string>>> _folders = new Dictionary<string, List<KeyValuePair<string, string>>>();

            public MemSource Add(string folder, string[] header, params string[] lines)
            {
                if (!_folders.TryGetValue(folder, out var list)) _folders[folder] = list = new List<KeyValuePair<string, string>>();
                list.Add(new KeyValuePair<string, string>("t" + list.Count + ".csv", string.Join("\n", new[] { string.Join(",", header) }.Concat(lines))));
                return this;
            }

            public IReadOnlyList<string> ListFiles(string folder) =>
                _folders.TryGetValue(folder, out var list) ? list.Select(p => p.Key).ToList() : new List<string>();

            public string ReadText(string folder, string file) => _folders[folder].First(p => p.Key == file).Value;
        }

        readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) UnityEngine.Object.DestroyImmediate(o);
            _made.Clear();
        }

        static RoSkillClientTables Client()
        {
            var c = RoSkillClientTables.ForTests();
            Assert.IsTrue(RoSkillTable.TryRead(
                "SKID = { NV_BASIC = 1, SM_BASH = 5, TF_HIDING = 51, LG_EXEEDBREAK = 2000, GD_EMERGENCYCALL = 2052, " +
                "KO_JYUMONJIKIRI = 3000, KO_NEWA = 3001, KO_NEWB = 3002 }", out var skid, out var reason), reason);
            c.Skid = skid;
            c.Info = new Dictionary<int, RoSkillInfo>
            {
                [Bash] = new RoSkillInfo { MaxLv = 10, Names = new[] { "Bash", "Golpe", "Golpe fuerte", "ko-name" } },
                [Basic] = new RoSkillInfo { MaxLv = 9, Names = new[] { "Basic Skill", "Habilidades Basicas", "", "" } },
            };
            c.JobIds = new Dictionary<string, int> { ["JT_NOVICE"] = 0, ["JT_SWORDMAN"] = 1, ["JT_ACOLYTE"] = 4, ["JT_KNIGHT"] = 7, ["JT_NOVICE_H"] = 4001 };
            c.JobParent = new Dictionary<int, int> { [1] = 0, [7] = 1 };
            c.TreeByJob = new Dictionary<int, int[]> { [0] = new[] { Basic }, [1] = new[] { Bash, Hiding }, [7] = new[] { Jyumonji } };
            c.ActorStates = new Dictionary<string, int> { ["ST_ATTACK2"] = 10, ["ST_NINJAREADY"] = 40 };
            c.EffectList = new List<RoSkillEffectInfo>
            {
                new RoSkillEffectInfo { SkillId = Bash, IdName = "SM_BASH", BeginMotionType = "ST_ATTACK2" },
                new RoSkillEffectInfo { SkillId = Jyumonji, IdName = "KO_JYUMONJIKIRI", BeginMotionType = "ST_ATTACK2" },
                new RoSkillEffectInfo { SkillId = NewA, IdName = "KO_NEWA", BeginMotionType = "ST_NINJAREADY" },
                new RoSkillEffectInfo { SkillId = NewB, IdName = "KO_NEWB", BeginMotionType = "ST_NINJAREADY" },
                new RoSkillEffectInfo { SkillId = Hiding, IdName = "TF_HIDING" },
            };
            return c;
        }

        static RoSkillDb Server()
        {
            Assert.IsTrue(RoSkillDb.TryRead(ServerDb, out var db, out var reason), reason);
            return db;
        }

        static MemSource BaseCsv()
        {
            return new MemSource()
                .Add("actor-states", RoSkillCsv.ActorStatesHeader, "ST_ATTACK2,Attack2,Lead,1")
                .Add("motions", RoSkillCsv.MotionsHeader,
                    "default,player,Skill,1,Skill,,,0,Lead,1",
                    "default,doram,,,Attack2,,,,Lead,1",
                    "default,monster,,,Attack,,,,Lead,1");
        }

        static RoSkillDataResult Build(RoSkillClientTables client, MemSource csv, IReadOnlyList<RoMessageRow> messages = null,
                                       IReadOnlyList<RoUseSkillFailCause> causes = null, RoSkillDb server = null)
        {
            var authored = RoSkillAuthored.Load(csv);
            return RoSkillDataBuilder.Build(client, messages, server ?? Server(), authored, null, null, causes);
        }

        SkillDatabase ToDb(RoSkillDataResult r)
        {
            T Make<T>() where T : ScriptableObject
            {
                var o = ScriptableObject.CreateInstance<T>();
                _made.Add(o);
                return o;
            }
            var c = Make<SkillCatalogAsset>(); c.Skills = r.Skills; c.Jobs = r.Jobs; c.SkillIdsByJob = r.SkillIdsByJob;
            var m = Make<SkillMotionAsset>(); m.Rows = r.MotionRows; m.Defaults = r.MotionDefaults;
            var e = Make<EffectTableAsset>(); e.Entries = r.Effects; e.Parts = r.EffectParts; e.Names = r.EffectNames;
            var s = Make<SkillEffectAsset>(); s.Rows = r.SkillEffectRows; s.Refs = r.SkillEffectRefs; s.GroundUnits = r.GroundUnits;
            s.CastAuraByElement = r.CastAuraByElement; s.LockOnEffect = r.LockOnEffect; s.CellMarkerEffect = r.CellMarkerEffect; s.PerBlow = r.PerBlow;
            var g = Make<SkillMessageAsset>(); g.Messages = r.Messages;
            var k = Make<SkillConstantsAsset>(); k.Constants = r.Constants;
            return SkillDatabase.Create(c, m, e, s, g, k);
        }

        static SkillRecord Skill(RoSkillDataResult r, int id) => r.Skills.Single(s => s.Id == id);

        static RoMessageRow Msg(string key, string en, string pt = "", string es = "") =>
            new RoMessageRow { Key = key, Texts = new[] { en, pt, es, "" } };

        // ---- catalog (FR-2) ----

        [Test]
        public void Catalog_HasEverySkid_AndServerOnlySkillsNamedByTheirName_OrderedById()
        {
            var r = Build(Client(), BaseCsv());

            CollectionAssert.AreEqual(new[] { Basic, Bash, Hiding, ExceedBreak, EmergencyCall, Jyumonji, NewA, NewB, ServerOnly },
                r.Skills.Select(s => s.Id).ToArray());
            Assert.AreEqual("SM_BASH", Skill(r, Bash).IdName);
            Assert.AreEqual("SV_ONLY", Skill(r, ServerOnly).IdName, "a skill only the server has is named by its Name");
            CollectionAssert.AreEqual(new[] { "", "", "", "" }, Skill(r, ServerOnly).Names);
        }

        [Test]
        public void Catalog_NamesPerLanguage_KoIsEmpty()
        {
            var r = Build(Client(), BaseCsv());

            CollectionAssert.AreEqual(new[] { "Bash", "Golpe", "Golpe fuerte", "" }, Skill(r, Bash).Names);
            CollectionAssert.AreEqual(new[] { "Basic Skill", "Habilidades Basicas", "", "" }, Skill(r, Basic).Names);
            CollectionAssert.AreEqual(new[] { "", "", "", "" }, Skill(r, Hiding).Names, "a skill the info lists lack still has a row");
        }

        [Test]
        public void Catalog_SkillsReadBackThroughTheFacade_WithDisplayNameFallback()
        {
            var db = ToDb(Build(Client(), BaseCsv()));

            Assert.AreEqual("Bash", db.DisplayName(Bash));
            Assert.AreEqual("Golpe", db.DisplayName(Bash, SkillLanguage.PtBr));
            Assert.AreEqual("Habilidades Basicas", db.DisplayName(Basic, SkillLanguage.PtBr));
            Assert.AreEqual("SV_ONLY", db.DisplayName(ServerOnly), "no name in any language: the id name");
        }

        // ---- flags (FR-2) ----

        [Test]
        public void Flags_GuildAndFreeCastFromTheDb_HideFromAuthoredRows_WithSource()
        {
            var csv = BaseCsv()
                .Add("flags", RoSkillCsv.FlagsHeader, "TF_HIDING,1,,,,,,Lead,1");
            var r = Build(Client(), csv);

            Assert.AreEqual(SkillFlags.Guild, Skill(r, EmergencyCall).Flags);
            Assert.AreEqual(SkillFlags.FreeCastNormal, Skill(r, Jyumonji).Flags);
            Assert.AreEqual(SkillFlags.None, Skill(r, Bash).Flags);
            Assert.AreEqual(SkillFlags.HideName, Skill(r, Hiding).Flags);
            Assert.AreEqual(DataSource.Lead, Skill(r, Hiding).HideSource);
            Assert.IsTrue(Skill(r, Hiding).HideToCheck);
            Assert.IsFalse(Skill(r, Bash).HideToCheck);
        }

        [Test]
        public void Flags_ServerRowAuthoredOverTheDb_EmptyCellsKeepTheDbValue()
        {
            var csv = BaseCsv()
                .Add("flags", RoSkillCsv.FlagsHeader,
                    "LG_EXEEDBREAK,,,,,,1,Server,0",
                    "GD_EMERGENCYCALL,,1,,,,,Lead,1");
            var r = Build(Client(), csv);

            Assert.AreEqual(SkillFlags.FreeCastReduced, Skill(r, ExceedBreak).Flags);
            Assert.AreEqual(DataSource.Data, Skill(r, ExceedBreak).HideSource, "no hide cell given: the hide source is untouched");
            Assert.AreEqual(SkillFlags.Guild | SkillFlags.HideCastBar, Skill(r, EmergencyCall).Flags, "an empty Guild cell keeps the db value");
        }

        [Test]
        public void Flags_AuthoredFalseClearsTheDbFlag_AndARangeCoversTheCatalogIdsInIt()
        {
            var csv = BaseCsv()
                .Add("flags", RoSkillCsv.FlagsHeader,
                    "GD_EMERGENCYCALL,,,,0,,,Lead,1",
                    "1-6,,,1,,,,Lead,0");
            var r = Build(Client(), csv);

            Assert.AreEqual(SkillFlags.None, Skill(r, EmergencyCall).Flags);
            Assert.AreEqual(SkillFlags.HideCastAura, Skill(r, Basic).Flags);
            Assert.AreEqual(SkillFlags.HideCastAura, Skill(r, Bash).Flags);
            Assert.AreEqual(SkillFlags.None, Skill(r, Hiding).Flags);
        }

        [Test]
        public void Flags_ASkillNotInTheCatalog_IsListedAndSkipped()
        {
            var csv = BaseCsv().Add("flags", RoSkillCsv.FlagsHeader, "NO_SUCH_SKILL,1,,,,,,Lead,1");
            var r = Build(Client(), csv);

            Assert.AreEqual(1, r.Report.Problems("authored rows").Count);
            StringAssert.Contains("NO_SUCH_SKILL", r.Report.Problems("authored rows")[0]);
        }

        // ---- jobs (FR-2, D7) ----

        [Test]
        public void Jobs_OneRowPerJobWithAListOrAParent_OwnListNotMergedWithTheParents()
        {
            var r = Build(Client(), BaseCsv());

            CollectionAssert.AreEqual(new[] { 0, 1, 7 }, r.Jobs.Select(j => j.Job).ToArray(), "JT_ACOLYTE and JT_NOVICE_H have neither a list nor a parent");
            CollectionAssert.AreEqual(new[] { "JT_NOVICE", "JT_SWORDMAN", "JT_KNIGHT" }, r.Jobs.Select(j => j.Name).ToArray());
            CollectionAssert.AreEqual(new[] { -1, 0, 1 }, r.Jobs.Select(j => j.Parent).ToArray());

            var db = ToDb(r);
            Assert.IsTrue(db.TryGetJob(7, out var knight));
            CollectionAssert.AreEqual(new[] { Jyumonji }, db.SkillsOf(knight).ToArray());
            Assert.IsTrue(db.TryGetJob(1, out var swordman));
            CollectionAssert.AreEqual(new[] { Bash, Hiding }, db.SkillsOf(swordman).ToArray());
        }

        [Test]
        public void Jobs_CoveredOnlyFromTheList_AndANameThatIsNoJobIsListed()
        {
            var csv = BaseCsv().Add("covered-jobs", RoSkillCsv.CoveredJobsHeader,
                "JT_NOVICE,Lead,1", "JT_KNIGHT,Lead,1", "JT_ACOLYTE,Lead,1", "JT_NOT_A_JOB,Lead,1");
            var r = Build(Client(), csv);

            CollectionAssert.AreEqual(new[] { true, false, true }, r.Jobs.Select(j => j.Covered).ToArray());
            var listed = r.Report.Problems("authored rows");
            Assert.AreEqual(2, listed.Count, "JT_ACOLYTE has no record and JT_NOT_A_JOB is no JOBID: both listed");
            Assert.IsTrue(listed.Any(p => p.Contains("JT_NOT_A_JOB")));
            Assert.IsTrue(listed.Any(p => p.Contains("JT_ACOLYTE")));
        }

        [Test]
        public void Jobs_AnIdWithAListButNoJobIdName_IsListed()
        {
            var client = Client();
            client.TreeByJob = new Dictionary<int, int[]> { [0] = new[] { Basic }, [999] = new[] { Bash } };

            var r = Build(client, BaseCsv());

            Assert.AreEqual(1, r.Report.Problems("jobs").Count);
            StringAssert.Contains("999", r.Report.Problems("jobs")[0]);
        }

        // ---- motions (FR-3, D6) ----

        [Test]
        public void Motion_Order_AuthoredThenClientStateThenDefault_ByCasterKind()
        {
            var csv = BaseCsv().Add("motions", RoSkillCsv.MotionsHeader,
                "SM_BASH,player,,,Attack,,,,Lead,1");
            var db = ToDb(Build(Client(), csv));

            var bashPlayer = db.Motion(Bash, CasterKind.Player);
            Assert.AreEqual(SkillAction.Attack, bashPlayer.Use);
            Assert.AreEqual(MotionOrigin.Authored, bashPlayer.Origin);
            Assert.AreEqual(SkillAction.Skill, bashPlayer.Cast, "an empty cell is the caster default's");
            Assert.IsTrue(bashPlayer.CastFrozen);

            var newPlayer = db.Motion(Jyumonji, CasterKind.Player);
            Assert.AreEqual(SkillAction.Attack2, newPlayer.Use, "no authored row: the client state, through the actor-state table");
            Assert.AreEqual(MotionOrigin.ClientState, newPlayer.Origin);
            Assert.AreEqual(DataSource.Lead, newPlayer.Source);
            Assert.AreEqual(MotionOrigin.ClientState, db.Motion(Jyumonji, CasterKind.Doram).Origin);

            var monster = db.Motion(Jyumonji, CasterKind.Monster);
            Assert.AreEqual(MotionOrigin.Default, monster.Origin, "client states are for players and dorams only");
            Assert.AreEqual(SkillAction.Attack, monster.Use);

            var plain = db.Motion(Hiding, CasterKind.Player);
            Assert.AreEqual(MotionOrigin.Default, plain.Origin);
            Assert.AreEqual(SkillAction.Skill, plain.Use);
            Assert.AreEqual(SkillAction.Attack2, db.Motion(Hiding, CasterKind.Doram).Use);
            Assert.AreEqual(SkillAction.None, db.Motion(Hiding, CasterKind.Monster).Cast);
        }

        [Test]
        public void Motion_RowsKeepOnlyExplicitRows_AndTheDefaultsAreApart()
        {
            var r = Build(Client(), BaseCsv());

            CollectionAssert.AreEqual(
                new[] { (Bash, CasterKind.Player), (Bash, CasterKind.Doram), (Jyumonji, CasterKind.Player), (Jyumonji, CasterKind.Doram) },
                r.MotionRows.Select(m => (m.SkillId, m.Caster)).ToArray(), "client-state rows for players and dorams, ordered by skill then caster");
            Assert.AreEqual(3, r.MotionDefaults.Length);
            Assert.AreEqual(SkillAction.Skill, r.MotionDefaults[(int)CasterKind.Player].Use);
            Assert.AreEqual(SkillAction.Attack2, r.MotionDefaults[(int)CasterKind.Doram].Use);
            Assert.AreEqual(SkillAction.Attack, r.MotionDefaults[(int)CasterKind.Monster].Use);
            Assert.IsTrue(r.MotionDefaults.All(d => d.Origin == MotionOrigin.Default));
        }

        [Test]
        public void Motion_AllExpandsToTheThreeKinds_AndARowForOneKindWinsWhateverTheOrder()
        {
            var csv = BaseCsv().Add("motions", RoSkillCsv.MotionsHeader,
                "TF_HIDING,monster,,,Attack3,,,,Lead,0",
                "TF_HIDING,all,Idle,,Idle,2,3,1,Lead,1");
            var db = ToDb(Build(Client(), csv));

            var player = db.Motion(Hiding, CasterKind.Player);
            Assert.AreEqual(SkillAction.Idle, player.Use);
            Assert.AreEqual(SkillAction.Idle, player.Cast);
            Assert.AreEqual(2, player.SliceFirst);
            Assert.AreEqual(3, player.SliceCount);
            Assert.IsTrue(player.FastMove);
            Assert.AreEqual(SkillAction.Idle, db.Motion(Hiding, CasterKind.Doram).Use);

            var monster = db.Motion(Hiding, CasterKind.Monster);
            Assert.AreEqual(SkillAction.Attack3, monster.Use, "the monster row overrides `all` although it is written first");
            Assert.AreEqual(SkillAction.None, monster.Cast, "and its empty cells are the monster default's, not `all`'s");
            Assert.IsFalse(monster.ToCheck);
        }

        [Test]
        public void Motion_AuthoredDifferingFromTheClientState_UsesTheAuthoredAndListsTheConflictEveryRun()
        {
            var csv = BaseCsv().Add("motions", RoSkillCsv.MotionsHeader, "SM_BASH,player,,,Attack,,,,Lead,1");

            var first = Build(Client(), csv);
            var second = Build(Client(), csv);

            Assert.AreEqual(SkillAction.Attack, ToDb(first).Motion(Bash, CasterKind.Player).Use);
            Assert.AreEqual(1, first.Report.Conflicts.Count);
            StringAssert.Contains("SM_BASH", first.Report.Conflicts[0]);
            StringAssert.Contains("ST_ATTACK2", first.Report.Conflicts[0]);
            CollectionAssert.AreEqual(first.Report.Conflicts.ToArray(), second.Report.Conflicts.ToArray(), "listed on every run");
            Assert.AreEqual(MotionOrigin.ClientState, ToDb(first).Motion(Bash, CasterKind.Doram).Origin, "no authored doram row: the client state");
        }

        [Test]
        public void Motion_AuthoredEqualToTheClientState_IsNoConflict()
        {
            var csv = BaseCsv().Add("motions", RoSkillCsv.MotionsHeader, "SM_BASH,player,,,Attack2,,,,Lead,1");

            var r = Build(Client(), csv);

            Assert.AreEqual(0, r.Report.Conflicts.Count);
        }

        [Test]
        public void Motion_AnActorStateWithoutAnAction_IsListedOnceAndTheSkillFallsToTheDefault()
        {
            var r = Build(Client(), BaseCsv());

            CollectionAssert.AreEqual(new[] { "ST_NINJAREADY" }, r.Report.Problems("actor states without an action").ToArray());
            Assert.AreEqual(MotionOrigin.Default, ToDb(r).Motion(NewA, CasterKind.Player).Origin);
        }

        [Test]
        public void Motion_ACasterKindWithoutADefaultRow_IsListed()
        {
            var csv = new MemSource().Add("motions", RoSkillCsv.MotionsHeader, "default,player,Skill,1,Skill,,,0,Lead,1");

            var r = Build(Client(), csv);

            var listed = r.Report.Problems("motions");
            Assert.AreEqual(2, listed.Count);
            Assert.IsTrue(listed.Any(p => p.Contains("Doram")));
            Assert.IsTrue(listed.Any(p => p.Contains("Monster")));
            Assert.AreEqual(DataSource.Unknown, r.MotionDefaults[(int)CasterKind.Monster].Source);
            Assert.IsTrue(r.MotionDefaults[(int)CasterKind.Monster].ToCheck);
        }

        // ---- messages (FR-6) ----

        static List<RoUseSkillFailCause> Causes() => new List<RoUseSkillFailCause>
        {
            new RoUseSkillFailCause(0, "LEVEL"),
            new RoUseSkillFailCause(1, "SP_INSUFFICIENT"),
            new RoUseSkillFailCause(2, "HP_INSUFFICIENT"),
            new RoUseSkillFailCause(5, "MONEY"),
            new RoUseSkillFailCause(10, ""),
        };

        static List<RoMessageRow> Messages() => new List<RoMessageRow>
        {
            Msg("MSI_USESKILL_FAIL_SP_INSUFFICIENT", "Not Enough SP", "SP insuficiente", "PS insuficientes"),
            Msg("MSI_USESKILL_FAIL_HP_INSUFFICIENT", "", "HP insuficiente"),
            Msg("MSI_USESKILL_FAIL", "Skill failed"),
            Msg("MSI_SKILL_FAIL_MONEY", "Not enough Zeny"),
            Msg("MSI_USESKILL_FAIL_OTHER_KEY", "Other"),
        };

        [Test]
        public void Messages_CausesWithASameNameKey_AreMappedWithServerSourceAndEveryLanguage()
        {
            var r = Build(Client(), BaseCsv(), Messages(), Causes());
            var db = ToDb(r);

            Assert.IsTrue(db.TryGetRefusal(1, out var sp));
            Assert.AreEqual("MSI_USESKILL_FAIL_SP_INSUFFICIENT", sp.Key);
            Assert.AreEqual("USESKILL_FAIL_SP_INSUFFICIENT", sp.CauseName);
            Assert.AreEqual(DataSource.Server, sp.Source);
            Assert.IsFalse(sp.ToCheck);
            Assert.AreEqual("Not Enough SP", db.Text(sp));
            Assert.AreEqual("SP insuficiente", db.Text(sp, SkillLanguage.PtBr));
            Assert.AreEqual("PS insuficientes", db.Text(sp, SkillLanguage.EsEs));

            Assert.IsTrue(db.TryGetRefusal(10, out var bare), "the bare USESKILL_FAIL maps to MSI_USESKILL_FAIL");
            Assert.AreEqual("Skill failed", db.Text(bare));
        }

        [Test]
        public void Messages_CausesWithoutAKeyAreListedUnmapped_AndAMappedCauseWithoutEnglishIsListed()
        {
            var r = Build(Client(), BaseCsv(), Messages(), Causes());

            var listed = r.Report.Problems("refusals");
            Assert.AreEqual(3, listed.Count, string.Join("; ", listed));
            Assert.IsTrue(listed.Any(p => p.Contains("LEVEL") && p.Contains("unmapped")));
            Assert.IsTrue(listed.Any(p => p.Contains("MONEY") && p.Contains("unmapped")));
            Assert.IsTrue(listed.Any(p => p.Contains("HP_INSUFFICIENT") && p.Contains("en-US")));
            Assert.IsFalse(ToDb(r).TryGetRefusal(0, out _));
        }

        [Test]
        public void Messages_AnAuthoredRowMapsAnUnmappedCause_AsLeadToCheck_AndTheCauseIsNoLongerListed()
        {
            var csv = BaseCsv().Add("refusals", RoSkillCsv.RefusalsHeader,
                "MONEY,USESKILL_FAIL_MONEY,MSI_SKILL_FAIL_MONEY,Lead,1");

            var r = Build(Client(), csv, Messages(), Causes());
            var db = ToDb(r);

            Assert.IsTrue(db.TryGetRefusal(5, out var money));
            Assert.AreEqual("MSI_SKILL_FAIL_MONEY", money.Key);
            Assert.AreEqual("USESKILL_FAIL_MONEY", money.CauseName);
            Assert.AreEqual(DataSource.Lead, money.Source);
            Assert.IsTrue(money.ToCheck);
            Assert.AreEqual("Not enough Zeny", db.Text(money));
            Assert.IsFalse(r.Report.Problems("refusals").Any(p => p.Contains("MONEY")));
            Assert.IsTrue(r.Report.Problems("refusals").Any(p => p.Contains("LEVEL")), "the other unmapped cause stays listed");
            Assert.AreEqual(0, r.Report.Conflicts.Count);
        }

        [Test]
        public void Messages_AnAuthoredKeyOverASameNameKey_WinsAndTheConflictIsListed()
        {
            var csv = BaseCsv().Add("refusals", RoSkillCsv.RefusalsHeader,
                "SP_INSUFFICIENT,USESKILL_FAIL_SP_INSUFFICIENT,MSI_USESKILL_FAIL_OTHER_KEY,Lead,1");

            var r = Build(Client(), csv, Messages(), Causes());

            Assert.IsTrue(ToDb(r).TryGetRefusal(1, out var sp));
            Assert.AreEqual("MSI_USESKILL_FAIL_OTHER_KEY", sp.Key);
            Assert.AreEqual(DataSource.Lead, sp.Source);
            Assert.AreEqual(1, r.Report.Conflicts.Count);
            StringAssert.Contains("MSI_USESKILL_FAIL_SP_INSUFFICIENT", r.Report.Conflicts[0]);
            StringAssert.Contains("MSI_USESKILL_FAIL_OTHER_KEY", r.Report.Conflicts[0]);
        }

        [Test]
        public void Messages_AnAuthoredRowWithAKeyTheTableLacksOrACauseNobodyKnows_IsListedAndSkipped()
        {
            var csv = BaseCsv().Add("refusals", RoSkillCsv.RefusalsHeader,
                "MONEY,USESKILL_FAIL_MONEY,MSI_NO_SUCH_KEY,Lead,1",
                "NO_SUCH_CAUSE,,MSI_SKILL_FAIL_MONEY,Lead,1");

            var r = Build(Client(), csv, Messages(), Causes());

            Assert.AreEqual(2, r.Report.Problems("authored rows").Count);
            Assert.IsFalse(ToDb(r).TryGetRefusal(5, out _));
        }

        [Test]
        public void Messages_AnAuthoredCauseGivenAsANumber_IsAccepted()
        {
            var csv = BaseCsv().Add("refusals", RoSkillCsv.RefusalsHeader, "5,USESKILL_FAIL_MONEY,MSI_SKILL_FAIL_MONEY,Lead,1");

            var r = Build(Client(), csv, Messages(), Causes());

            Assert.IsTrue(ToDb(r).TryGetRefusal(5, out var money));
            Assert.AreEqual("USESKILL_FAIL_MONEY", money.CauseName);
        }

        // ---- constants (FR-7) ----

        static string[] AllConstants()
        {
            return new[]
            {
                "CastBarWidth,60,px,Unknown,1", "CastBarHeight,6,px,Unknown,1", "CastBarBorder,1,px,Unknown,1",
                "CastBarFill,#40C040FF,colour,Unknown,1", "CastBarBack,#202020C0,colour,Unknown,1", "CastBarBorderColour,#000000FF,colour,Unknown,1",
                "CastBarOverHead,16,px,Unknown,1", "SkillNameSeconds,3,s,Unknown,1", "BeforeHitLeadMs,200,ms,Lead,1",
                "UseHoldMinMs,400,ms,Lead,1", "AutoCounterStanceMs,1000,ms,Lead,1", "TargetCursorAction,10,action,Lead,0",
            };
        }

        [Test]
        public void Constants_EveryKeyWithItsSource_NumbersAndColours()
        {
            var csv = BaseCsv().Add("constants", RoSkillCsv.ConstantsHeader, AllConstants());

            var r = Build(Client(), csv);
            var db = ToDb(r);

            Assert.AreEqual(12, r.Constants.Length);
            Assert.AreEqual(0, r.Report.Problems("constants").Count);
            Assert.AreEqual(200f, db.Constant(SkillConstantKey.BeforeHitLeadMs).Number);
            Assert.AreEqual(DataSource.Lead, db.Constant(SkillConstantKey.BeforeHitLeadMs).Source);
            Assert.AreEqual(DataSource.Unknown, db.Constant(SkillConstantKey.CastBarWidth).Source);
            Assert.IsTrue(db.Constant(SkillConstantKey.CastBarWidth).ToCheck);
            Assert.IsFalse(db.Constant(SkillConstantKey.TargetCursorAction).ToCheck);
            Assert.AreEqual(new Color32(0x40, 0xC0, 0x40, 0xFF), db.Constant(SkillConstantKey.CastBarFill).Colour);
            Assert.AreEqual(new Color32(0x20, 0x20, 0x20, 0xC0), db.Constant(SkillConstantKey.CastBarBack).Colour);
        }

        [Test]
        public void Constants_AMissingKeyIsListed()
        {
            var csv = BaseCsv().Add("constants", RoSkillCsv.ConstantsHeader, AllConstants().Where(l => !l.StartsWith("UseHoldMinMs")).ToArray());

            var r = Build(Client(), csv);

            Assert.AreEqual(11, r.Constants.Length);
            CollectionAssert.AreEqual(new[] { "no constant row for UseHoldMinMs" }, r.Report.Problems("constants").ToArray());
        }

        // ---- merge, report (FR-8, D3) ----

        [Test]
        public void Build_WithoutAServerSoundsOrCauses_StillWorks_AndTheLaterTablesAreEmpty()
        {
            var authored = RoSkillAuthored.Load(BaseCsv());
            var r = RoSkillDataBuilder.Build(Client(), null, null, authored, null, null);

            Assert.AreEqual(8, r.Skills.Length, "no server-only skills without a db");
            Assert.AreEqual(0, r.Messages.Length);
            Assert.AreEqual(0, r.Effects.Length);
            Assert.AreEqual(0, r.EffectParts.Length);
            Assert.AreEqual(0, r.EffectNames.Length);
            Assert.AreEqual(0, r.SkillEffectRows.Length);
            Assert.AreEqual(0, r.SkillEffectRefs.Length);
            Assert.AreEqual(10, r.CastAuraByElement.Length);
        }

        [Test]
        public void Report_AuthoredFileIssuesAreProblems_EachItemOnce_AndCountsMatch()
        {
            var csv = BaseCsv()
                .Add("flags", RoSkillCsv.FlagsHeader, "SM_BASH,maybe,,,,,,Lead,1")
                .Add("constants", RoSkillCsv.ConstantsHeader, AllConstants());

            var r = Build(Client(), csv, Messages(), Causes());

            Assert.IsTrue(r.Report.Problems("authored rows").Any(p => p.Contains("flags/")), "a malformed cell is listed with its table and file");
            Assert.AreEqual(r.Skills.Length, r.Report.SkillCount);
            Assert.AreEqual(r.Jobs.Length, r.Report.JobCount);
            Assert.AreEqual(r.MotionRows.Length, r.Report.MotionRowCount);
            Assert.AreEqual(r.Messages.Length, r.Report.MessageCount);
            Assert.AreEqual(12, r.Report.ConstantCount);
        }

        [Test]
        public void Report_ToCheckRows_CountsMotionsMessagesConstantsAndHideFlagsMarkedToCheck()
        {
            var csv = BaseCsv()
                .Add("flags", RoSkillCsv.FlagsHeader, "TF_HIDING,1,,,,,,Lead,1")
                .Add("constants", RoSkillCsv.ConstantsHeader, AllConstants())
                .Add("refusals", RoSkillCsv.RefusalsHeader, "MONEY,USESKILL_FAIL_MONEY,MSI_SKILL_FAIL_MONEY,Lead,1");

            var r = Build(Client(), csv, Messages(), Causes());

            int expected = 1                                                       // hide flag row
                + 3                                                                // the three default motions (Lead, 1)
                + 4                                                                // client-state rows take the actor-state row's ToCheck (1)
                + 1                                                                // the authored refusal
                + 11;                                                              // constants but TargetCursorAction
            Assert.AreEqual(expected, r.Report.ToCheckRows);
        }

        [Test]
        public void Report_ToText_IsDeterministic_AndPrintsCountsAndConflictsAndProblems()
        {
            var csv = BaseCsv().Add("motions", RoSkillCsv.MotionsHeader, "SM_BASH,player,,,Attack,,,,Lead,1");

            string a = Build(Client(), csv, Messages(), Causes()).Report.ToText();
            string b = Build(Client(), csv, Messages(), Causes()).Report.ToText();

            Assert.AreEqual(a, b);
            StringAssert.Contains("skills: 9", a);
            StringAssert.Contains("conflicts (1)", a);
            StringAssert.Contains("ST_NINJAREADY", a);
            StringAssert.Contains("refusals (3)", a);
        }

        // ---- clif.h cause list ----

        [Test]
        public void ClifCauses_ReadsTheEnumWithNamesAndNumbers_SkippingCommentedConstants()
        {
            const string clif = @"
typedef enum useskill_fail_cause { // clif_skill_fail
	USESKILL_FAIL_LEVEL = 0,
	USESKILL_FAIL_SP_INSUFFICIENT = 1,
	/* USESKILL_FAIL_BLOCK = 2, */
	USESKILL_FAIL = 10,
	//XXX_USESKILL_FAIL_II_MADOGEAR = 38,
	USESKILL_FAIL_NEED_ITEM = 71,
	USESKILL_FAIL_NEXT,
} useskill_fail_cause;

enum cashshop_error {
	ERROR_TYPE_NONE = 0,
};
";
            Assert.IsTrue(RoClifFailCauses.TryRead(clif, out var causes, out var reason), reason);

            CollectionAssert.AreEqual(new[] { 0, 1, 10, 71, 72 }, causes.Select(c => c.Number).ToArray());
            CollectionAssert.AreEqual(new[] { "LEVEL", "SP_INSUFFICIENT", "", "NEED_ITEM", "NEXT" }, causes.Select(c => c.Name).ToArray());
            Assert.AreEqual("USESKILL_FAIL", causes[2].FullName);
            Assert.AreEqual("MSI_USESKILL_FAIL_SP_INSUFFICIENT", causes[1].MsiKey);
            Assert.AreEqual("MSI_USESKILL_FAIL", causes[2].MsiKey);
        }

        [Test]
        public void ClifCauses_NoEnum_IsFalseWithAReason()
        {
            Assert.IsFalse(RoClifFailCauses.TryRead("enum other { A = 1 };", out var causes, out var reason));
            Assert.IsNull(causes);
            StringAssert.Contains("useskill_fail_cause", reason);
            Assert.IsFalse(RoClifFailCauses.TryRead("", out _, out _));
        }
    }
}
