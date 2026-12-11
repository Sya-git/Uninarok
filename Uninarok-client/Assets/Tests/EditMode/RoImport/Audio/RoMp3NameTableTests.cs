using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.RoImport.Core.Audio;

namespace Uninarok.RoImport.Tests
{
    /// <summary>PLAN-0016 4.2 (FR-1): comentários, mapas repetidos e linhas ruins de mp3nametable.txt.</summary>
    public class RoMp3NameTableTests
    {
        // Nas strings literais (@"...") as duas barras são as mesmas do arquivo.

        [Test]
        public void Valid_Lines_Give_Map_Without_Extension_And_File()
        {
            var bad = new List<string>();

            var rows = RoMp3NameTable.Parse(@"prontera.rsw#bgm\\210.mp3#" + "\r\n" + @"1@dth1.rsw#bgm\\157.mp3#" + "\r\n", bad);

            CollectionAssert.AreEqual(new[] { ("prontera", "210.mp3"), ("1@dth1", "157.mp3") }, rows);
            Assert.IsEmpty(bad);
        }

        [Test]
        public void Comments_And_Blank_Lines_Are_Ignored()
        {
            var bad = new List<string>();
            string text = "// título\r\n\r\n   \r\n" + @"//prontera.rsw#bgm\\215.mp3#." + "\n" + @"izlude.rsw#bgm\\26.mp3#";

            var rows = RoMp3NameTable.Parse(text, bad);

            CollectionAssert.AreEqual(new[] { ("izlude", "26.mp3") }, rows);
            Assert.IsEmpty(bad);
        }

        [Test]
        public void Single_Backslash_Is_Accepted()
        {
            var bad = new List<string>();

            var rows = RoMp3NameTable.Parse(@"moc_ruins.rsw#bgm\52.mp3#", bad);

            CollectionAssert.AreEqual(new[] { ("moc_ruins", "52.mp3") }, rows);
            Assert.IsEmpty(bad);
        }

        [Test]
        public void Block_Comments_Are_Ignored()
        {
            var bad = new List<string>();
            string text = "/*\r\n" + @"1@xm_d.rsw#bgm\\997.mp3#" + "\r\n*/\r\n/* x */\r\n" + @"payon.rsw#bgm\\14.mp3#";

            var rows = RoMp3NameTable.Parse(text, bad);

            CollectionAssert.AreEqual(new[] { ("payon", "14.mp3") }, rows);
            Assert.IsEmpty(bad);
        }

        [Test]
        public void Repeated_Map_Keeps_The_Last_Line_Ignoring_Case()
        {
            string text = @"prontera.rsw#bgm\\08.mp3#" + "\n" + @"payon.rsw#bgm\\14.mp3#" + "\n" + @"PRONTERA.rsw#bgm\\210.mp3#";

            var rows = RoMp3NameTable.Parse(text, new List<string>());

            CollectionAssert.AreEqual(new[] { ("PRONTERA", "210.mp3"), ("payon", "14.mp3") }, rows);
        }

        [TestCase("prontera.rsw")]
        [TestCase(@"prontera.rsw#bgm210.mp3#")] // sem barra
        [TestCase(@"prontera.rsw#bgm\\210.mp3")] // sem o '#' final
        [TestCase(@"prontera.rsw#bgm\\210.wav#")]
        [TestCase(@".rsw#bgm\\210.mp3#")]
        public void Bad_Line_Is_Reported_With_Its_Number_And_Skipped(string badLine)
        {
            var bad = new List<string>();

            var rows = RoMp3NameTable.Parse("// c\n" + badLine + "\n" + @"payon.rsw#bgm\\14.mp3#", bad);

            CollectionAssert.AreEqual(new[] { ("payon", "14.mp3") }, rows);
            Assert.AreEqual(1, bad.Count);
            StringAssert.Contains("2", bad[0]);
            StringAssert.Contains(badLine, bad[0]);
        }

        [TestCase(null)]
        [TestCase("")]
        public void Null_Or_Empty_Text_Gives_No_Rows(string text)
        {
            var bad = new List<string>();

            Assert.IsEmpty(RoMp3NameTable.Parse(text, bad));
            Assert.IsEmpty(bad);
        }
    }
}
