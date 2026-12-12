using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// FR-6 / FR-1. Format (read from the real file's first lines, documentation only): 10 comma-separated columns per line and EVERY non-empty
    /// cell is base64 of UTF-8, the key (column 0) included. Columns: 1 Ko, 2 EnUs, 7 PtBr, 9 EsEs.
    /// </summary>
    public class RoMsgStringTableTests
    {
        static string B64(string s) => s.Length == 0 ? "" : Convert.ToBase64String(Encoding.UTF8.GetBytes(s));

        // Builds one 10-column line; unspecified columns are empty.
        static string Line(string key, string ko = "", string en = "", string pt = "", string es = "")
        {
            var c = new string[10];
            for (int i = 0; i < c.Length; i++) c[i] = "";
            c[0] = B64(key); c[1] = B64(ko); c[2] = B64(en); c[7] = B64(pt); c[9] = B64(es);
            return string.Join(",", c);
        }

        static string Csv(params string[] lines) => string.Join("\n", lines);

        [Test]
        public void Decodes_Base64_And_Maps_Columns_To_Languages()
        {
            var csv = Csv(Line("MSI_SKILL_FAIL_LEVEL", ko: "레벨이 부족합니다", en: "Not enough level", pt: "Habilidades Básicas", es: "Nivel insuficiente"));
            var log = new RoSkillDecodeLog();

            bool ok = RoMsgStringTable.TryRead(csv, log, out var rows, out _);

            Assert.IsTrue(ok);
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("MSI_SKILL_FAIL_LEVEL", rows[0].Key);
            Assert.AreEqual("Not enough level", rows[0].Texts[(int)SkillLanguage.EnUs]);
            Assert.AreEqual("Habilidades Básicas", rows[0].Texts[(int)SkillLanguage.PtBr]);
            Assert.AreEqual("Nivel insuficiente", rows[0].Texts[(int)SkillLanguage.EsEs]);
            Assert.AreEqual("레벨이 부족합니다", rows[0].Texts[(int)SkillLanguage.Ko]);
        }

        [Test]
        public void Keeps_Only_The_Two_Skill_Fail_Key_Families()
        {
            var csv = Csv(
                Line("MSI_USESKILL_FAIL_SP", en: "a"),
                Line("MSI_OTHER_X", en: "b"),
                Line("MSI_SKILL_FAIL_HP", en: "c"),
                Line("MSI_DO_YOU_AGREE", en: "d"));

            bool ok = RoMsgStringTable.TryRead(csv, new RoSkillDecodeLog(), out var rows, out _);

            Assert.IsTrue(ok);
            CollectionAssert.AreEqual(new[] { "MSI_USESKILL_FAIL_SP", "MSI_SKILL_FAIL_HP" }, rows.Select(r => r.Key).ToArray());
        }

        [Test]
        public void Empty_Cells_Become_Empty_Strings()
        {
            var csv = Csv(Line("MSI_SKILL_FAIL_X", en: "Only English"));

            bool ok = RoMsgStringTable.TryRead(csv, new RoSkillDecodeLog(), out var rows, out _);

            Assert.IsTrue(ok);
            Assert.AreEqual(4, rows[0].Texts.Length);
            Assert.AreEqual("Only English", rows[0].Texts[(int)SkillLanguage.EnUs]);
            Assert.AreEqual("", rows[0].Texts[(int)SkillLanguage.PtBr]);
            Assert.AreEqual("", rows[0].Texts[(int)SkillLanguage.EsEs]);
            Assert.AreEqual("", rows[0].Texts[(int)SkillLanguage.Ko]);
        }

        // Choice: a bad cell keeps the row, that cell becomes "", the entry is logged with key and column, TryRead stays true.
        [Test]
        public void Bad_Base64_Cell_Is_Logged_With_Key_And_Column_And_Row_Is_Kept()
        {
            var cells = Line("MSI_SKILL_FAIL_BAD", en: "ok", es: "ok es").Split(',');
            cells[7] = "!!not base64!!";
            var csv = string.Join(",", cells);
            var log = new RoSkillDecodeLog();

            bool ok = RoMsgStringTable.TryRead(csv, log, out var rows, out _);

            Assert.IsTrue(ok);
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("", rows[0].Texts[(int)SkillLanguage.PtBr]);
            Assert.AreEqual("ok", rows[0].Texts[(int)SkillLanguage.EnUs]);
            Assert.AreEqual(1, log.UndecodableEntries.Count);
            StringAssert.Contains("MSI_SKILL_FAIL_BAD", log.UndecodableEntries[0]);
            StringAssert.Contains("7", log.UndecodableEntries[0]);
        }

        [TestCase(null)]
        [TestCase("")]
        [Test]
        public void Null_Or_Empty_Text_Returns_False_With_Reason(string text)
        {
            bool ok = RoMsgStringTable.TryRead(text, new RoSkillDecodeLog(), out _, out var reason);

            Assert.IsFalse(ok);
            Assert.IsNotEmpty(reason);
        }

        [Test]
        public void Crlf_Line_Endings_And_Blank_Lines_Are_Tolerated()
        {
            var csv = Line("MSI_SKILL_FAIL_A", en: "a") + "\r\n\r\n" + Line("MSI_USESKILL_FAIL_B", en: "b") + "\r\n";

            bool ok = RoMsgStringTable.TryRead(csv, new RoSkillDecodeLog(), out var rows, out _);

            Assert.IsTrue(ok);
            Assert.AreEqual(2, rows.Count);
        }

        // FR-9: o índice da linha é o id de mensagem do servidor, então nenhuma linha física pode ser pulada ou filtrada.
        [Test]
        [Ignore("pending T0.3")]
        public void MsgStringTable_ReadAll_IndexIsLine_KeepsEmptyRows()
        {
            var csv = string.Join("\r\n",
                Line("MSI_FIRST", en: "first", pt: "primeiro"),
                "",
                "!!not base64!!",
                Line("MSI_SKILL_FAIL_X", en: "only english"),
                "",
                Line("MSI_LAST", pt: "último")) + "\r\n";
            string path = Path.Combine(Path.GetTempPath(), "msgstringtable_" + Guid.NewGuid().ToString("N") + ".csv");
            File.WriteAllText(path, csv, new UTF8Encoding(false));
            try
            {
                bool ok = RoMsgStringTable.TryReadAll(path, new RoSkillDecodeLog(), out var rows);

                Assert.IsTrue(ok);
                CollectionAssert.AreEqual(new[] { "MSI_FIRST", "", "", "MSI_SKILL_FAIL_X", "", "MSI_LAST" },
                    rows.Select(r => r.Key).ToArray());
                CollectionAssert.AreEqual(new[] { "primeiro", "", "", "", "", "último" },
                    rows.Select(r => r.Texts[(int)SkillLanguage.PtBr]).ToArray());
                CollectionAssert.AreEqual(new[] { "first", "", "", "only english", "", "" },
                    rows.Select(r => r.Texts[(int)SkillLanguage.EnUs]).ToArray());
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
