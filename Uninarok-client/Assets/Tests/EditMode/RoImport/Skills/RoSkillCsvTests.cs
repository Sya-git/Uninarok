using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>FR-2..FR-5, FR-7, FR-8: the authored CSV reader over in-memory text (one case reads a temporary folder on disk).</summary>
    public class RoSkillCsvTests
    {
        // In-memory source. ListFiles returns the files in the order they were added, on purpose: the reader must sort ordinally.
        sealed class MemSource : IRoSkillCsvSource
        {
            readonly Dictionary<string, List<KeyValuePair<string, string>>> _folders = new Dictionary<string, List<KeyValuePair<string, string>>>();

            public MemSource Add(string folder, string file, params string[] lines)
            {
                if (!_folders.TryGetValue(folder, out var list)) _folders[folder] = list = new List<KeyValuePair<string, string>>();
                list.Add(new KeyValuePair<string, string>(file, string.Join("\n", lines)));
                return this;
            }

            public IReadOnlyList<string> ListFiles(string folder)
            {
                return _folders.TryGetValue(folder, out var list) ? list.Select(p => p.Key).ToList() : new List<string>();
            }

            public string ReadText(string folder, string file)
            {
                return _folders[folder].First(p => p.Key == file).Value;
            }
        }

        static string H(string[] header) { return string.Join(",", header); }

        static List<RoSkillCsvIssue> NewIssues() { return new List<RoSkillCsvIssue>(); }

        // ---- header, comments, trimming ----

        [Test]
        public void WrongHeader_OneIssuePerFile_FileSkipped_OtherFileRead()
        {
            var src = new MemSource()
                .Add("covered-jobs", "a.csv", "# comment", "Job,Source,Check,Note", "JT_A,Data,1", "JT_B,Data,1")
                .Add("covered-jobs", "b.csv", H(RoSkillCsv.CoveredJobsHeader), "JT_C,Data,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadCoveredJobs(src, issues);

            CollectionAssert.AreEqual(new[] { "JT_C" }, rows.Select(r => r.Job).ToArray());
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual("a.csv", issues[0].File);
            Assert.AreEqual(2, issues[0].Line, "the header is the first line that is neither a comment nor blank");
            Assert.AreEqual("covered-jobs", issues[0].Table);
        }

        [Test]
        public void EveryTable_HasItsFixedHeader()
        {
            // The header is part of the format (plan 4.4): a changed column name must not be read as data.
            Assert.AreEqual("Skill,HideName,HideCastBar,HideCastAura,Guild,FreeCastNormal,FreeCastReduced,HealAmount,NameOnUse,Source,ToCheck,Note", H(RoSkillCsv.FlagsHeader));
            Assert.AreEqual("Skill,Caster,Cast,CastFrozen,Use,SliceFirst,SliceCount,FastMove,Source,ToCheck,Note", H(RoSkillCsv.MotionsHeader));
            Assert.AreEqual("Effect,Name,Part,Kind,Asset,Wav,DelayMs,DurationMs,Loop,Duplicates,IntervalMs,Attached,Height,Scale,Direction,Source,ToCheck,Note", H(RoSkillCsv.EffectsHeader));
            Assert.AreEqual("Skill,Role,Level,Effect,Source,ToCheck,Note", H(RoSkillCsv.SkillEffectsHeader));
            Assert.AreEqual("Kind,Key,Effect,Source,ToCheck,Note", H(RoSkillCsv.GlobalsHeader));
            Assert.AreEqual("Cause,HerculesName,MsiKey,Source,ToCheck,Note", H(RoSkillCsv.RefusalsHeader));
            Assert.AreEqual("Key,Value,Unit,Source,ToCheck,Note", H(RoSkillCsv.ConstantsHeader));
            Assert.AreEqual("State,Action,Source,ToCheck,Note", H(RoSkillCsv.ActorStatesHeader));
            Assert.AreEqual("Effect,Family,Reference,Source,ToCheck,Note", H(RoSkillCsv.FamiliesHeader));

            var src = new MemSource().Add("flags", "x.csv", "Skill,Source,ToCheck", "SM_BASH,Data,1");
            var issues = NewIssues();
            Assert.AreEqual(0, RoSkillCsv.ReadFlags(src, issues).Count);
            Assert.AreEqual(1, issues.Count);
        }

        [Test]
        public void CommentsAndBlankLinesIgnored_CellsTrimmed_CrLfAccepted()
        {
            var src = new MemSource().Add("covered-jobs", "a.csv",
                "# a comment\r", "\r", "   # an indented comment", "  Job , Source , ToCheck , Note \r", "", "  JT_NOVICE , Data , 1 ,  hello world  \r");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadCoveredJobs(src, issues);

            Assert.AreEqual(0, issues.Count);
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("JT_NOVICE", rows[0].Job);
            Assert.AreEqual("hello world", rows[0].Note);
            Assert.AreEqual("a.csv", rows[0].File);
            Assert.AreEqual(6, rows[0].Line);
        }

        // ---- Source, ToCheck, Note ----

        [Test]
        public void SourceAndToCheck_AreRequiredAndValidated()
        {
            var src = new MemSource().Add("covered-jobs", "a.csv", H(RoSkillCsv.CoveredJobsHeader),
                "JT_A,,1",          // line 2: Source empty
                "JT_B,Data,",       // line 3: ToCheck empty
                "JT_C,Mystery,1",   // line 4: Source not an enum name
                "JT_D,Data,2",      // line 5: ToCheck not 1|0
                "JT_E,0,1",         // line 6: a number is not a Source
                "JT_F,Server,0");   // line 7: fine
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadCoveredJobs(src, issues);

            CollectionAssert.AreEqual(new[] { "JT_F" }, rows.Select(r => r.Job).ToArray());
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6 }, issues.Select(i => i.Line).ToArray());
            Assert.IsTrue(issues.All(i => i.File == "a.csv" && i.Table == "covered-jobs"));
            Assert.AreEqual(DataSource.Server, rows[0].Source);
            Assert.IsFalse(rows[0].ToCheck);
        }

        [Test]
        public void AllFourSources_AreAccepted_CaseInsensitive()
        {
            var src = new MemSource().Add("covered-jobs", "a.csv", H(RoSkillCsv.CoveredJobsHeader),
                "A,Data,1", "B,server,1", "C,LEAD,1", "D,Unknown,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadCoveredJobs(src, issues);
            Assert.AreEqual(0, issues.Count);
            CollectionAssert.AreEqual(new[] { DataSource.Data, DataSource.Server, DataSource.Lead, DataSource.Unknown }, rows.Select(r => r.Source).ToArray());
        }

        [Test]
        public void Note_IsOptional()
        {
            var src = new MemSource().Add("covered-jobs", "a.csv", H(RoSkillCsv.CoveredJobsHeader),
                "JT_A,Lead,1", "JT_B,Lead,0,a note", "JT_C,Lead,1,");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadCoveredJobs(src, issues);

            Assert.AreEqual(0, issues.Count);
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual(string.Empty, rows[0].Note);
            Assert.IsTrue(rows[0].ToCheck);
            Assert.AreEqual("a note", rows[1].Note);
            Assert.IsFalse(rows[1].ToCheck);
            Assert.AreEqual(DataSource.Lead, rows[1].Source);
            Assert.AreEqual(string.Empty, rows[2].Note);
        }

        [Test]
        public void WrongCellCount_IsListed_AndRowSkipped()
        {
            var src = new MemSource().Add("covered-jobs", "a.csv", H(RoSkillCsv.CoveredJobsHeader),
                "JT_A,Data",                  // too few
                "JT_B,Data,1,note,extra",     // a comma inside a cell is not allowed
                "JT_C,Data,1,note");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadCoveredJobs(src, issues);

            CollectionAssert.AreEqual(new[] { "JT_C" }, rows.Select(r => r.Job).ToArray());
            CollectionAssert.AreEqual(new[] { 2, 3 }, issues.Select(i => i.Line).ToArray());
        }

        // ---- skill and effect notations ----

        [Test]
        public void Skill_AsIdName_Number_Or_Range()
        {
            var src = new MemSource().Add("flags", "a.csv", H(RoSkillCsv.FlagsHeader),
                "SM_BASH,1,,,,,,,,Data,0",
                "134,,0,,,,,,,Lead,1,n",
                "5401-5507,,,1,,,,,,Data,0");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadFlags(src, issues);

            Assert.AreEqual(0, issues.Count, string.Join("; ", issues));
            Assert.AreEqual(3, rows.Count);

            Assert.IsTrue(rows[0].Skill.IsName);
            Assert.AreEqual("SM_BASH", rows[0].Skill.Text);
            Assert.AreEqual(true, rows[0].HideName);
            Assert.IsNull(rows[0].HideCastBar, "empty = not given");
            Assert.IsNull(rows[0].Guild);

            Assert.IsTrue(rows[1].Skill.IsNumber);
            Assert.AreEqual(134, rows[1].Skill.First);
            Assert.AreEqual(false, rows[1].HideCastBar);
            Assert.AreEqual("n", rows[1].Note);

            Assert.IsTrue(rows[2].Skill.IsRange);
            Assert.AreEqual(5401, rows[2].Skill.First);
            Assert.AreEqual(5507, rows[2].Skill.Last);
            Assert.AreEqual(true, rows[2].HideCastAura);
        }

        [Test]
        public void Skill_Malformed_IsListedWithFileAndLine()
        {
            var src = new MemSource().Add("flags", "f.csv", H(RoSkillCsv.FlagsHeader),
                "5507-5401,1,,,,,,,,Data,0",    // line 2: descending range
                "SM BASH,1,,,,,,,,Data,0",      // line 3: a space
                "12-,1,,,,,,,,Data,0",          // line 4: open range
                ",1,,,,,,,,Data,0",             // line 5: no skill
                "SM_BASH,2,,,,,,,,Data,0",      // line 6: bool must be 1|0
                "SM_BASH,1,,,,,,,,Data,0");     // line 7: fine
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadFlags(src, issues);

            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(7, rows[0].Line);
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6 }, issues.Select(i => i.Line).ToArray());
            Assert.IsTrue(issues.All(i => i.File == "f.csv"));
        }

        [Test]
        public void SkillEffects_EffectAsNumberOrEfName_RoleAsNameOrNone_RepeatedRolesKept()
        {
            var src = new MemSource().Add("skill-effects", "a.csv", H(RoSkillCsv.SkillEffectsHeader),
                "SM_BASH,Hit,,16,Lead,1",
                "SM_BASH,caster,,EF_BEGINSPELL,Lead,1,note",
                "SM_MAGNUM,Hit,5,49,Lead,1",
                "SM_MAGNUM,Hit,5,17,Lead,1",
                "SM_SOMETHING,none,,,Lead,1",
                "12,ToTarget,2,EF_NONE,Server,0");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadSkillEffects(src, issues);

            Assert.AreEqual(0, issues.Count, string.Join("; ", issues));
            Assert.AreEqual(6, rows.Count, "several rows per skill and role are allowed: no uniqueness here");

            Assert.IsTrue(rows[0].Effect.IsNumber);
            Assert.AreEqual(16, rows[0].Effect.Number);
            Assert.AreEqual(SkillEffectRole.Hit, rows[0].Role);
            Assert.AreEqual(0, rows[0].Level, "empty level = every level");

            Assert.IsTrue(rows[1].Effect.IsName);
            Assert.AreEqual("EF_BEGINSPELL", rows[1].Effect.Text);
            Assert.AreEqual(SkillEffectRole.Caster, rows[1].Role);

            Assert.AreEqual(5, rows[2].Level);
            Assert.AreEqual(49, rows[2].Effect.Number);
            Assert.AreEqual(17, rows[3].Effect.Number);

            Assert.IsTrue(rows[4].NoEffect);
            Assert.IsNull(rows[4].Effect);

            Assert.IsTrue(rows[5].Skill.IsNumber);
            Assert.AreEqual(SkillEffectRole.ToTarget, rows[5].Role);
        }

        [Test]
        public void SkillEffects_FirstHitAndInterrupted_AreRoles_AndTakeNonePerRole() // FR-5, D44, D45
        {
            var src = new MemSource().Add("skill-effects", "a.csv", H(RoSkillCsv.SkillEffectsHeader),
                "KN_PIERCE,FirstHit,,0,Lead,1",
                "KN_AUTOCOUNTER,interrupted,,131,Lead,1",
                "KN_PIERCE,FirstHit,,none,Lead,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadSkillEffects(src, issues);

            Assert.AreEqual(0, issues.Count, string.Join("; ", issues));
            CollectionAssert.AreEqual(new[] { SkillEffectRole.FirstHit, SkillEffectRole.Interrupted, SkillEffectRole.FirstHit },
                rows.Select(r => r.Role).ToArray());
            Assert.AreEqual(0, rows[0].Effect.Number);
            Assert.AreEqual(131, rows[1].Effect.Number);
            Assert.IsTrue(rows[2].Effect.IsNone, "none por papel");
            Assert.IsFalse(rows[2].NoEffect, "none por papel não é a skill sem efeito");
        }

        [Test]
        public void SkillEffects_Struck_IsARole_AndTakesNone() // FR-5, D50
        {
            var src = new MemSource().Add("skill-effects", "a.csv", H(RoSkillCsv.SkillEffectsHeader),
                "KN_BRANDISHSPEAR,Struck,,70,Lead,1",
                "KN_BRANDISHSPEAR,struck,,none,Lead,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadSkillEffects(src, issues);

            Assert.AreEqual(0, issues.Count, string.Join("; ", issues));
            CollectionAssert.AreEqual(new[] { SkillEffectRole.Struck, SkillEffectRole.Struck }, rows.Select(r => r.Role).ToArray());
            Assert.AreEqual(70, rows[0].Effect.Number);
            Assert.IsTrue(rows[1].Effect.IsNone);
        }

        [Test]
        public void Flags_NameOnUse_IsItsOwnColumn() // FR-2, D47
        {
            var src = new MemSource().Add("flags", "a.csv", H(RoSkillCsv.FlagsHeader),
                "KN_BRANDISHSPEAR,,1,1,,,,,1,Lead,1",
                "SM_BASH,,,,,,,,0,Lead,1",
                "SM_MAGNUM,1,,,,,,,,Lead,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadFlags(src, issues);

            Assert.AreEqual(0, issues.Count, string.Join("; ", issues));
            Assert.AreEqual(true, rows[0].NameOnUse);
            Assert.AreEqual(true, rows[0].HideCastBar);
            Assert.IsNull(rows[0].HealAmount);
            Assert.AreEqual(false, rows[1].NameOnUse);
            Assert.IsNull(rows[2].NameOnUse, "vazio = não dado");
        }

        [Test]
        public void SkillEffects_Malformed_EachBadCellListed_RowSkipped()
        {
            var src = new MemSource().Add("skill-effects", "s.csv", H(RoSkillCsv.SkillEffectsHeader),
                "SM_X,Hit,,BASH,Lead,1",      // 2: effect neither a number nor EF_*
                "SM_X,Zap,,16,Lead,1",        // 3: unknown role
                "SM_X,Hit,300,16,Lead,1",     // 4: level over a byte
                "SM_X,7,,16,Lead,1",          // 5: a number is not a role
                "SM_X,Hit,,-3,Lead,1",        // 6: negative effect
                "bad name,Hit,,16,Lead,1",    // 7: bad skill
                "SM_X,Hit,,,Lead,1",          // 8: effect required unless the role is none
                "SM_X,Hit,,16,Lead,1");       // 9: fine
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadSkillEffects(src, issues);

            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(9, rows[0].Line);
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6, 7, 8 }, issues.Select(i => i.Line).ToArray());
            StringAssert.Contains("Effect", issues[0].Message);
            StringAssert.Contains("Role", issues[1].Message);
            StringAssert.Contains("Level", issues[2].Message);
        }

        // ---- other tables ----

        [Test]
        public void Motions_ParseAllColumns_DefaultSkill_AndCasterNames()
        {
            var src = new MemSource().Add("motions", "m.csv", H(RoSkillCsv.MotionsHeader),
                "SM_BASH,player,Skill,1,,2,3,0,Lead,1,n",
                "default,monster,Attack,,Skill,,,1,Lead,1",
                "SM_BASH,ALL,,,,,,,Data,0");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadMotions(src, issues);

            Assert.AreEqual(0, issues.Count, string.Join("; ", issues));
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual(RoMotionCaster.Player, rows[0].Caster);
            Assert.AreEqual(SkillAction.Skill, rows[0].Cast);
            Assert.AreEqual(true, rows[0].CastFrozen);
            Assert.IsNull(rows[0].Use);
            Assert.AreEqual((byte)2, rows[0].SliceFirst);
            Assert.AreEqual((byte)3, rows[0].SliceCount);
            Assert.AreEqual(false, rows[0].FastMove);

            Assert.AreEqual("default", rows[1].Skill.Text);
            Assert.AreEqual(RoMotionCaster.Monster, rows[1].Caster);
            Assert.AreEqual(SkillAction.Attack, rows[1].Cast);
            Assert.AreEqual(SkillAction.Skill, rows[1].Use);
            Assert.IsNull(rows[1].CastFrozen);
            Assert.AreEqual(true, rows[1].FastMove);

            Assert.AreEqual(RoMotionCaster.All, rows[2].Caster);
            Assert.IsNull(rows[2].Cast);
            Assert.IsNull(rows[2].SliceCount);
        }

        [Test]
        public void MalformedCell_IsListedWithFileAndLine_AndTheRowIsSkipped()
        {
            var src = new MemSource().Add("motions", "m.csv", H(RoSkillCsv.MotionsHeader),
                "SM_A,player,Skill,,,,,,Lead,1",
                "SM_B,player,Dance,,,,,,Lead,1",     // line 3: Cast is not a SkillAction
                "SM_C,dragon,Skill,,,,,,Lead,1",     // line 4: Caster
                "SM_D,player,,,,x,,,Lead,1",         // line 5: SliceFirst
                "SM_E,player,,,,,256,,Lead,1",       // line 6: SliceCount over a byte
                "SM_F,player,,maybe,,,,,Lead,1",     // line 7: CastFrozen
                "SM_G,player,Attack1,,,,,,Lead,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadMotions(src, issues);

            CollectionAssert.AreEqual(new[] { "SM_A", "SM_G" }, rows.Select(r => r.Skill.Text).ToArray());
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6, 7 }, issues.Select(i => i.Line).ToArray());
            Assert.IsTrue(issues.All(i => i.File == "m.csv" && i.Table == "motions"));
            StringAssert.Contains("Cast", issues[0].Message);
            StringAssert.Contains("Dance", issues[0].Message);
            StringAssert.Contains("m.csv:3", issues[0].ToString());
        }

        [Test]
        public void Effects_ParseAllColumns()
        {
            var src = new MemSource().Add("effects", "e.csv", H(RoSkillCsv.EffectsHeader),
                "16,EF_BASH,0,Str,effect/bash.str,bash.wav,300,2000,1,2,100,0,1.5,0.5,CasterFacing,Lead,1,n",
                "EF_FIREBOLT,,1,Quad,texture/effect/_authored/x/0.quad,,,,,,,,,,,Lead,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadEffects(src, issues);

            Assert.AreEqual(0, issues.Count, string.Join("; ", issues));
            Assert.AreEqual(2, rows.Count);
            var a = rows[0];
            Assert.AreEqual(16, a.Effect.Number);
            Assert.AreEqual("EF_BASH", a.Name);
            Assert.AreEqual(0, a.Part);
            Assert.AreEqual(EffectPartKind.Str, a.Kind);
            Assert.AreEqual("effect/bash.str", a.Asset);
            Assert.AreEqual("bash.wav", a.Wav);
            Assert.AreEqual(300, a.DelayMs);
            Assert.AreEqual(2000, a.DurationMs);
            Assert.AreEqual(true, a.Loop);
            Assert.AreEqual((byte)2, a.Duplicates);
            Assert.AreEqual(100, a.IntervalMs);
            Assert.AreEqual(false, a.Attached);
            Assert.AreEqual(1.5f, a.Height);
            Assert.AreEqual(0.5f, a.Scale);
            Assert.AreEqual(EffectDirection.CasterFacing, a.Direction);

            var b = rows[1];
            Assert.IsTrue(b.Effect.IsName);
            Assert.AreEqual(EffectPartKind.Quad, b.Kind);
            Assert.IsNull(b.DelayMs);
            Assert.IsNull(b.Direction);
            Assert.IsNull(b.Scale);
        }

        // SPEC-0014 FR-4, plano 4.9 (D39): a coluna Loop aceita `once` (parte que toca uma vez numa unidade de chão).
        [Test]
        public void Effects_LoopOnce_IsAccepted_AndOtherWordsFail()
        {
            var src = new MemSource().Add("effects", "e.csv", H(RoSkillCsv.EffectsHeader),
                "315,,0,Str,texture/effect/safetywall.str,ef_glasswall.wav,,,once,,,,,,,Lead,1",
                "315,,1,Procedural,texture/effect/x.proc,,,,ONCE,,,,,,,Lead,1",
                "316,,0,Str,texture/effect/a.str,,,,1,,,,,,,Lead,1",
                "317,,0,Str,texture/effect/a.str,,,,twice,,,,,,,Lead,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadEffects(src, issues);

            Assert.AreEqual(3, rows.Count);
            Assert.IsTrue(rows[0].Once);
            Assert.AreEqual(false, rows[0].Loop, "once is not a loop");
            Assert.IsTrue(rows[1].Once, "the word is case-insensitive");
            Assert.IsFalse(rows[2].Once);
            Assert.AreEqual(true, rows[2].Loop);
            Assert.AreEqual(1, issues.Count, string.Join("; ", issues));
            StringAssert.Contains("once", issues[0].Message, "the message names the accepted word");
        }

        // SPEC-0014 FR-11, plan 4.1 (D14): Kind Ring e aceito; Source Imported so vem da importacao.
        [Test]
        public void Effects_KindRing_Accepted_SourceImported_Refused()
        {
            var src = new MemSource().Add("effects", "e.csv", H(RoSkillCsv.EffectsHeader),
                "16,EF_BASH,0,Ring" + ",,,," + ",,,," + ",,,," + "Lead,1,");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadEffects(src, issues);
            Assert.AreEqual(0, issues.Count, string.Join("; ", issues));
            Assert.AreEqual(EffectPartKind.Ring, rows[0].Kind);

            var imported = NewIssues();
            RoSkillCsv.ReadCoveredJobs(new MemSource().Add("covered-jobs", "a.csv", H(RoSkillCsv.CoveredJobsHeader),
                "JT_A,Imported,1"), imported);
            Assert.AreEqual(1, imported.Count, string.Join("; ", imported));
            Assert.AreEqual(2, imported[0].Line);
        }

        [Test]
        public void Effects_BadKindPartOrNumber_Listed()
        {
            var src = new MemSource().Add("effects", "e.csv", H(RoSkillCsv.EffectsHeader),
                "16,,0,Blob,,,,,,,,,,,,Lead,1",     // 2: kind
                "16,,x,Str,,,,,,,,,,,,Lead,1",       // 3: part
                "16,,0,Str,,,abc,,,,,,,,,Lead,1",    // 4: delay
                "16,,0,Str,,,,,,,,,tall,,,Lead,1",   // 5: height
                "16,,0,Str,,,,,,,,,,,Sideways,Lead,1", // 6: direction
                "16,,0,Str,,,,,,,,,,,,Lead,1");      // 7: fine
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadEffects(src, issues);

            Assert.AreEqual(1, rows.Count);
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6 }, issues.Select(i => i.Line).ToArray());
        }

        [Test]
        public void Globals_Kinds_Keys_AndEffects()
        {
            var src = new MemSource().Add("globals", "g.csv", H(RoSkillCsv.GlobalsHeader),
                "unit,3,EF_FIREWALL,Lead,1",
                "aura,2,45,Lead,1",
                "lockon,,100,Lead,1",
                "cellmarker,,101,Lead,1",
                "perblow,,16,Lead,1",
                "perblow-except,SM_MAGNUM,none,Lead,1",
                "perblow-damagetype,8,,Lead,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadGlobals(src, issues);

            Assert.AreEqual(0, issues.Count, string.Join("; ", issues));
            Assert.AreEqual(7, rows.Count);
            Assert.AreEqual("unit", rows[0].Kind);
            Assert.AreEqual(3, rows[0].KeyNumber);
            Assert.AreEqual("EF_FIREWALL", rows[0].Effect.Text);
            Assert.AreEqual(2, rows[1].KeyNumber);
            Assert.AreEqual(string.Empty, rows[2].Key);
            Assert.AreEqual(16, rows[4].Effect.Number);
            Assert.AreEqual("SM_MAGNUM", rows[5].KeySkill.Text);
            Assert.IsTrue(rows[5].Effect.IsNone);
            Assert.AreEqual(8, rows[6].KeyNumber);
            Assert.IsNull(rows[6].Effect);
        }

        [Test]
        public void Globals_BadKindKeyOrEffect_Listed()
        {
            var src = new MemSource().Add("globals", "g.csv", H(RoSkillCsv.GlobalsHeader),
                "ground,3,16,Lead,1",        // 2: unknown kind
                "unit,abc,16,Lead,1",        // 3: key must be a number
                "unit,3,,Lead,1",            // 4: effect required
                "perblow,,fire,Lead,1",      // 5: effect neither number nor EF_*
                "unit,3,16,Lead,1");         // 6
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadGlobals(src, issues);

            Assert.AreEqual(1, rows.Count);
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5 }, issues.Select(i => i.Line).ToArray());
        }

        [Test]
        public void ActorStates_Refusals_Constants()
        {
            var src = new MemSource()
                .Add("actor-states", "s.csv", H(RoSkillCsv.ActorStatesHeader), "ST_SITTING,Idle,Lead,1", "ST_BAD,Dance,Lead,1", "ST_NUM,3,Lead,1")
                .Add("refusals", "r.csv", H(RoSkillCsv.RefusalsHeader), "MONEY,USESKILL_FAIL_MONEY,MSI_SKILL_FAIL_MONEY,Lead,1", "SP,,,Data,0")
                .Add("constants", "c.csv", H(RoSkillCsv.ConstantsHeader),
                    "BeforeHitLeadMs,200,ms,Lead,1", "CastBarFill,#40C040FF,color,Unknown,1", "CastBarWidth,wide,px,Lead,1", "CastBarColour,1,px,Lead,1", "SkillNameSeconds,#40C040,s,Lead,1");
            var issues = NewIssues();

            var states = RoSkillCsv.ReadActorStates(src, issues);
            Assert.AreEqual(1, states.Count);
            Assert.AreEqual(SkillAction.Idle, states[0].Action);
            Assert.AreEqual(2, issues.Count, "an unknown action name and a number are both listed");

            issues.Clear();
            var refusals = RoSkillCsv.ReadRefusals(src, issues);
            Assert.AreEqual(0, issues.Count);
            Assert.AreEqual("MSI_SKILL_FAIL_MONEY", refusals[0].MsiKey);
            Assert.AreEqual(string.Empty, refusals[1].MsiKey);

            issues.Clear();
            var constants = RoSkillCsv.ReadConstants(src, issues);
            Assert.AreEqual(2, constants.Count);
            Assert.AreEqual(SkillConstantKey.BeforeHitLeadMs, constants[0].Key);
            Assert.AreEqual("200", constants[0].Value);
            Assert.AreEqual("ms", constants[0].Unit);
            Assert.AreEqual("#40C040FF", constants[1].Value);
            Assert.AreEqual(DataSource.Unknown, constants[1].Source);
            CollectionAssert.AreEqual(new[] { 4, 5, 6 }, issues.Select(i => i.Line).ToArray(), "bad value, bad key, colour without alpha");
        }

        // ---- families (SPEC-0014 FR-10) ----

        [Test]
        public void Families_IdOrRange_FamilyAndReference()
        {
            var src = new MemSource().Add("families", "burst.csv", H(RoSkillCsv.FamiliesHeader),
                "16,burst,src/fx/prims/burst.rs,Lead,1,n",
                "54-59,rising_bands,,Data,0");
            var authored = RoSkillAuthored.Load(src);

            Assert.AreEqual(0, authored.Issues.Count, string.Join("; ", authored.Issues));
            Assert.AreEqual(2, authored.Families.Count);
            var a = authored.Families[0];
            Assert.AreEqual(16, a.First);
            Assert.AreEqual(16, a.Last);
            Assert.AreEqual("burst", a.Family);
            Assert.AreEqual("src/fx/prims/burst.rs", a.Reference);
            Assert.AreEqual(DataSource.Lead, a.Source);
            Assert.IsTrue(a.ToCheck);
            Assert.AreEqual("n", a.Note);
            Assert.AreEqual("burst.csv", a.File);
            Assert.AreEqual(2, a.Line);

            var b = authored.Families[1];
            Assert.AreEqual(54, b.First);
            Assert.AreEqual(59, b.Last);
            Assert.AreEqual(string.Empty, b.Reference);
        }

        [Test]
        public void Families_WrongHeader_FileSkipped()
        {
            var src = new MemSource().Add("families", "f.csv", "Effect,Family,Source,ToCheck,Note", "16,burst,Lead,1");
            var issues = NewIssues();

            Assert.AreEqual(0, RoSkillCsv.ReadFamilies(src, issues).Count);
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual("f.csv", issues[0].File);
            Assert.AreEqual(1, issues[0].Line);
            Assert.AreEqual("families", issues[0].Table);
        }

        [Test]
        public void Families_Malformed_IsListedWithFileAndLine_AndTheRowIsSkipped()
        {
            var src = new MemSource().Add("families", "f.csv", H(RoSkillCsv.FamiliesHeader),
                "59-54,burst,,Lead,1",       // 2: intervalo descendente
                "EF_BASH,burst,,Lead,1",     // 3: um nome não é um id
                ",burst,,Lead,1",            // 4: sem efeito
                "16,,,Lead,1",               // 5: sem família
                "16,burst,,Imported,1",      // 6: Imported é só da importação
                "16,burst,,Lead,1");         // 7: válida
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadFamilies(src, issues);

            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(7, rows[0].Line);
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6 }, issues.Select(i => i.Line).ToArray());
            Assert.IsTrue(issues.All(i => i.File == "f.csv" && i.Table == "families"));
        }

        [Test]
        public void Families_DuplicateIdOrRange_FirstFileWins()
        {
            var src = new MemSource()
                .Add("families", "b.csv", H(RoSkillCsv.FamiliesHeader), "16,other,,Lead,1")
                .Add("families", "a.csv", H(RoSkillCsv.FamiliesHeader), "16,burst,,Lead,1");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadFamilies(src, issues);

            Assert.AreEqual("burst", rows.Single().Family);
            Assert.AreEqual("b.csv", issues.Single().File);
        }

        // ---- duplicates across files ----

        [Test]
        public void DuplicateKey_FirstFileInOrdinalOrderWins_OtherListed()
        {
            // Added b first on purpose: the order is the ordinal order of the names, not the listing order.
            var src = new MemSource()
                .Add("covered-jobs", "b.csv", H(RoSkillCsv.CoveredJobsHeader), "JT_KNIGHT,Lead,1,from b", "JT_ONLY_B,Lead,1")
                .Add("covered-jobs", "a.csv", H(RoSkillCsv.CoveredJobsHeader), "# c", "JT_KNIGHT,Data,0,from a");
            var issues = NewIssues();
            var rows = RoSkillCsv.ReadCoveredJobs(src, issues);

            CollectionAssert.AreEqual(new[] { "JT_KNIGHT", "JT_ONLY_B" }, rows.Select(r => r.Job).ToArray());
            Assert.AreEqual("from a", rows[0].Note);
            Assert.AreEqual("a.csv", rows[0].File);
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual("b.csv", issues[0].File);
            Assert.AreEqual(2, issues[0].Line);
            StringAssert.Contains("JT_KNIGHT", issues[0].Message);
            StringAssert.Contains("a.csv:3", issues[0].Message, "names the row that won");
        }

        [Test]
        public void DuplicateKey_Ordinal_UppercaseBeforeLowercase()
        {
            var src = new MemSource()
                .Add("covered-jobs", "a.csv", H(RoSkillCsv.CoveredJobsHeader), "JT_X,Lead,1,from a")
                .Add("covered-jobs", "B.csv", H(RoSkillCsv.CoveredJobsHeader), "JT_X,Lead,1,from B");
            var rows = RoSkillCsv.ReadCoveredJobs(src, NewIssues());
            Assert.AreEqual("from B", rows.Single().Note, "ordinal: 'B' sorts before 'a'");
        }

        [Test]
        public void DuplicateKey_PerTableKeys()
        {
            var src = new MemSource()
                .Add("flags", "a.csv", H(RoSkillCsv.FlagsHeader), "SM_BASH,1,,,,,,,,Data,0")
                .Add("flags", "b.csv", H(RoSkillCsv.FlagsHeader), "SM_BASH,,1,,,,,,,Data,0", "SM_MAGNUM,1,,,,,,,,Data,0")
                .Add("motions", "a.csv", H(RoSkillCsv.MotionsHeader), "SM_BASH,player,Skill,,,,,,Lead,1")
                .Add("motions", "b.csv", H(RoSkillCsv.MotionsHeader), "SM_BASH,doram,Skill,,,,,,Lead,1", "SM_BASH,player,Attack,,,,,,Lead,1")
                .Add("effects", "a.csv", H(RoSkillCsv.EffectsHeader), "16,,0,Str,,,,,,,,,,,,Lead,1")
                .Add("effects", "b.csv", H(RoSkillCsv.EffectsHeader), "16,,1,Str,,,,,,,,,,,,Lead,1", "16,,0,Str,,,,,,,,,,,,Lead,1")
                .Add("globals", "a.csv", H(RoSkillCsv.GlobalsHeader), "perblow-except,SM_A,none,Lead,1", "unit,3,16,Lead,1")
                .Add("globals", "b.csv", H(RoSkillCsv.GlobalsHeader), "perblow-except,SM_B,none,Lead,1", "perblow-except,SM_A,none,Lead,1", "unit,4,16,Lead,1", "unit,3,17,Lead,1")
                .Add("skill-effects", "a.csv", H(RoSkillCsv.SkillEffectsHeader), "SM_BASH,Hit,,16,Lead,1")
                .Add("skill-effects", "b.csv", H(RoSkillCsv.SkillEffectsHeader), "SM_BASH,Hit,,16,Lead,1");

            var issues = NewIssues();
            Assert.AreEqual(2, RoSkillCsv.ReadFlags(src, issues).Count);
            Assert.AreEqual(1, issues.Count, "flags: the key is the skill");

            issues.Clear();
            Assert.AreEqual(2, RoSkillCsv.ReadMotions(src, issues).Count);
            Assert.AreEqual(1, issues.Count, "motions: the key is (skill, caster)");
            Assert.AreEqual(3, issues[0].Line);

            issues.Clear();
            Assert.AreEqual(2, RoSkillCsv.ReadEffects(src, issues).Count);
            Assert.AreEqual(1, issues.Count, "effects: the key is (effect, part)");

            issues.Clear();
            Assert.AreEqual(4, RoSkillCsv.ReadGlobals(src, issues).Count);
            Assert.AreEqual(2, issues.Count, "globals: (kind, key); repeatable kinds differ by their key");

            issues.Clear();
            Assert.AreEqual(2, RoSkillCsv.ReadSkillEffects(src, issues).Count);
            Assert.AreEqual(0, issues.Count, "skill-effects have no uniqueness");
        }

        // ---- missing data, aggregate, disk ----

        [Test]
        public void MissingFolderOrFile_IsAnEmptyTable_NoIssue()
        {
            var src = new MemSource().Add("flags", "a.csv", H(RoSkillCsv.FlagsHeader), "SM_BASH,1,,,,,,,,Data,0")
                                     .Add("globals", "empty.csv");
            var authored = RoSkillAuthored.Load(src);

            Assert.AreEqual(1, authored.Flags.Count);
            Assert.AreEqual(0, authored.CoveredJobs.Count);
            Assert.AreEqual(0, authored.ActorStates.Count);
            Assert.AreEqual(0, authored.Motions.Count);
            Assert.AreEqual(0, authored.Effects.Count);
            Assert.AreEqual(0, authored.SkillEffects.Count);
            Assert.AreEqual(0, authored.Globals.Count);
            Assert.AreEqual(0, authored.Refusals.Count);
            Assert.AreEqual(0, authored.Constants.Count);
            Assert.AreEqual(0, authored.Families.Count);
            Assert.AreEqual(0, authored.Issues.Count, "an absent or empty file is not a problem");
        }

        [Test]
        public void ASourceThatThrows_IsAnIssue_NotAnException()
        {
            Assert.DoesNotThrow(() =>
            {
                var authored = RoSkillAuthored.Load(new ThrowingSource());
                Assert.AreEqual(1, authored.Issues.Count(i => i.Table == "flags"));
                Assert.AreEqual(0, authored.Flags.Count);
            });
        }

        sealed class ThrowingSource : IRoSkillCsvSource
        {
            public IReadOnlyList<string> ListFiles(string folder)
            {
                return folder == "flags" ? new[] { "a.csv" } : new string[0];
            }

            public string ReadText(string folder, string file) { throw new IOException("locked"); }
        }

        [Test]
        public void Disk_ReadsEveryCsvOfEveryFolder_InOrdinalOrder_EndToEnd()
        {
            string root = Path.Combine(Path.GetTempPath(), "uninarok-skillcsv-" + Guid.NewGuid().ToString("N"));
            try
            {
                string jobs = Path.Combine(root, "covered-jobs");
                string flags = Path.Combine(root, "flags");
                Directory.CreateDirectory(jobs);
                Directory.CreateDirectory(flags);
                File.WriteAllText(Path.Combine(jobs, "b-late.csv"), H(RoSkillCsv.CoveredJobsHeader) + "\nJT_DUP,Lead,1,late\nJT_B,Data,0\n");
                File.WriteAllText(Path.Combine(jobs, "a-early.csv"), "﻿# first batch\n" + H(RoSkillCsv.CoveredJobsHeader) + "\r\nJT_DUP,Data,1,early\r\n");
                File.WriteAllText(Path.Combine(jobs, "notes.txt"), "JT_NOT_A_CSV");
                File.WriteAllText(Path.Combine(flags, "x.csv"), H(RoSkillCsv.FlagsHeader) + "\n5401-5507,,,1,,,,,,Data,0\n");
                // constants/ and every other folder do not exist.

                var authored = RoSkillAuthored.LoadFromDisk(root);

                CollectionAssert.AreEqual(new[] { "JT_DUP", "JT_B" }, authored.CoveredJobs.Select(r => r.Job).ToArray());
                Assert.AreEqual("early", authored.CoveredJobs[0].Note);
                Assert.AreEqual("a-early.csv", authored.CoveredJobs[0].File);
                Assert.AreEqual(3, authored.CoveredJobs[0].Line);
                Assert.AreEqual(1, authored.Flags.Count);
                Assert.AreEqual(5507, authored.Flags[0].Skill.Last);
                Assert.AreEqual(0, authored.Constants.Count);
                Assert.AreEqual(1, authored.Issues.Count);
                Assert.AreEqual("b-late.csv", authored.Issues[0].File);
                Assert.AreEqual(2, authored.Issues[0].Line);
                Assert.AreEqual("covered-jobs", authored.Issues[0].Table);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void Disk_MissingRoot_IsEmptyWithoutIssues()
        {
            var authored = RoSkillAuthored.LoadFromDisk(Path.Combine(Path.GetTempPath(), "uninarok-skillcsv-absent-" + Guid.NewGuid().ToString("N")));
            Assert.AreEqual(0, authored.Issues.Count);
            Assert.AreEqual(0, authored.Flags.Count);
        }
    }
}
