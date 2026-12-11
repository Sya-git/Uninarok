using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Audio;
using Uninarok.RoImport.Tests.Catalog;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0016 6 (FR-1): o mp3nametable.txt local (texto, D6) dá as faixas dos mapas de aceitação.
    /// Ignorado quando o arquivo não existe.
    /// </summary>
    [Category(CatalogTestFiles.Category)]
    public class RoMp3NameTableDataTests
    {
        [TestCase("prontera", "210.mp3")]
        [TestCase("prt_fild08", "12.mp3")]
        [TestCase("moc_ruins", "52.mp3")]
        public void Real_Table_Gives_The_Track_Of_The_Map(string map, string file)
        {
            string path = Path.Combine(CatalogTestFiles.DataRoot, "mp3nametable.txt");
            if (!File.Exists(path)) Assert.Ignore("source file not found: mp3nametable.txt");

            var rows = RoMp3NameTable.Parse(File.ReadAllText(path), new List<string>());

            Assert.AreEqual(file, rows.Single(r => r.Map == map).File);
        }
    }
}
