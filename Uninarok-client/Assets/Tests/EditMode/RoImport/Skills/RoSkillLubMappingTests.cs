using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Tests.Catalog;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 section 1 (FR-1, FR-9): the real client skill files (data/ of the working data) decode with their encodings
    /// and give the counts and sample texts the plan recorded. NeedsData: ignored when the data folder is absent.
    /// The numbers came from a GRF decoding; a divergence is reported with the actual value, never adjusted here.
    /// </summary>
    [Category("NeedsData")]
    public class RoSkillLubMappingTests
    {
        // The 39 covered jobs of plan 4.7: novice, super novice, six first classes, thirteen classic second classes,
        // thirteen transcendent _H second classes, Taekwon, Star Gladiator, Soul Linker, Gunslinger, Ninja.
        static readonly string[] CoveredJobs =
        {
            "JT_NOVICE", "JT_SUPERNOVICE",
            "JT_SWORDMAN", "JT_MAGICIAN", "JT_ARCHER", "JT_ACOLYTE", "JT_MERCHANT", "JT_THIEF",
            "JT_KNIGHT", "JT_PRIEST", "JT_WIZARD", "JT_BLACKSMITH", "JT_HUNTER", "JT_ASSASSIN", "JT_CRUSADER",
            "JT_MONK", "JT_SAGE", "JT_ROGUE", "JT_ALCHEMIST", "JT_BARD", "JT_DANCER",
            "JT_KNIGHT_H", "JT_PRIEST_H", "JT_WIZARD_H", "JT_BLACKSMITH_H", "JT_HUNTER_H", "JT_ASSASSIN_H", "JT_CRUSADER_H",
            "JT_MONK_H", "JT_SAGE_H", "JT_ROGUE_H", "JT_ALCHEMIST_H", "JT_BARD_H", "JT_DANCER_H",
            "JT_TAEKWON", "JT_STAR", "JT_LINKER", "JT_GUNSLINGER", "JT_NINJA",
        };

        static readonly string[] ClientFiles =
        {
            "skillid.lub", "jobinheritlist.lub", "skilltreeview.lub",
            "skillinfolist.lub", "skillinfolist_enus.lub", "skillinfolist_ptbr.lub", "skillinfolist_eses.lub",
            "actorstate.lub", "effectid.lub", "skilleffectinfolist.lub",
        };

        RoSkillClientTables _tables;
        RoSkillDecodeLog _log;
        string _dataRoot;

        [OneTimeSetUp]
        public void LoadTables()
        {
            _dataRoot = CatalogTestFiles.DataRoot; // ignores the fixture when the data folder is absent
            _log = new RoSkillDecodeLog();
            _tables = RoSkillClientTables.Load(new RoFolderSource(_dataRoot), _log);
        }

        [Test]
        public void EveryFile_DecodesWithItsEncoding()
        {
            Assert.That(_log.MissingFiles, Is.Empty, "missing client files: " + string.Join(", ", _log.MissingFiles));
            Assert.That(_log.UndecodableEntries, Is.Empty,
                "undecodable entries: " + string.Join("; ", _log.UndecodableEntries.Take(20)));
            foreach (string file in ClientFiles)
                Assert.That(_log.DecodedCount(file), Is.GreaterThan(0), file + " decoded nothing");
        }

        [Test]
        public void Counts_MatchPlanSection1()
        {
            Assert.That(_tables.Skid.Ids.Count, Is.EqualTo(1806), "skillid.lub ids");
            Assert.That(_tables.JobIds.Count, Is.EqualTo(326), "jobinheritlist.lub JOBID ids");
            Assert.That(_tables.JobParent.Count, Is.EqualTo(143), "jobinheritlist.lub child -> parent");
            Assert.That(_tables.TreeByJob.Count, Is.EqualTo(79), "skilltreeview.lub jobs with a skill tree");
            Assert.That(_tables.EffectList.Count, Is.EqualTo(66), "skilleffectinfolist.lub rows");
            Assert.That(_tables.EffectIds.Count, Is.EqualTo(121), "effectid.lub names");
            Assert.That(_tables.ActorStates.Count, Is.EqualTo(46), "actorstate.lub states");
        }

        [Test]
        public void InfoLists_MatchPlanSection1()
        {
            // Entries decoded per list: the base list 1,558, each language list 1,559 (the base list's merged PtBr is not separable in Info).
            Assert.That(_log.DecodedCount("skillinfolist.lub"), Is.EqualTo(1558), "base list entries");
            Assert.That(_log.DecodedCount("skillinfolist_enus.lub"), Is.EqualTo(1559), "en-US list entries");
            Assert.That(_log.DecodedCount("skillinfolist_ptbr.lub"), Is.EqualTo(1559), "pt-BR list entries");
            Assert.That(_log.DecodedCount("skillinfolist_eses.lub"), Is.EqualTo(1559), "es-ES list entries");

            int enUs = _tables.Info.Values.Count(i => i.Names[(int)SkillLanguage.EnUs].Length > 0);
            int esEs = _tables.Info.Values.Count(i => i.Names[(int)SkillLanguage.EsEs].Length > 0);
            Assert.That(enUs, Is.EqualTo(1559), "Info ids with an en-US name (entries may repeat an empty name: actual shown)");
            Assert.That(esEs, Is.EqualTo(1559), "Info ids with an es-ES name");
        }

        [Test]
        public void CoveredJobs_UnionOfTreesIs452Skills()
        {
            var union = new HashSet<int>();
            foreach (string job in CoveredJobs)
            {
                Assert.That(_tables.JobIds.TryGetValue(job, out int jobId), Is.True, job + " is not in JOBID");
                Assert.That(_tables.TreeByJob.TryGetValue(jobId, out int[] tree), Is.True, job + " has no skill tree");
                union.UnionWith(tree);
            }
            Assert.That(CoveredJobs.Distinct().Count(), Is.EqualTo(39), "covered job names");
            Assert.That(union.Count, Is.EqualTo(452), "distinct skills in the union of the 39 covered trees");
        }

        [Test]
        public void SampleTexts_MatchPlanSection1()
        {
            int nvBasic = _tables.Skid.Ids["NV_BASIC"];
            Assert.That(_tables.Info.TryGetValue(nvBasic, out var info), Is.True, "NV_BASIC is not in the skill info lists");
            Assert.That(info.Names[(int)SkillLanguage.PtBr], Is.EqualTo("Habilidades Básicas"), "NV_BASIC skillinfolist.lub name");
            Assert.That(info.Names[(int)SkillLanguage.EnUs], Is.EqualTo("Basic Skill"), "NV_BASIC skillinfolist_enus.lub name");

            int setsudan = _tables.Skid.Ids["KO_SETSUDAN"];
            var row = _tables.EffectList.FirstOrDefault(r => r.SkillId == setsudan);
            Assert.That(row, Is.Not.Null, "KO_SETSUDAN has no row in skilleffectinfolist.lub");
            Assert.That(row.TargetWaveFileName, Is.EqualTo("effect\\T_전기.wav"), "KO_SETSUDAN targetWaveFileName");
        }

        // SPEC-0014 FR-4, plano 4.9 (D40): os ids autorados a partir de 100000 ficam fora do effectid.lub.
        public const int FirstAuthoredEffectId = 100000;

        [Test]
        public void AuthoredEffectIdsFrom100000_DoNotCollideWithEffectIdLub()
        {
            var clientIds = new HashSet<int>(_tables.EffectIds.Values);
            string root = Path.Combine(Directory.GetCurrentDirectory(), RoSkillAuthored.DefaultRelativeRoot);
            RoSkillAuthored authored = RoSkillAuthored.LoadFromDisk(root);
            var colliding = authored.Effects
                .Where(r => r.Effect != null && r.Effect.IsNumber && r.Effect.Number >= FirstAuthoredEffectId && clientIds.Contains(r.Effect.Number))
                .Select(r => r.Effect.Number).Distinct().ToList();
            Assert.That(colliding, Is.Empty, "authored ids that effectid.lub also names");
        }

        [Test]
        public void MessageCsv_Has4386Lines_And115KeptKeys()
        {
            string path = Path.Combine(_dataRoot, RoMsgStringTable.FileName);
            if (!File.Exists(path)) Assert.Ignore("source file not found: " + RoMsgStringTable.FileName);

            var log = new RoSkillDecodeLog();
            bool ok = RoMsgStringTable.TryReadFile(path, log, out var rows, out string reason);
            Assert.That(ok, Is.True, reason);
            Assert.That(log.UndecodableEntries, Is.Empty, "undecodable cells: " + string.Join("; ", log.UndecodableEntries.Take(20)));
            Assert.That(rows.Count, Is.EqualTo(115), "kept MSI_USESKILL_FAIL / MSI_SKILL_FAIL rows");

            // TryRead returns only the kept rows: the line total is counted from the text itself.
            int lines = File.ReadLines(path).Count(l => l.Trim().Length > 0);
            Assert.That(lines, Is.EqualTo(4386), "non-empty lines of " + RoMsgStringTable.FileName);
        }

        // ---- SPEC-0019 (FR-1, FR-4, FR-6, FR-9, FR-10): campos novos da lista base, slots e descrições ----

        const string FieldsPending = "T1.7: bSeperateLv, _NeedSkillList, SpAmount e slots sobre os dados reais";

        // Pré-requisitos do cliente, por nome, de uma skill (o id vem do skillid.lub).
        string[] NeedsOf(string skill) =>
            _tables.Info[_tables.Skid.Ids[skill]].Needs.Select(n => _tables.Skid.Ids.First(kv => kv.Value == n.Skill).Key + " " + n.Level).ToArray();

        [Test, Ignore(FieldsPending)]
        public void SeparateLevels_Is_Set_On_723_Of_The_1558_Base_Entries()
        {
            Assert.That(_tables.Info.Values.Count(i => i.SeparateLevels), Is.EqualTo(723), "bSeperateLv verdadeiro na lista base");
            Assert.That(_tables.Info[_tables.Skid.Ids["MG_FIREBOLT"]].SeparateLevels, Is.True, "Fire Bolt escolhe o nível");
            Assert.That(_tables.Info[_tables.Skid.Ids["SM_ENDURE"]].SeparateLevels, Is.False, "Endure não");
            Assert.That(_tables.Info[_tables.Skid.Ids["AL_WARP"]].SeparateLevels, Is.False, "Warp Portal não");
        }

        [Test, Ignore(FieldsPending)]
        public void NeedSkillList_Is_Read_For_909_Entries_With_The_Known_Prerequisites()
        {
            Assert.That(_tables.Info.Values.Count(i => i.Needs.Length > 0), Is.EqualTo(909), "entradas com _NeedSkillList");
            CollectionAssert.AreEqual(new[] { "AL_INCAGI 1" }, NeedsOf("AL_DECAGI"));
            CollectionAssert.AreEqual(new[] { "AL_HEAL 2" }, NeedsOf("AL_CURE"));
            CollectionAssert.AreEquivalent(new[] { "MG_THUNDERSTORM 1", "WZ_SIGHTRASHER 2" }, NeedsOf("WZ_METEOR"));
        }

        [Test, Ignore(FieldsPending)]
        public void SpAmount_Is_Read_For_1547_Entries_And_Never_Shorter_Than_MaxLv()
        {
            var withSp = _tables.Info.Values.Where(i => i.SpAmount.Length > 0).ToList();
            Assert.That(withSp.Count, Is.EqualTo(1547), "entradas com SpAmount");
            Assert.That(withSp.Where(i => i.SpAmount.Length < i.MaxLv).Count(), Is.EqualTo(0), "SpAmount menor que MaxLv");
        }

        [Test, Ignore(FieldsPending)]
        public void TreeSlots_Are_Parallel_To_TreeByJob_And_The_Highest_Slot_Is_66()
        {
            Assert.That(_tables.TreeSlotsByJob.Count, Is.EqualTo(_tables.TreeByJob.Count));
            foreach (var job in _tables.TreeByJob)
                Assert.That(_tables.TreeSlotsByJob[job.Key].Length, Is.EqualTo(job.Value.Length), "job " + job.Key);
            Assert.That(_tables.TreeSlotsByJob.Values.SelectMany(s => s).Max(), Is.EqualTo(66), "slot máximo (linha * 7 + coluna)");
        }

        [Test, Ignore("T1.8: skilldescript.lub sobre os dados reais")]
        public void Descriptions_Have_1426_Entries_And_Teleport_Has_The_Lines_Of_The_Capture()
        {
            Assert.That(_tables.Descriptions.Count, Is.EqualTo(1426), "entradas de skilldescript.lub");

            string text = System.Text.RegularExpressions.Regex.Replace(
                string.Join("\n", _tables.Descriptions[_tables.Skid.Ids["AL_TELEPORT"]]), "</?color(=#[0-9A-Fa-f]{6})?>", "");
            Assert.That(text, Does.Contain("Nível máximo"));
            Assert.That(text, Does.Contain("Pré-requisitos"));
            Assert.That(text, Does.Contain("Tipo"));
            Assert.That(text, Does.Contain("[Nv 1]"));
            Assert.That(text, Does.Contain("[Nv 2]"));
        }
    }
}
