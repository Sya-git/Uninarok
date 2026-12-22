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
    // repositório, então as lâmpadas são verificadas por estrutura e invariantes. Emissores (FR-29) e céu (FR-30) entram na T15.11; os totais do cliente vêm do resultado T15.1 do plano 4.15.
    [Category("NeedsData")]
    public class RoMapLifeSurveyTests
    {
        static readonly string[] GrfPaths = { @"D:\Games\Ragnarok\data.grf", @"D:\Games\Ragnarok\event.grf" };
        static readonly string[] ReferenceMaps = { "icecastle", "jor_back3", "1@iwp", "bl_grass", "prt_mk" };

        sealed class Row { public string Map; public string Lamps, Zones, Split, Emitters, Stars, Fog, Clouds; }

        static string Report()
        {
            if (!File.Exists(GrfPaths[0])) Assert.Ignore($"GRF not found: {GrfPaths[0]}");
            return RoMapLifeSurvey.Generate(GrfPaths.Where(File.Exists).ToArray());
        }

        // Linhas da tabela por mapa: `| Mapa | Fonte | Lâmpadas | Zonas de água | Divisão da água | Emissores | Estrelas | Neblina de fundo | Camadas de nuvens |`.
        static List<Row> Parse(string text)
        {
            var rows = new List<Row>();
            foreach (var line in text.Split('\n'))
            {
                var cells = line.TrimEnd('\r').Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (cells.Length != 9 || cells[0] == "Mapa" || cells[0].StartsWith("---")) continue;
                rows.Add(new Row { Map = cells[0], Lamps = cells[2], Zones = cells[3], Split = cells[4], Emitters = cells[5], Stars = cells[6], Fog = cells[7], Clouds = cells[8] });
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
        public void Prontera_HasThreeEmitters_AndNoSky()
        {
            var r = Find(Parse(Report()), "prontera");
            Assert.AreEqual("3", r.Emitters);
            Assert.AreEqual("-", r.Stars);
            Assert.AreEqual("-", r.Fog);
            Assert.AreEqual("0", r.Clouds);
        }

        // Totais do cliente (T15.1): mapskydata tem 16 mapas com estrelas, 16 com neblina de fundo e 26 camadas de nuvens em 16 mapas;
        // effecttool tem 189 entradas, 184 .lub.
        [Test]
        public void SkyTotals_MatchTheClient()
        {
            string text = Report();
            StringAssert.Contains("cliente inteiro: 80 entradas; mapas com estrelas: 16; mapas com neblina de fundo: 16; camadas de nuvens: 26 em 16 mapas.", text);
            // Nos mapas com .rsw (parte dos 16 não tem .rsw nos GRFs) os números não passam dos totais do cliente.
            var rows = Parse(text);
            Assert.That(rows.Count(r => r.Stars == "sim"), Is.InRange(1, 16), "estrelas");
            Assert.That(rows.Count(r => r.Fog == "sim"), Is.InRange(1, 16), "neblina");
            Assert.That(rows.Sum(r => int.Parse(r.Clouds)), Is.InRange(1, 26), "camadas de nuvens");
        }

        [Test]
        public void EffectToolFiles_Are184Lub()
        {
            StringAssert.Contains("Emissores (effecttool, FR-29): 184 arquivos .lub", Report());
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
