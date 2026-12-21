using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Editor.Map;

namespace Uninarok.RoImport.Tests.MapLife
{
    // TASKS-0006 T12.10 (FR-25, FR-28, FR-33): o relatório `Map Life Survey` lista lâmpadas e zonas de água por mapa e dá o
    // mesmo texto em duas execuções. Valores de zonas vêm de evidence/life-survey.md; não há contagem de lâmpadas conhecida no
    // repositório, então as lâmpadas são verificadas por estrutura e invariantes. Emissores e céu entram na T15.11.
    [Category("NeedsData")]
    [Ignore("pending T12.11")]
    public class RoMapLifeSurveyTests
    {
        static readonly string[] GrfPaths = { @"D:\Games\Ragnarok\data.grf", @"D:\Games\Ragnarok\event.grf" };
        static readonly string[] ReferenceMaps = { "icecastle", "jor_back3", "1@iwp", "bl_grass", "prt_mk" };

        sealed class Row { public string Map; public string Lamps, Zones, Split; }

        static string Report()
        {
            if (!File.Exists(GrfPaths[0])) Assert.Ignore($"GRF not found: {GrfPaths[0]}");
            return RoMapLifeSurvey.Generate(GrfPaths.Where(File.Exists).ToArray());
        }

        // Linhas da tabela por mapa: `| Mapa | Fonte | Lâmpadas | Zonas de água | Divisão da água |`.
        static List<Row> Parse(string text)
        {
            var rows = new List<Row>();
            foreach (var line in text.Split('\n'))
            {
                var cells = line.TrimEnd('\r').Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (cells.Length != 5 || cells[0] == "Mapa" || cells[0].StartsWith("---")) continue;
                rows.Add(new Row { Map = cells[0], Lamps = cells[2], Zones = cells[3], Split = cells[4] });
            }
            return rows;
        }

        static Row Find(List<Row> rows, string map)
        {
            var r = rows.FirstOrDefault(x => x.Map == map);
            Assert.IsNotNull(r, $"{map} listed in the report");
            return r;
        }

        [Test]
        public void EveryReferenceMap_IsListedWithALampCount()
        {
            var rows = Parse(Report());
            foreach (var map in ReferenceMaps)
            {
                var r = Find(rows, map);
                Assert.IsTrue(int.TryParse(r.Lamps, out int lamps) && lamps >= 0, $"{map}: lamps '{r.Lamps}' is a count");
            }
        }

        [Test]
        public void TheRows_AreInAStableOrdinalOrder_WithoutDuplicates()
        {
            var rows = Parse(Report());
            Assert.That(rows, Is.Not.Empty);
            var names = rows.Select(r => r.Map).ToList();
            CollectionAssert.AreEqual(names.OrderBy(n => n, StringComparer.Ordinal).ToList(), names, "sorted by name");
            CollectionAssert.AllItemsAreUnique(names);
        }

        [TestCase("icecastle", 27, "3×9")]
        [TestCase("jor_back3", 64, "8×8")]
        [TestCase("1@iwp", 1, "1×1")]
        [TestCase("bl_grass", 1, "1×1")]
        public void WaterZones_MatchTheLifeSurveyEvidence(string map, int zones, string split)
        {
            var r = Find(Parse(Report()), map);
            Assert.AreEqual(zones.ToString(), r.Zones, $"{map} zones");
            Assert.AreEqual(split, r.Split, $"{map} split");
        }

        [Test]
        public void PrtMk_HasASingleWaterBlock()
        {
            Assert.AreEqual("1×1", Find(Parse(Report()), "prt_mk").Split);
        }

        [Test]
        public void TwoRuns_GiveTheSameText()
        {
            var first = Report();
            var second = Report();
            Assert.AreEqual(first, second);
        }
    }
}
