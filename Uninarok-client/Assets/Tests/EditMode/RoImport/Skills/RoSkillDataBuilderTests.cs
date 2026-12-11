using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 4.5 (FR-2 to FR-8): the builder's catalog, jobs, flags, motions, messages, constants, effect table with its
    /// cues, skill-to-effect rows, globals and coverage over a synthetic client, server db and authored CSVs.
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
                                       IReadOnlyList<RoUseSkillFailCause> causes = null, RoSkillDb server = null,
                                       ISoundLookup sounds = null, Func<string, bool> exists = null, RoSkillTreeDb tree = null)
        {
            var authored = RoSkillAuthored.Load(csv);
            return RoSkillDataBuilder.Build(client, messages, server ?? Server(), authored, sounds, exists, causes, tree: tree);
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
            c.Prerequisites = r.Prerequisites; c.SpAmounts = r.SpAmounts; c.SkillSlotsByJob = r.SkillSlotsByJob; c.CastTimes = r.CastTimes;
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
                .Add("flags", RoSkillCsv.FlagsHeader, "TF_HIDING,1,,,,,,,,Lead,1");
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
                    "LG_EXEEDBREAK,,,,,,1,,,Server,0",
                    "GD_EMERGENCYCALL,,1,,,,,,,Lead,1");
            var r = Build(Client(), csv);

            Assert.AreEqual(SkillFlags.FreeCastReduced, Skill(r, ExceedBreak).Flags);
            Assert.AreEqual(DataSource.Data, Skill(r, ExceedBreak).HideSource, "no hide cell given: the hide source is untouched");
            Assert.AreEqual(SkillFlags.Guild | SkillFlags.HideCastBar, Skill(r, EmergencyCall).Flags, "an empty Guild cell keeps the db value");
        }

        [Test]
        public void Flags_HealAmountCell_SetsTheFlagOnly_AndLeavesTheHideSourceAlone()
        {
            var csv = BaseCsv().Add("flags", RoSkillCsv.FlagsHeader, "SM_BASH,,,,,,,1,,Server,0");
            var r = Build(Client(), csv);

            Assert.AreEqual(SkillFlags.HealAmount, Skill(r, Bash).Flags);
            Assert.AreEqual(DataSource.Data, Skill(r, Bash).HideSource, "no hide cell given: the hide source is untouched");
        }

        [Test]
        public void Flags_NameOnUseCell_SetsTheFlagOnly_AndLeavesTheHideSourceAlone() // FR-2, D47
        {
            var csv = BaseCsv().Add("flags", RoSkillCsv.FlagsHeader, "SM_BASH,,,,,,,,1,Lead,1", "TF_HIDING,1,,,,,,,0,Lead,1");
            var r = Build(Client(), csv);

            Assert.AreEqual(SkillFlags.NameOnUse, Skill(r, Bash).Flags);
            Assert.AreEqual(DataSource.Data, Skill(r, Bash).HideSource, "no hide cell given: the hide source is untouched");
            Assert.AreEqual(SkillFlags.HideName, Skill(r, Hiding).Flags, "0 clears it");
        }

        [Test]
        public void Flags_AuthoredFalseClearsTheDbFlag_AndARangeCoversTheCatalogIdsInIt()
        {
            var csv = BaseCsv()
                .Add("flags", RoSkillCsv.FlagsHeader,
                    "GD_EMERGENCYCALL,,,,0,,,,,Lead,1",
                    "1-6,,,1,,,,,,Lead,0");
            var r = Build(Client(), csv);

            Assert.AreEqual(SkillFlags.None, Skill(r, EmergencyCall).Flags);
            Assert.AreEqual(SkillFlags.HideCastAura, Skill(r, Basic).Flags);
            Assert.AreEqual(SkillFlags.HideCastAura, Skill(r, Bash).Flags);
            Assert.AreEqual(SkillFlags.None, Skill(r, Hiding).Flags);
        }

        [Test]
        public void Flags_ASkillNotInTheCatalog_IsListedAndSkipped()
        {
            var csv = BaseCsv().Add("flags", RoSkillCsv.FlagsHeader, "NO_SUCH_SKILL,1,,,,,,,,Lead,1");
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
                "UseHoldMinMs,400,ms,Lead,1", "AutoCounterStanceMs,1000,ms,Lead,1", "TargetCursorAction,10,action,Lead,0", "AutoCounterMsPerLevel,400,ms,Server,0",
            };
        }

        [Test]
        public void Constants_EveryKeyWithItsSource_NumbersAndColours()
        {
            var csv = BaseCsv().Add("constants", RoSkillCsv.ConstantsHeader, AllConstants());

            var r = Build(Client(), csv);
            var db = ToDb(r);

            Assert.AreEqual(13, r.Constants.Length);
            Assert.AreEqual(0, r.Report.Problems("constants").Count);
            Assert.AreEqual(200f, db.Constant(SkillConstantKey.BeforeHitLeadMs).Number);
            Assert.AreEqual(DataSource.Lead, db.Constant(SkillConstantKey.BeforeHitLeadMs).Source);
            Assert.AreEqual(DataSource.Unknown, db.Constant(SkillConstantKey.CastBarWidth).Source);
            Assert.IsTrue(db.Constant(SkillConstantKey.CastBarWidth).ToCheck);
            Assert.IsFalse(db.Constant(SkillConstantKey.TargetCursorAction).ToCheck);
            Assert.AreEqual(new Color32(0x40, 0xC0, 0x40, 0xFF), db.Constant(SkillConstantKey.CastBarFill).Colour);
            Assert.AreEqual(new Color32(0x20, 0x20, 0x20, 0xC0), db.Constant(SkillConstantKey.CastBarBack).Colour);
            // SPEC-0014 FR-7 (D45): a postura do Contra-Ataque fica armada 400 ms por nível (Server).
            Assert.AreEqual(400f, db.Constant(SkillConstantKey.AutoCounterMsPerLevel).Number);
            Assert.AreEqual(DataSource.Server, db.Constant(SkillConstantKey.AutoCounterMsPerLevel).Source);
        }

        [Test]
        public void Constants_AMissingKeyIsListed()
        {
            var csv = BaseCsv().Add("constants", RoSkillCsv.ConstantsHeader, AllConstants().Where(l => !l.StartsWith("UseHoldMinMs")).ToArray());

            var r = Build(Client(), csv);

            Assert.AreEqual(12, r.Constants.Length);
            CollectionAssert.AreEqual(new[] { "no constant row for UseHoldMinMs" }, r.Report.Problems("constants").ToArray());
        }

        // ---- effect table, cues, skill effects, globals, coverage (FR-4, FR-5, FR-8) ----

        const int NpcA = 4000, NpcB = 4001, SvOnly = 4002;

        const string NpcDb = @"
skill_db: (
{
	Id: 5
	Name: ""SM_BASH""
}, {
	Id: 4000
	Name: ""NPC_A""
}, {
	Id: 4001
	Name: ""NPC_B""
}, {
	Id: 4002
	Name: ""SV_ONLY""
}
)
";

        sealed class CountingLookup : ISoundLookup
        {
            public readonly Dictionary<string, int> Calls = new Dictionary<string, int>(SoundKey.Comparer);
            readonly ISoundLookup _inner;

            public CountingLookup(ISoundLookup inner) { _inner = inner; }

            public bool TryResolve(string name, out SoundCue cue)
            {
                Calls.TryGetValue(name, out int n);
                Calls[name] = n + 1;
                return _inner.TryResolve(name, out cue);
            }
        }

        SoundCue NewCue()
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            _made.Add(cue);
            return cue;
        }

        static RoSkillDb ServerFrom(string text)
        {
            Assert.IsTrue(RoSkillDb.TryRead(text, out var db, out var reason), reason);
            return db;
        }

        // The client with a few EFID names: EF_BASH is 16 as in the client's effectid.lub.
        static RoSkillClientTables ClientWithEffects()
        {
            var c = Client();
            c.EffectIds = new Dictionary<string, int> { ["EF_BASH"] = 16, ["EF_MAGNUMBREAK"] = 17, ["EF_NEWFIRE"] = 500 };
            return c;
        }

        static string Part(string effect, string name, int part, string kind, string asset, string wav = "", string delay = "",
                           string duration = "", string loop = "", string scale = "", string direction = "")
        {
            return string.Join(",", effect, name, part.ToString(), kind, asset, wav, delay, duration, loop, "", "", "", "", scale, direction, "Lead", "1");
        }

        // One part for each of the ids 16, 17, 49 and 500, so a ref to them finds an entry.
        static MemSource WithEffects(MemSource csv)
        {
            return csv.Add("effects", RoSkillCsv.EffectsHeader,
                Part("16", "EF_BASH", 0, "Str", "a/16.str"), Part("17", "EF_MAGNUMBREAK", 0, "Str", "a/17.str"),
                Part("49", "", 0, "Str", "a/49.str"), Part("500", "EF_NEWFIRE", 0, "Str", "a/500.str"));
        }

        [Test]
        public void Effects_IdFromTheEfName_PartsInPartOrder_AndTheNameAndTheIdAreOneEntry()
        {
            var csv = BaseCsv().Add("effects", RoSkillCsv.EffectsHeader,
                Part("16", "EF_BASH", 1, "Sprite", "sprite/effect/hit.spr", scale: "2", direction: "TowardTarget", duration: "500", loop: "1"),
                Part("16", "EF_BASH", 0, "Str", "texture/effect/bash.str"),
                Part("EF_MAGNUMBREAK", "", 0, "Str", "texture/effect/magnum.str"));

            var r = Build(ClientWithEffects(), csv);
            var db = ToDb(r);

            CollectionAssert.AreEqual(new[] { 16, 17 }, r.Effects.Select(e => e.Id).ToArray(), "a row written with a name lands on the client's id");
            Assert.IsTrue(db.TryGetEffect("EF_BASH", out var byName));
            Assert.IsTrue(db.TryGetEffect(16, out var byId));
            Assert.AreEqual(byId.Id, byName.Id, "EF_BASH and 16 are one entry");
            Assert.AreEqual("EF_BASH", byId.Name);
            Assert.AreEqual(DataSource.Lead, byId.Source);
            Assert.IsTrue(byId.ToCheck);

            var parts = db.Parts(byId).ToArray();
            CollectionAssert.AreEqual(new[] { "texture/effect/bash.str", "sprite/effect/hit.spr" }, parts.Select(p => p.Asset).ToArray(), "ordered by Part, not by file order");
            Assert.AreEqual(EffectPartKind.Str, parts[0].Kind);
            Assert.AreEqual(1f, parts[0].Scale, "an empty scale cell is 1");
            Assert.AreEqual(EffectPartKind.Sprite, parts[1].Kind);
            Assert.AreEqual(2f, parts[1].Scale);
            Assert.AreEqual(500, parts[1].DurationMs);
            Assert.IsTrue(parts[1].Loop);
            Assert.AreEqual(EffectDirection.TowardTarget, parts[1].Direction);

            Assert.IsTrue(db.TryGetEffect("EF_MAGNUMBREAK", out var magnum));
            Assert.AreEqual(17, magnum.Id);
            Assert.AreEqual("EF_MAGNUMBREAK", magnum.Name, "the name of the row's Effect cell when no Name cell is given");
            Assert.IsFalse(db.TryGetEffect("EF_UNKNOWN", out _));
            Assert.IsFalse(db.TryGetEffect(999, out _));
            Assert.IsTrue(r.EffectNames.Any(n => n.Name == "EF_NEWFIRE" && n.Id == 500), "the client's names stay in the table without an entry");
            Assert.IsFalse(db.TryGetEffect("EF_NEWFIRE", out _), "a name with no authored parts answers missing");
        }

        [Test]
        public void Effects_ThePathIsNormalised_AndAPathWithoutAnAssetIsListedOnce()
        {
            var csv = BaseCsv().Add("effects", RoSkillCsv.EffectsHeader,
                Part("16", "EF_BASH", 0, "Str", "Data\\Texture\\Effect\\Bash.STR"),
                Part("16", "EF_BASH", 1, "Str", "texture/effect/missing.str"),
                Part("17", "", 0, "Str", "Texture/Effect/MISSING.str"),
                Part("17", "", 1, "Str", "texture/effect/ok.str"));

            var r = Build(ClientWithEffects(), csv, exists: k => k == "texture/effect/bash.str" || k == "texture/effect/ok.str");

            Assert.AreEqual("texture/effect/bash.str", r.EffectParts[0].Asset, "the key as SPEC-0012 normalises it");
            var listed = r.Report.Problems("effect part paths without an asset");
            Assert.AreEqual(1, listed.Count, string.Join("; ", listed));
            StringAssert.StartsWith("texture/effect/missing.str", listed[0], "two spellings of one key are listed once");
        }

        [Test]
        public void Effects_AnEmptyAssetAndAnInvalidPath_AreListed()
        {
            var csv = BaseCsv().Add("effects", RoSkillCsv.EffectsHeader,
                Part("16", "EF_BASH", 0, "Quad", ""),
                Part("17", "", 0, "Str", "texture/../x.str"));

            var r = Build(ClientWithEffects(), csv, exists: k => true);

            Assert.AreEqual(2, r.Report.Problems("effect part paths without an asset").Count);
            Assert.AreEqual(2, r.Effects.Length, "the entries are kept, the parts have no usable asset");
        }

        [Test]
        public void Effects_ANameWithoutAnId_IsListedAndItsRowSkipped()
        {
            var csv = BaseCsv().Add("effects", RoSkillCsv.EffectsHeader, Part("EF_NOPE", "", 0, "Str", "a/a.str"));

            var r = Build(ClientWithEffects(), csv);

            Assert.AreEqual(0, r.Effects.Length);
            Assert.AreEqual(1, r.Report.Problems("effect names without an id").Count);
            StringAssert.Contains("EF_NOPE", r.Report.Problems("effect names without an id")[0]);
        }

        [Test]
        public void Effects_ANameGivenToTwoIds_IsListed_AndAnAuthoredIdOverAClientIdIsAConflict()
        {
            var csv = BaseCsv().Add("effects", RoSkillCsv.EffectsHeader,
                Part("20", "EF_TWICE", 0, "Str", "a/a.str"),
                Part("21", "EF_TWICE", 0, "Str", "a/b.str"),
                Part("30", "EF_BASH", 0, "Str", "a/c.str"));

            var r = Build(ClientWithEffects(), csv);
            var db = ToDb(r);

            var duplicates = r.Report.Problems("duplicate effect names");
            Assert.AreEqual(1, duplicates.Count);
            StringAssert.Contains("EF_TWICE", duplicates[0]);
            Assert.IsTrue(db.TryGetEffect("EF_TWICE", out var twice));
            Assert.AreEqual(20, twice.Id, "the first one wins");
            Assert.AreEqual(1, r.Report.Conflicts.Count);
            StringAssert.Contains("EF_BASH", r.Report.Conflicts[0]);
            Assert.IsTrue(db.TryGetEffect("EF_BASH", out var bash));
            Assert.AreEqual(30, bash.Id, "authored over decoded");
        }

        [Test]
        public void Effects_APartGivenTwice_IsListed()
        {
            var csv = BaseCsv().Add("effects", RoSkillCsv.EffectsHeader,
                Part("16", "EF_BASH", 0, "Str", "a/a.str"),
                Part("EF_BASH", "", 0, "Str", "a/b.str"));

            var r = Build(ClientWithEffects(), csv);

            Assert.AreEqual(1, r.Report.Problems("duplicate effect names").Count);
            Assert.AreEqual(2, r.Effects[0].PartCount);
        }

        // ---- cues (FR-4, D5) ----

        [Test]
        public void Cue_AKnownWavAt300Ms_KeepsItsCueAndDelay_NoWavNoCue_AnUnknownWavNoCueAndListedOnce()
        {
            var sounds = new FakeSoundCentre();
            SoundCue cue = NewCue();
            sounds.Names["effect/bash"] = cue;
            var csv = BaseCsv().Add("effects", RoSkillCsv.EffectsHeader,
                Part("16", "EF_BASH", 0, "Str", "a/a.str", wav: "Effect\\Bash.WAV", delay: "300"),
                Part("16", "EF_BASH", 1, "Str", "a/b.str"),
                Part("17", "", 0, "Str", "a/c.str", wav: "effect\\missing.wav", delay: "10"),
                Part("17", "", 1, "Str", "a/d.str", wav: "Effect/MISSING.wav"));

            var r = Build(ClientWithEffects(), csv, sounds: sounds);
            var db = ToDb(r);

            Assert.IsTrue(db.TryGetEffect(16, out var bash));
            var parts = db.Parts(bash).ToArray();
            Assert.AreSame(cue, parts[0].Cue);
            Assert.AreEqual(300, parts[0].DelayMs);
            Assert.AreEqual("Effect\\Bash.WAV", parts[0].Wav, "the name stays as authored");
            Assert.IsTrue(parts[1].Cue == null, "no wav: no cue");
            Assert.AreEqual("", parts[1].Wav);

            Assert.IsTrue(db.TryGetEffect(17, out var missing));
            parts = db.Parts(missing).ToArray();
            Assert.IsTrue(parts[0].Cue == null && parts[1].Cue == null, "an unknown wav has no cue");
            Assert.AreEqual(10, parts[0].DelayMs);
            Assert.AreEqual("Effect/MISSING.wav", parts[1].Wav);
            CollectionAssert.AreEqual(new[] { "effect\\missing.wav" }, r.Report.Problems("wavs without a cue").ToArray(), "listed once, whatever the spelling");
        }

        [Test]
        public void Cue_EachWavNameIsResolvedOnce_WhateverItsSpellingOrUse()
        {
            var inner = new FakeSoundCentre();
            inner.Names["effect/bash"] = NewCue();
            var counting = new CountingLookup(inner);
            var client = ClientWithEffects();
            client.EffectList = new List<RoSkillEffectInfo>
            {
                new RoSkillEffectInfo { SkillId = Bash, IdName = "SM_BASH", WaveFileName = "effect\\bash.wav", TargetWaveFileName = "effect\\bash.wav" },
            };
            var csv = BaseCsv().Add("effects", RoSkillCsv.EffectsHeader,
                Part("16", "EF_BASH", 0, "Str", "a/a.str", wav: "Effect\\Bash.wav"),
                Part("17", "", 0, "Str", "a/b.str", wav: "EFFECT/BASH.WAV"));

            Build(client, csv, sounds: counting);

            Assert.AreEqual(1, counting.Calls.Count);
            Assert.AreEqual(1, counting.Calls.Values.Single());
        }

        [Test]
        public void SoundKeyLookup_ResolvesAKeyWhateverTheSlashCaseOrExtension_WithoutAWarning()
        {
            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _made.Add(catalog);
            SoundCue cue = NewCue(), orphan = NewCue();
            catalog.Keys = new[] { "effect/ef_bash", "effect/ef_nocue", null };
            catalog.Cues = new[] { cue, null, orphan };
            var lookup = new RoSoundKeyLookup(catalog);

            Assert.IsTrue(lookup.TryResolve("Effect\\EF_Bash.wav", out var a));
            Assert.AreSame(cue, a);
            Assert.IsTrue(lookup.TryResolve("/effect/ef_bash", out var b));
            Assert.AreSame(cue, b);
            Assert.IsFalse(lookup.TryResolve("effect/ef_nocue", out var none), "a key without a cue is no entry");
            Assert.IsTrue(none == null);
            Assert.IsFalse(lookup.TryResolve("effect/unknown.wav", out _));
            Assert.IsFalse(lookup.TryResolve(null, out _));
            Assert.IsFalse(new RoSoundKeyLookup(null).TryResolve("effect/ef_bash", out _), "no catalog: an empty lookup");
            LogAssert.NoUnexpectedReceived();
        }

        // ---- skill-to-effect rows (FR-5) ----

        [Test]
        public void SkillEffects_DecodedRow_NamesBecomeIdsByRole_WavsBecomeCues_UnresolvedKeptWithGiven()
        {
            var sounds = new FakeSoundCentre();
            SoundCue cue = NewCue();
            sounds.Names["effect/bash"] = cue;
            var client = ClientWithEffects();
            client.EffectList = new List<RoSkillEffectInfo>
            {
                new RoSkillEffectInfo
                {
                    SkillId = NewA, IdName = "KO_NEWA", WaveFileName = "effect\\bash.wav", TargetWaveFileName = "effect\\nope.wav",
                    Target = new[] { "EF_NOPE" }, Caster = new[] { "EF_NEWFIRE" }, ToTarget = new[] { "EF_MAGNUMBREAK" },
                    Ground = new[] { "EF_BASH" }, Begin = new[] { "EF_NEWFIRE" },
                },
                new RoSkillEffectInfo { SkillId = NewB, IdName = "KO_NEWB", LaunchZcUseSkill = true },
                new RoSkillEffectInfo { SkillId = Hiding, IdName = "TF_HIDING", BeginMotionType = "ST_ATTACK2" },
            };

            var r = Build(client, WithEffects(BaseCsv()), sounds: sounds);
            var db = ToDb(r);

            CollectionAssert.AreEqual(new[] { NewA, NewB }, r.SkillEffectRows.Select(x => x.SkillId).ToArray(), "a line with only a begin motion is no effect row");
            Assert.AreEqual(SkillEffectAnswer.Found, db.GetSkillEffects(NewA, out var row));
            var refs = db.Refs(row).ToArray();
            CollectionAssert.AreEqual(
                new[] { (SkillEffectRole.Target, -1, "EF_NOPE"), (SkillEffectRole.Caster, 500, ""), (SkillEffectRole.ToTarget, 17, ""),
                        (SkillEffectRole.Ground, 16, ""), (SkillEffectRole.Casting, 500, "") },
                refs.Select(x => (x.Role, x.EffectId, x.Given)).ToArray(), "beginEffectID is the Casting role; an unresolved name keeps what was written");
            Assert.IsTrue(refs.All(x => x.Level == 0));
            Assert.AreSame(cue, row.Wave);
            Assert.AreEqual("effect\\bash.wav", row.WaveName);
            Assert.IsTrue(row.TargetWave == null);
            Assert.AreEqual("effect\\nope.wav", row.TargetWaveName);
            Assert.IsFalse(row.LaunchOnUseSkill);
            Assert.AreEqual(DataSource.Data, row.Source);
            Assert.IsFalse(row.ToCheck);

            db.GetSkillEffects(NewB, out var launch);
            Assert.IsTrue(launch.LaunchOnUseSkill);
            Assert.AreEqual(0, launch.RefCount);

            CollectionAssert.AreEqual(new[] { "KO_NEWA Target: EF_NOPE" }, r.Report.Problems("unresolved effect names").ToArray());
            CollectionAssert.AreEqual(new[] { "effect\\nope.wav" }, r.Report.Problems("wavs without a cue").ToArray());
            Assert.AreEqual(4, r.Report.ResolvedEffectRefs);
            Assert.AreEqual(1, r.Report.UnresolvedEffectRefs);
            Assert.AreEqual(0, r.Report.Problems("skill effect ids without an effect entry").Count);
        }

        [Test]
        public void SkillEffects_AuthoredRowReplacesTheDecodedRefs_AndADifferentPairIsAConflict()
        {
            var client = ClientWithEffects();
            client.EffectList = new List<RoSkillEffectInfo>
            {
                new RoSkillEffectInfo { SkillId = Bash, IdName = "SM_BASH", WaveFileName = "effect\\bash.wav", LaunchZcUseSkill = true, Caster = new[] { "EF_BASH" } },
            };
            var csv = WithEffects(BaseCsv()).Add("skill-effects", RoSkillCsv.SkillEffectsHeader, "SM_BASH,Caster,,17,Lead,1");

            var r = Build(client, csv);
            var db = ToDb(r);

            Assert.AreEqual(SkillEffectAnswer.Found, db.GetSkillEffects(Bash, out var row));
            var refs = db.Refs(row).ToArray();
            Assert.AreEqual(1, refs.Length, "the decoded ref is replaced, not added to");
            Assert.AreEqual(17, refs[0].EffectId);
            Assert.AreEqual(DataSource.Lead, row.Source);
            Assert.IsTrue(row.ToCheck);
            Assert.AreEqual("effect\\bash.wav", row.WaveName, "the CSV has no wav columns: the client's stay");
            Assert.IsTrue(row.LaunchOnUseSkill);
            Assert.AreEqual(1, r.Report.Conflicts.Count);
            StringAssert.Contains("SM_BASH", r.Report.Conflicts[0]);
            StringAssert.Contains("Caster:0:17", r.Report.Conflicts[0]);
            StringAssert.Contains("Caster:0:16", r.Report.Conflicts[0]);
        }

        [Test]
        public void SkillEffects_AuthoredEqualToTheDecodedPair_IsNoConflict_EvenWrittenByName()
        {
            var client = ClientWithEffects();
            client.EffectList = new List<RoSkillEffectInfo>
            {
                new RoSkillEffectInfo { SkillId = Bash, IdName = "SM_BASH", Caster = new[] { "EF_BASH" } },
            };
            var csv = WithEffects(BaseCsv()).Add("skill-effects", RoSkillCsv.SkillEffectsHeader, "SM_BASH,Caster,,16,Lead,1");

            var r = Build(client, csv);

            Assert.AreEqual(0, r.Report.Conflicts.Count);
            Assert.AreEqual(16, r.SkillEffectRefs.Single().EffectId);
        }

        [Test]
        public void SkillEffects_NoneIsAnExplicitNoEffect_AndNoneBesideRefsIsListed()
        {
            var csv = WithEffects(BaseCsv()).Add("skill-effects", RoSkillCsv.SkillEffectsHeader,
                "TF_HIDING,none,,,Lead,1",
                "KO_NEWA,Hit,,none,Lead,0",
                "SM_BASH,none,,,Lead,1",
                "SM_BASH,Hit,,16,Lead,1");

            var r = Build(ClientWithEffects(), csv);
            var db = ToDb(r);

            Assert.AreEqual(SkillEffectAnswer.NoEffect, db.GetSkillEffects(Hiding, out var hiding));
            Assert.AreEqual(0, hiding.RefCount);
            Assert.IsTrue(hiding.ToCheck);
            Assert.AreEqual(SkillEffectAnswer.NoEffect, db.GetSkillEffects(NewA, out _), "the effect `none` is the same");
            Assert.AreEqual(SkillEffectAnswer.Found, db.GetSkillEffects(Bash, out var bash), "the refs win over a none row");
            Assert.AreEqual(1, bash.RefCount);
            var listed = r.Report.Problems("skill effects");
            Assert.AreEqual(1, listed.Count);
            StringAssert.Contains("SM_BASH", listed[0]);
            Assert.AreEqual(SkillEffectAnswer.Missing, db.GetSkillEffects(Jyumonji, out _), "no row: missing");
        }

        [Test]
        public void SkillEffects_NonePerRole_LeavesTheOtherRolesAlone_AndOnlyNoneRolesAnswerNoEffect_FR5()
        {
            var csv = WithEffects(BaseCsv()).Add("skill-effects", RoSkillCsv.SkillEffectsHeader,
                "SM_BASH,Caster,,none,Lead,1",
                "SM_BASH,Target,,16,Lead,1",
                "TF_HIDING,Caster,,none,Lead,1",
                "TF_HIDING,Target,,none,Lead,1");

            var r = Build(ClientWithEffects(), csv);
            var db = ToDb(r);

            Assert.AreEqual(SkillEffectAnswer.Found, db.GetSkillEffects(Bash, out var bash));
            CollectionAssert.AreEqual(new[] { (SkillEffectRole.Target, 16) }, db.Refs(bash).Select(x => (x.Role, x.EffectId)).ToArray());
            Assert.AreEqual(SkillEffectAnswer.NoEffect, db.GetSkillEffects(Hiding, out var hiding));
            Assert.AreEqual(0, hiding.RefCount);
            Assert.AreEqual(0, r.Report.Problems("skill effects").Count);
        }

        [Test]
        public void SkillEffects_NoneAndAnEffectInTheSameRole_TheEffectIsUsedAndListed_FR5()
        {
            var csv = WithEffects(BaseCsv()).Add("skill-effects", RoSkillCsv.SkillEffectsHeader,
                "SM_BASH,Hit,,none,Lead,1",
                "SM_BASH,Hit,5,16,Lead,1");

            var r = Build(ClientWithEffects(), csv);

            Assert.AreEqual(16, r.SkillEffectRefs.Single().EffectId);
            Assert.IsFalse(r.SkillEffectRows.Single(x => x.SkillId == Bash).NoEffect);
            StringAssert.Contains("SM_BASH Hit", r.Report.Problems("skill effects").Single());
        }

        [Test]
        public void SkillEffects_AnUnresolvedNameAndAnIdWithoutAnEntry_AreKeptWithGivenAndListedWithCounts()
        {
            var csv = WithEffects(BaseCsv()).Add("skill-effects", RoSkillCsv.SkillEffectsHeader,
                "SM_BASH,Hit,,EF_NOPE,Lead,1",
                "SM_BASH,Hit,,999,Lead,1",
                "SM_BASH,Hit,,49,Lead,1");

            var r = Build(ClientWithEffects(), csv);

            CollectionAssert.AreEqual(
                new[] { (-1, "EF_NOPE"), (999, "999"), (49, "") },
                r.SkillEffectRefs.Select(x => (x.EffectId, x.Given)).ToArray());
            CollectionAssert.AreEqual(new[] { "SM_BASH Hit: EF_NOPE" }, r.Report.Problems("unresolved effect names").ToArray());
            CollectionAssert.AreEqual(new[] { "SM_BASH Hit: effect 999" }, r.Report.Problems("skill effect ids without an effect entry").ToArray());
            Assert.AreEqual(2, r.Report.ResolvedEffectRefs);
            Assert.AreEqual(1, r.Report.UnresolvedEffectRefs);
            StringAssert.Contains("effect refs resolved: 2, unresolved: 1", r.Report.ToText());
        }

        [Test]
        public void SkillEffects_SeveralRefsPerRoleAndPerLevel_AreKeptInFileOrder()
        {
            var csv = WithEffects(BaseCsv()).Add("skill-effects", RoSkillCsv.SkillEffectsHeader,
                "SM_BASH,Hit,0,49,Lead,1",
                "SM_BASH,Hit,5,17,Lead,1",
                "SM_BASH,Caster,,17,Lead,1");

            var r = Build(ClientWithEffects(), csv);
            var db = ToDb(r);

            db.GetSkillEffects(Bash, out var row);
            CollectionAssert.AreEqual(
                new[] { (SkillEffectRole.Hit, (byte)0, 49), (SkillEffectRole.Hit, (byte)5, 17), (SkillEffectRole.Caster, (byte)0, 17) },
                db.Refs(row).Select(x => (x.Role, x.Level, x.EffectId)).ToArray());
        }

        // ---- globals (FR-5) ----

        [Test]
        public void Globals_UnitAuraLockOnCellMarkerAndPerBlow_FillTheAssetContent()
        {
            var csv = WithEffects(BaseCsv()).Add("globals", RoSkillCsv.GlobalsHeader,
                "unit,129,500,Lead,1",
                "unit,130,16,Lead,1",
                "unit,131,EF_NOPE,Lead,1",
                "aura,3,16,Lead,1",
                "aura,1,999,Lead,1",
                "aura,12,16,Lead,1",
                "lockon,,17,Lead,1",
                "cellmarker,,EF_NEWFIRE,Lead,1",
                "perblow,,EF_BASH,Lead,1",
                "perblow-except,TF_HIDING,500,Lead,1",
                "perblow-except,SM_BASH,none,Lead,1",
                "perblow-damagetype,8,,Lead,1",
                "perblow-damagetype,0,,Lead,1");

            var r = Build(ClientWithEffects(), csv);
            var db = ToDb(r);

            Assert.AreEqual(500, db.GroundUnitEffect(129));
            Assert.AreEqual(16, db.GroundUnitEffect(130));
            Assert.AreEqual(-1, db.GroundUnitEffect(131), "a name without an id is no unit entry");
            Assert.AreEqual(-1, db.GroundUnitEffect(999));
            Assert.AreEqual(16, db.CastAura(3));
            Assert.AreEqual(999, db.CastAura(1), "an id without an entry is kept and listed");
            Assert.AreEqual(-1, db.CastAura(4));
            Assert.AreEqual(17, db.LockOnEffect);
            Assert.AreEqual(500, db.CellMarkerEffect);
            Assert.AreEqual(16, db.PerBlow.DefaultEffect);
            CollectionAssert.AreEqual(new[] { Bash, Hiding }, db.PerBlow.ExceptSkills, "ordered by skill id");
            CollectionAssert.AreEqual(new[] { -1, 500 }, db.PerBlow.ExceptEffects, "none is -1");
            CollectionAssert.AreEqual(new byte[] { 0, 8 }, db.PerBlow.DamageTypes);

            Assert.IsTrue(r.Report.Problems("globals").Any(p => p.Contains("12")), "an element outside 0..9 is listed");
            Assert.IsTrue(r.Report.Problems("unresolved effect names").Any(p => p.Contains("EF_NOPE")));
            var noEntry = r.Report.Problems("skill effect ids without an effect entry");
            Assert.AreEqual(1, noEntry.Count, string.Join("; ", noEntry));
            StringAssert.Contains("effect 999", noEntry[0]);
        }

        // FR-5, plan 4.9 (D38): an authored `unit` none is kept as a type without drawing; an unresolved name is not.
        [Test]
        public void Globals_UnitNone_IsKeptAsHidden_AndAnUnresolvedNameIsNot()
        {
            var csv = WithEffects(BaseCsv()).Add("globals", RoSkillCsv.GlobalsHeader,
                "unit,134,none,Lead,1",
                "unit,129,500,Lead,1",
                "unit,131,EF_NOPE,Lead,1");

            var r = Build(ClientWithEffects(), csv);
            var db = ToDb(r);

            Assert.IsTrue(r.GroundUnits.Any(u => u.UnitType == 134 && u.EffectId == -1), "none is stored with effect -1");
            Assert.IsFalse(r.GroundUnits.Any(u => u.UnitType == 131), "a name without an id is no unit entry");
            Assert.AreEqual(-1, db.GroundUnitEffect(134));
            Assert.IsTrue(db.GroundUnitHidden(134));
            Assert.IsFalse(db.GroundUnitHidden(129), "a type with an effect draws it");
            Assert.IsFalse(db.GroundUnitHidden(131));
            Assert.IsFalse(db.GroundUnitHidden(999), "a type without a row keeps the marker");
        }

        // FR-4, plan 4.9 (D39, D40): Loop once reaches the part; an authored id from 100000 is an ordinary entry.
        [Test]
        public void Effects_LoopOnce_ReachesThePart_AndAnIdFrom100000_IsAnEntry()
        {
            var csv = WithEffects(BaseCsv())
                .Add("effects", RoSkillCsv.EffectsHeader,
                    Part("315", "", 0, "Str", "a/315.str", loop: "once"),
                    Part("100001", "", 0, "Str", "a/100001.str"))
                .Add("skill-effects", RoSkillCsv.SkillEffectsHeader, "SM_BASH,Ground,,100001,Lead,1");

            var r = Build(ClientWithEffects(), csv);
            var db = ToDb(r);

            Assert.IsTrue(db.TryGetEffect(315, out var wall));
            var part = db.Parts(wall).ToArray()[0];
            Assert.IsTrue(part.Once);
            Assert.IsFalse(part.Loop);
            Assert.IsTrue(db.TryGetEffect(100001, out _));
            db.GetSkillEffects(Bash, out var row);
            Assert.AreEqual(100001, db.Refs(row).ToArray()[0].EffectId);
            Assert.IsEmpty(r.Report.Problems("skill effect ids without an effect entry"));
        }

        // ---- coverage (FR-5, FR-8, D7) ----

        [Test]
        public void Coverage_CoveredJobsAndServerNpcSkillsNeedARowOrNone_AndASkillUnderTwoJobsCountsUnderEach()
        {
            var client = Client();
            client.TreeByJob = new Dictionary<int, int[]> { [0] = new[] { Basic }, [1] = new[] { Bash, Hiding }, [7] = new[] { Jyumonji, Hiding } };
            var csv = WithEffects(BaseCsv())
                .Add("covered-jobs", RoSkillCsv.CoveredJobsHeader, "JT_SWORDMAN,Lead,1", "JT_KNIGHT,Lead,1", "JT_NOT_A_JOB,Lead,1")
                .Add("skill-effects", RoSkillCsv.SkillEffectsHeader, "SM_BASH,none,,,Lead,1", "NPC_A,Hit,,16,Lead,1");

            var r = Build(client, csv, server: ServerFrom(NpcDb));

            CollectionAssert.AreEqual(
                new[] { "JT_SWORDMAN: TF_HIDING", "JT_KNIGHT: KO_JYUMONJIKIRI", "JT_KNIGHT: TF_HIDING", "NPC_*: NPC_B" },
                r.Report.Problems("skills without an effect row").ToArray());
            Assert.AreEqual(4, r.Report.MissingInCovered);
            Assert.AreEqual(1, r.SkillEffectRows.Count(x => x.NoEffect), "the none rows count as covered");
            Assert.IsTrue(r.Report.Problems("authored rows").Any(p => p.Contains("JT_NOT_A_JOB")), "a covered name that is no decoded job is listed");
            StringAssert.Contains("skills missing in covered jobs and NPC_*: 4", r.Report.ToText());
        }

        [Test]
        public void Coverage_ASkillOnlyAnUncoveredJobListsAnswersMissing_AndIsNotListed()
        {
            var csv = WithEffects(BaseCsv())
                .Add("covered-jobs", RoSkillCsv.CoveredJobsHeader, "JT_SWORDMAN,Lead,1")
                .Add("skill-effects", RoSkillCsv.SkillEffectsHeader, "SM_BASH,none,,,Lead,1", "NPC_A,Hit,,16,Lead,1", "NPC_B,none,,,Lead,1");

            var r = Build(Client(), csv, server: ServerFrom(NpcDb));
            var db = ToDb(r);

            CollectionAssert.AreEqual(new[] { "JT_SWORDMAN: TF_HIDING" }, r.Report.Problems("skills without an effect row").ToArray());
            Assert.AreEqual(1, r.Report.MissingInCovered);
            Assert.AreEqual(SkillEffectAnswer.Missing, db.GetSkillEffects(Jyumonji, out _), "KO_JYUMONJIKIRI is only in the list of the uncovered JT_KNIGHT");
            Assert.AreEqual(SkillEffectAnswer.Missing, db.GetSkillEffects(SvOnly, out _), "a server skill that is not NPC_* needs no row");
            Assert.AreEqual(SkillEffectAnswer.NoEffect, db.GetSkillEffects(NpcB, out _));
            Assert.AreEqual(SkillEffectAnswer.Found, db.GetSkillEffects(NpcA, out _));
        }

        [Test]
        public void Coverage_NothingMissing_ListsNothing()
        {
            var csv = WithEffects(BaseCsv())
                .Add("covered-jobs", RoSkillCsv.CoveredJobsHeader, "JT_NOVICE,Lead,1")
                .Add("skill-effects", RoSkillCsv.SkillEffectsHeader, "NV_BASIC,none,,,Lead,1", "NPC_A,none,,,Lead,1", "NPC_B,none,,,Lead,1");

            var r = Build(Client(), csv, server: ServerFrom(NpcDb));

            Assert.AreEqual(0, r.Report.MissingInCovered);
            Assert.AreEqual(0, r.Report.Problems("skills without an effect row").Count);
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
                .Add("flags", RoSkillCsv.FlagsHeader, "SM_BASH,maybe,,,,,,,,Lead,1")
                .Add("constants", RoSkillCsv.ConstantsHeader, AllConstants());

            var r = Build(Client(), csv, Messages(), Causes());

            Assert.IsTrue(r.Report.Problems("authored rows").Any(p => p.Contains("flags/")), "a malformed cell is listed with its table and file");
            Assert.AreEqual(r.Skills.Length, r.Report.SkillCount);
            Assert.AreEqual(r.Jobs.Length, r.Report.JobCount);
            Assert.AreEqual(r.MotionRows.Length, r.Report.MotionRowCount);
            Assert.AreEqual(r.Messages.Length, r.Report.MessageCount);
            Assert.AreEqual(13, r.Report.ConstantCount);
        }

        [Test]
        public void Report_ToCheckRows_CountsMotionsMessagesConstantsAndHideFlagsMarkedToCheck()
        {
            var csv = BaseCsv()
                .Add("flags", RoSkillCsv.FlagsHeader, "TF_HIDING,1,,,,,,,,Lead,1")
                .Add("constants", RoSkillCsv.ConstantsHeader, AllConstants())
                .Add("refusals", RoSkillCsv.RefusalsHeader, "MONEY,USESKILL_FAIL_MONEY,MSI_SKILL_FAIL_MONEY,Lead,1");

            var r = Build(Client(), csv, Messages(), Causes());

            int expected = 1                                                       // hide flag row
                + 3                                                                // the three default motions (Lead, 1)
                + 4                                                                // client-state rows take the actor-state row's ToCheck (1)
                + 1                                                                // the authored refusal
                + 11;                                                              // constants but TargetCursorAction and AutoCounterMsPerLevel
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

        // FR-8: the listing prints every section in a fixed order with its count, items of several sections, the decode summary.
        [Test]
        public void Report_ToText_SectionsInTheFixedOrderWithTheirCounts_EmptyOnesAtZero()
        {
            var csv = BaseCsv().Add("motions", RoSkillCsv.MotionsHeader, "SM_BASH,player,,,Attack,,,,Lead,1");
            var r = Build(Client(), csv, Messages(), Causes());
            var log = new RoSkillDecodeLog();
            log.Decoded("skillinfolist.lub", 7);
            log.Decoded("skillid.lub", 3);
            log.Missing("jobinheritlist.lub");
            log.Undecodable("skillinfolist.lub", "SM_BASH", "bad cell");
            r.Report.AddDecodeLog(log);

            string[] lines = r.Report.ToText().Split('\n');
            string[] titles =
            {
                "decoded entries per file", "missing client files", "undecodable entries", "skills without an effect row",
                "unresolved effect names", "skill effect ids without an effect entry", "duplicate effect names",
                "effect names without an id", "effect part paths without an asset", "wavs without a cue",
                "actor states without an action", "conflicts", "catalog", "jobs", "motions", "refusals", "constants",
                "skill effects", "globals", "authored rows",
            };
            int last = -1;
            foreach (string title in titles)
            {
                int at = Array.FindIndex(lines, l => l.StartsWith(title + " (", StringComparison.Ordinal));
                Assert.Greater(at, last, "section '" + title + "' is printed after the previous one");
                last = at;
            }

            string text = r.Report.ToText();
            StringAssert.Contains("decoded entries per file (2)\n  skillid.lub: 3\n  skillinfolist.lub: 7\n", text);
            StringAssert.Contains("missing client files (1)\n  jobinheritlist.lub\n", text);
            StringAssert.Contains("undecodable entries (1)\n  skillinfolist.lub|SM_BASH|bad cell\n", text);
            StringAssert.Contains("conflicts (1)\n", text);
            StringAssert.Contains("actor states without an action (1)\n  ST_NINJAREADY\n", text);
            StringAssert.Contains("wavs without a cue (0)\n", text);
            StringAssert.Contains("globals (0)\n", text);
            Assert.IsFalse(text.Contains("\r"));
        }

        [Test]
        public void Report_ToText_TwoBuildsOfTheSameInput_PrintTheSameText()
        {
            string Make()
            {
                var csv = BaseCsv().Add("motions", RoSkillCsv.MotionsHeader, "SM_BASH,player,,,Attack,,,,Lead,1");
                var r = Build(Client(), csv, Messages(), Causes());
                var log = new RoSkillDecodeLog();
                log.Decoded("skillinfolist.lub", 7);
                log.Missing("x.lub");
                r.Report.AddDecodeLog(log);
                return r.Report.ToText();
            }

            Assert.AreEqual(Make(), Make());
        }

        [Test]
        public void Report_ToText_AProblemAddedTwice_AppearsOnce()
        {
            var r = Build(Client(), BaseCsv(), Messages(), Causes());
            var log = new RoSkillDecodeLog();
            log.Missing("x.lub");
            log.Missing("x.lub");
            r.Report.AddDecodeLog(log);
            r.Report.AddDecodeLog(log);
            r.Report.AddProblem("wavs without a cue", "a.wav");
            r.Report.AddProblem("wavs without a cue", "a.wav");
            r.Report.AddConflict("same pair");
            r.Report.AddConflict("same pair");

            string text = r.Report.ToText();

            StringAssert.Contains("missing client files (1)\n  x.lub\n", text);
            StringAssert.Contains("wavs without a cue (1)\n  a.wav\n", text);
            StringAssert.Contains("  same pair\n", text);
            Assert.AreEqual(1, text.Split(new[] { "same pair" }, StringSplitOptions.None).Length - 1);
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

        // ---- provenance for the viewer (FR-9) ----

        [Test]
        public void Provenance_AnAuthoredMotionPointsAtItsFileAndLine_AClientStateMotionAtTheStateRow()
        {
            var csv = BaseCsv().Add("motions", RoSkillCsv.MotionsHeader,
                "TF_HIDING,player,Skill,1,Skill,,,0,Lead,1",
                "SM_BASH,player,Skill,1,Skill,,,0,Lead,1");

            var r = Build(Client(), csv);

            var player = r.Provenance.ForSkill(Bash).Single(a => a.Field == "motion Player");
            Assert.AreEqual("motions/t1.csv", player.File);
            Assert.AreEqual(3, player.Line, "the header is line 1, the second data row line 3");
            Assert.AreEqual("motions/t1.csv:3", player.Where);
            Assert.AreEqual(DataSource.Lead, player.Source);
            var doram = r.Provenance.ForSkill(Bash).Single(a => a.Field == "motion Doram");
            Assert.AreEqual("actor-states/t0.csv", doram.File);
            Assert.AreEqual("client state ST_ATTACK2", doram.Note);
            Assert.AreEqual("motions/t0.csv", r.Provenance.ForMotionDefault(CasterKind.Player).File);
            Assert.AreEqual(2, r.Provenance.ForMotionDefault(CasterKind.Player).Line);
        }

        [Test]
        public void Provenance_AFlagRowHasItsLine_ASkillWithoutAuthoredRowsHasNone()
        {
            var csv = BaseCsv().Add("flags", RoSkillCsv.FlagsHeader, "TF_HIDING,1,,,,,,,,Lead,1");

            var r = Build(Client(), csv);

            var flag = r.Provenance.ForSkill(Hiding).Single(a => a.Field == "flags");
            Assert.AreEqual("flags/t0.csv:2", flag.Where);
            Assert.IsTrue(flag.ToCheck);
            Assert.AreEqual(0, r.Provenance.ForSkill(ServerOnly).Count);
        }

        [Test]
        public void Provenance_AConstantRowHasItsLine()
        {
            string[] lines = AllConstants();
            var csv = BaseCsv().Add("constants", RoSkillCsv.ConstantsHeader, lines);

            var r = Build(Client(), csv);

            int index = Array.FindIndex(lines, l => l.StartsWith("BeforeHitLeadMs"));
            var at = r.Provenance.ForConstant(SkillConstantKey.BeforeHitLeadMs);
            Assert.AreEqual("constants/t0.csv", at.File);
            Assert.AreEqual(index + 2, at.Line);
        }

        [Test]
        public void Provenance_EffectPartRowsAndThePartsWithoutAnAsset()
        {
            var csv = BaseCsv().Add("effects", RoSkillCsv.EffectsHeader,
                Part("16", "EF_BASH", 0, "Str", "a/16.str"), Part("17", "EF_MAGNUMBREAK", 0, "Str", "a/17.str"));

            var missingAll = Build(ClientWithEffects(), csv, exists: k => false);
            var presentAll = Build(ClientWithEffects(), csv, exists: k => true);

            Assert.AreEqual("effects/t0.csv:3", missingAll.Provenance.ForEffect(17).Single().Where);
            Assert.IsTrue(missingAll.Provenance.PartHasNoAsset(0));
            Assert.IsTrue(missingAll.Provenance.PartHasNoAsset(1));
            Assert.IsFalse(presentAll.Provenance.PartHasNoAsset(0));
            Assert.IsFalse(presentAll.Provenance.PartHasNoAsset(1));
        }

        // ---- SPEC-0019 (FR-1, FR-4, FR-6, FR-9): campos novos do catálogo ----

        const string CopyPending = "T1.4: o builder copia os campos e arrays novos (RoSkillDataBuilder)";
        const string CastPending = "T1.4: o builder grava os tempos de conjuração (RoSkillDataBuilder)";

        // Bash: níveis separados, máximo 10, pré-requisito Basic 3, SP por nível; Basic: sem nada disso.
        static RoSkillClientTables ClientWithNewFields()
        {
            var c = Client();
            c.Info = new Dictionary<int, RoSkillInfo>
            {
                [Bash] = new RoSkillInfo
                {
                    MaxLv = 10, Names = new[] { "Bash", "Golpe", "Golpe fuerte", "" }, SeparateLevels = true,
                    Needs = new[] { (Basic, 3), (Hiding, 1) }, SpAmount = new[] { 8, 9, 10 },
                },
                [Basic] = new RoSkillInfo { MaxLv = 9, Names = new[] { "Basic Skill", "Habilidades Basicas", "", "" } },
            };
            return c;
        }

        [Test, Ignore(CopyPending)]
        public void Catalog_CopiesSeparateLevels_MaxLevel_Needs_And_SpFromTheClient()
        {
            var r = Build(ClientWithNewFields(), BaseCsv());

            var bash = Skill(r, Bash);
            Assert.IsTrue(bash.SeparateLevels);
            Assert.AreEqual(10, bash.MaxLevel);
            Assert.AreEqual(2, bash.NeedCount);
            Assert.AreEqual(new SkillPrerequisite { SkillId = Basic, Level = 3 }, r.Prerequisites[bash.FirstNeed]);
            Assert.AreEqual(new SkillPrerequisite { SkillId = Hiding, Level = 1 }, r.Prerequisites[bash.FirstNeed + 1]);
            Assert.AreEqual(3, bash.SpCount);
            CollectionAssert.AreEqual(new[] { 8, 9, 10 }, r.SpAmounts.Skip(bash.FirstSp).Take(bash.SpCount).ToArray());

            var basic = Skill(r, Basic);
            Assert.IsFalse(basic.SeparateLevels);
            Assert.AreEqual(9, basic.MaxLevel);
            Assert.AreEqual(0, basic.NeedCount);
            Assert.AreEqual(0, basic.SpCount);
        }

        [Test, Ignore(CopyPending)]
        public void Catalog_NewFieldsReadBackThroughTheFacade()
        {
            var db = ToDb(Build(ClientWithNewFields(), BaseCsv()));

            var needs = db.PrerequisitesOf(Bash);
            Assert.AreEqual(2, needs.Count);
            Assert.AreEqual(Basic, needs.Array[needs.Offset].SkillId);
            Assert.AreEqual(3, needs.Array[needs.Offset].Level);
            Assert.AreEqual(0, db.PrerequisitesOf(Basic).Count);
            Assert.AreEqual(8, db.SpCost(Bash, 1));
            Assert.AreEqual(10, db.SpCost(Bash, 3));
            Assert.AreEqual(-1, db.SpCost(Bash, 4), "fora de 1..SpCount");
        }

        [Test, Ignore(CopyPending)]
        public void Catalog_AServerOnlySkill_HasNoSpNoNeedsAndNoMaxLevel()
        {
            var r = Build(ClientWithNewFields(), BaseCsv());

            var only = Skill(r, ServerOnly);
            Assert.IsFalse(only.SeparateLevels);
            Assert.AreEqual(0, only.MaxLevel);
            Assert.AreEqual(0, only.NeedCount);
            Assert.AreEqual(0, only.SpCount, "o SP do servidor é só conferência: a skill sem dado do cliente fica sem SP");
            Assert.AreEqual(-1, ToDb(r).SpCost(ServerOnly, 1));
        }

        [Test, Ignore(CopyPending)]
        public void Jobs_SlotsAreCopiedParallelToSkillIdsByJob_AndAJobWithoutSlotsIsMinusOne()
        {
            var client = Client();
            client.TreeSlotsByJob = new Dictionary<int, int[]> { [0] = new[] { 0 }, [1] = new[] { 0, 7 } };   // o job 7 (Knight) não tem slots

            var r = Build(client, BaseCsv());

            Assert.AreEqual(r.SkillIdsByJob.Length, r.SkillSlotsByJob.Length, "paralelo a SkillIdsByJob");
            var db = ToDb(r);
            Assert.IsTrue(db.TryGetJob(1, out var swordman));
            CollectionAssert.AreEqual(new[] { 0, 7 }, db.SlotsOf(swordman).ToArray());
            Assert.IsTrue(db.TryGetJob(7, out var knight));
            CollectionAssert.AreEqual(new[] { -1 }, db.SlotsOf(knight).ToArray());
        }

        // ---- SPEC-0019 FR-10: tempos de conjuração do skill_db.conf, regra Renewal 20/80 ----

        const string CastDb = @"
skill_db: (
{
	Id: 5
	Name: ""SM_BASH""
	MaxLevel: 2
	CastTime: 1000
}, {
	Id: 2000
	Name: ""LG_EXEEDBREAK""
	MaxLevel: 2
	CastTime: {
		Lv1: 500
		Lv2: 1000
	}
	FixedCastTime: 0
}, {
	Id: 2052
	Name: ""GD_EMERGENCYCALL""
	MaxLevel: 2
	CastTime: 1000
	FixedCastTime: -1
}, {
	Id: 3000
	Name: ""KO_JYUMONJIKIRI""
	MaxLevel: 2
	CastTime: 800
	FixedCastTime: 200
	AfterCastActDelay: 1000
	CoolDown: 3000
}, {
	Id: 4000
	Name: ""SV_ONLY""
	MaxLevel: 2
}
)
";

        static SkillCastTime[] Casts(RoSkillDataResult r, SkillRecord s) => r.CastTimes.Skip(s.FirstCast).Take(s.CastCount).ToArray();

        [Test, Ignore(CastPending)]
        public void Cast_FixedZeroOrAbsent_IsTwentyPercentFixedAndEightyVariable()
        {
            Assert.IsTrue(RoSkillDb.TryRead(CastDb, out var server, out var reason), reason);
            var r = Build(Client(), BaseCsv(), server: server);

            // Bash: FixedCastTime ausente; Exceed Break: FixedCastTime 0 explícito, CastTime por nível.
            CollectionAssert.AreEqual(
                new[] { new SkillCastTime { Fixed = 200, Variable = 800 }, new SkillCastTime { Fixed = 200, Variable = 800 } },
                Casts(r, Skill(r, Bash)));
            CollectionAssert.AreEqual(
                new[] { new SkillCastTime { Fixed = 100, Variable = 400 }, new SkillCastTime { Fixed = 200, Variable = 800 } },
                Casts(r, Skill(r, ExceedBreak)));
        }

        [Test, Ignore(CastPending)]
        public void Cast_NegativeFixed_IsZeroFixedAndTheWholeCastTimeVariable()
        {
            Assert.IsTrue(RoSkillDb.TryRead(CastDb, out var server, out var reason), reason);
            var r = Build(Client(), BaseCsv(), server: server);

            CollectionAssert.AreEqual(
                new[] { new SkillCastTime { Fixed = 0, Variable = 1000 }, new SkillCastTime { Fixed = 0, Variable = 1000 } },
                Casts(r, Skill(r, EmergencyCall)));
        }

        [Test, Ignore(CastPending)]
        public void Cast_ExplicitFixed_KeepsItAndAddsAfterCastAndCooldown()
        {
            Assert.IsTrue(RoSkillDb.TryRead(CastDb, out var server, out var reason), reason);
            var r = Build(Client(), BaseCsv(), server: server);

            var expected = new SkillCastTime { Fixed = 200, Variable = 800, AfterCast = 1000, Cooldown = 3000 };
            CollectionAssert.AreEqual(new[] { expected, expected }, Casts(r, Skill(r, Jyumonji)));
        }

        [Test, Ignore(CastPending)]
        public void Cast_ASkillOutsideTheDbOrWithoutTheFields_HasNoData()
        {
            Assert.IsTrue(RoSkillDb.TryRead(CastDb, out var server, out var reason), reason);
            var r = Build(Client(), BaseCsv(), server: server);
            var db = ToDb(r);

            Assert.AreEqual(0, Skill(r, Hiding).CastCount, "fora do db");
            Assert.AreEqual(0, Skill(r, ServerOnly).CastCount, "no db, sem os campos");
            Assert.AreEqual(0, db.CastTimesOf(Hiding).Count);
            Assert.AreEqual(2, db.CastTimesOf(Bash).Count);
        }

        // ---- SPEC-0019 §4.1: seções de conferência cliente × servidor da listagem ----

        const string SpSection = "SP cliente × servidor";
        const string NeedSection = "Pré-requisitos cliente × servidor";

        const string SpDb = @"
skill_db: (
{
	Id: 5
	Name: ""SM_BASH""
	MaxLevel: 3
	Requirements: {
		SPCost: {
			Lv1: 8
			Lv2: 12
			Lv3: 10
		}
	}
}, {
	Id: 1
	Name: ""NV_BASIC""
	MaxLevel: 2
	Requirements: {
		SPCost: 0
	}
}
)
";

        [Test, Ignore("T1.4: seção \"SP cliente × servidor\" da listagem (RoSkillDataBuilder)")]
        public void SpSection_ListsOnlyTheSkillsAndLevelsWhereClientAndServerDiffer()
        {
            Assert.IsTrue(RoSkillDb.TryRead(SpDb, out var server, out var reason), reason);
            var client = ClientWithNewFields();   // Bash: 8, 9, 10; Basic: sem SpAmount

            var r = Build(client, BaseCsv(), server: server);

            var listed = r.Report.Problems(SpSection);
            Assert.AreEqual(1, listed.Count, string.Join("; ", listed));
            StringAssert.Contains("SM_BASH", listed[0]);
            StringAssert.Contains("12", listed[0], "o valor do servidor no nível 2");
            StringAssert.Contains("9", listed[0], "o valor do cliente no nível 2");
        }

        [Test, Ignore("T1.4: seção \"SP cliente × servidor\" da listagem (RoSkillDataBuilder)")]
        public void SpSection_WithoutServerSpOrWithoutClientSp_ListsNothing()
        {
            var r = Build(ClientWithNewFields(), BaseCsv());   // o Server() de teste não tem SPCost

            Assert.AreEqual(0, r.Report.Problems(SpSection).Count);
        }

        const string TreeConf = @"
Swordsman: {
	inherit: ( ""Novice"" );

	skills: {
		SM_BASH: 10
		TF_HIDING: {
			MaxLevel: 10
			SM_BASH: 5
		}
	}
}
";

        // O job do cliente é JT_SWORDMAN (id 1) com Bash e Hiding; Hiding diverge no pré-requisito (3 contra 5) e no máximo (9 contra 10).
        static RoSkillClientTables ClientForTreeCheck(int hidingNeedLevel, int hidingMax)
        {
            var c = Client();
            c.Info = new Dictionary<int, RoSkillInfo>
            {
                [Bash] = new RoSkillInfo { MaxLv = 10, Names = new[] { "Bash", "", "", "" } },
                [Hiding] = new RoSkillInfo { MaxLv = hidingMax, Names = new[] { "Hiding", "", "", "" }, Needs = new[] { (Bash, hidingNeedLevel) } },
            };
            return c;
        }

        [Test, Ignore("T1.4: seção \"Pré-requisitos cliente × servidor\" da listagem (RoSkillDataBuilder)")]
        public void NeedSection_ListsADifferentNeedLevelAndADifferentMaxLevel()
        {
            Assert.IsTrue(RoSkillTreeDb.TryRead(TreeConf, out var tree, out var reason), reason);

            var r = Build(ClientForTreeCheck(hidingNeedLevel: 3, hidingMax: 9), BaseCsv(), tree: tree);

            var listed = r.Report.Problems(NeedSection);
            Assert.AreEqual(2, listed.Count, string.Join("; ", listed));
            Assert.IsTrue(listed.All(p => p.Contains("TF_HIDING")), string.Join("; ", listed));
        }

        [Test, Ignore("T1.4: seção \"Pré-requisitos cliente × servidor\" da listagem (RoSkillDataBuilder)")]
        public void NeedSection_IsEmptyWhenClientAndServerAgree_AndWithoutTheTreeDb()
        {
            Assert.IsTrue(RoSkillTreeDb.TryRead(TreeConf, out var tree, out var reason), reason);

            var agree = Build(ClientForTreeCheck(hidingNeedLevel: 5, hidingMax: 10), BaseCsv(), tree: tree);
            var without = Build(ClientForTreeCheck(hidingNeedLevel: 3, hidingMax: 9), BaseCsv());

            Assert.AreEqual(0, agree.Report.Problems(NeedSection).Count);
            Assert.AreEqual(0, without.Report.Problems(NeedSection).Count, "sem o skill_tree.conf: seção vazia, sem erro");
        }
    }
}
