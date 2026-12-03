using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 6 (FR-2, FR-6): the real Hercules <c>skill_db.conf</c> and <c>clif.h</c> against what the importer reads and the
    /// committed refusals CSV holds. The cause names and numbers are read here from the enum with a plain regex of its own, apart
    /// from <see cref="RoClifFailCauses"/>. NeedsData: ignored when the data folder or the Hercules files are absent.
    /// </summary>
    [Category("NeedsData")]
    public class RoSkillDbReferenceTests
    {
        SkillDataReferenceData _ref;
        RoSkillDb _db;
        Dictionary<string, int> _clif;

        [OneTimeSetUp]
        public void Build()
        {
            _ref = SkillDataReferenceData.Create();
            Assert.IsTrue(RoSkillDb.TryReadFile(_ref.SkillDbPath, out _db, out string reason), reason);
            _clif = ReadClifCauses(File.ReadAllText(_ref.ClifHPath));
        }

        [OneTimeTearDown]
        public void Release() => _ref?.Dispose();

        [Test]
        public void Fr2_EmergencyCall_IsAGuildSkill_AndBashIsNot()
        {
            Assert.IsTrue(Server("GD_EMERGENCYCALL").Guild, "GD_EMERGENCYCALL");
            Assert.IsFalse(Server("SM_BASH").Guild, "SM_BASH");
        }

        [Test]
        public void Fr2_ThePlanCounts_HoldForTheDb()
        {
            // Plan 1: 1,170 skills, 16 with Guild: true (the db text holds 18 'Guild: true' lines: one is the field's documentation, one is commented out; plan D13), 113 NPC_*; no skill of this db marks a free cast flag.
            Assert.AreEqual(1170, _db.Skills.Count, "skills in the db");
            Assert.AreEqual(16, _db.Skills.Count(s => s.Guild), "guild skills");
            Assert.AreEqual(113, _db.Skills.Count(s => s.Name.StartsWith("NPC_", System.StringComparison.Ordinal)), "NPC_ skills");
            Assert.AreEqual(0, _db.Skills.Count(s => s.FreeCastNormal || s.FreeCastReduced), "skills with a free cast flag");
        }

        [Test]
        public void Fr6_ClifH_HasThe88Causes()
        {
            Assert.AreEqual(88, _clif.Count, "causes of enum useskill_fail_cause");
            Assert.AreEqual(1, _clif["USESKILL_FAIL_SP_INSUFFICIENT"], "the SP cause");
        }

        [Test]
        public void Fr6_TheRefusalsCsv_MatchesTheNamesAndNumbersOfClifH()
        {
            Assert.That(_ref.Authored.Refusals, Is.Not.Empty, "the committed refusals CSV has rows");
            foreach (RoRefusalRow row in _ref.Authored.Refusals)
            {
                string where = row.File + ":" + row.Line + " " + row.Cause;
                Assert.AreEqual("USESKILL_FAIL_" + row.Cause, row.HerculesName, where + ": Hercules name");
                Assert.That(_clif.TryGetValue(row.HerculesName, out int number), Is.True, where + " is not a cause of clif.h");

                SkillMessage message = _ref.Data.Messages.FirstOrDefault(m => m.CauseName == row.HerculesName);
                Assert.AreEqual(row.HerculesName, message.CauseName, where + " has no message");
                Assert.AreEqual(number, message.Cause, where + ": cause number");
                Assert.AreEqual(row.MsiKey, message.Key, where + ": message key");
            }
        }

        [Test]
        public void Fr6_EveryMessage_IsACauseOfClifH_WithItsNumber()
        {
            Assert.That(_ref.Data.Messages, Is.Not.Empty);
            foreach (SkillMessage message in _ref.Data.Messages)
            {
                Assert.That(_clif.TryGetValue(message.CauseName, out int number), Is.True, message.CauseName + " is not a cause of clif.h");
                Assert.AreEqual(number, message.Cause, message.CauseName + ": cause number");
            }
        }

        // ---- helpers ----

        RoServerSkill Server(string name)
        {
            RoServerSkill skill = _db.Skills.FirstOrDefault(s => s.Name == name);
            Assert.IsNotNull(skill, name + " is not in skill_db.conf");
            return skill;
        }

        // enum useskill_fail_cause { USESKILL_FAIL_LEVEL = 0, USESKILL_FAIL_SP_INSUFFICIENT = 1, ..., USESKILL_FAIL = 10, ... }
        static Dictionary<string, int> ReadClifCauses(string text)
        {
            text = Regex.Replace(text, @"/\*.*?\*/", " ", RegexOptions.Singleline);
            text = Regex.Replace(text, @"//[^\r\n]*", string.Empty);
            Match block = Regex.Match(text, @"enum\s+useskill_fail_cause\s*\{(.*?)\}", RegexOptions.Singleline);
            Assert.IsTrue(block.Success, "enum useskill_fail_cause in clif.h");

            var causes = new Dictionary<string, int>();
            int next = 0;
            foreach (string raw in block.Groups[1].Value.Split(','))
            {
                Match entry = Regex.Match(raw.Trim(), @"^(USESKILL_FAIL\w*)\s*(?:=\s*(-?\d+))?$");
                if (!entry.Success) continue;
                if (entry.Groups[2].Success) next = int.Parse(entry.Groups[2].Value);
                causes[entry.Groups[1].Value] = next++;
            }
            return causes;
        }
    }
}
