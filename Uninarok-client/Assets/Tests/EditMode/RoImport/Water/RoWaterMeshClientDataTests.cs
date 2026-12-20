using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Rsw;
using Uninarok.RoImport.Core.Water;
using GrfHolder = GRF.Core.GrfHolder;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T11.4 (FR-14): a regra de cubo sobre os mapas reais do cliente completo, lidos do data.grf pela biblioteca GRF.
    // Os alvos são os do levantamento de água (RoMapWaterSurvey). Sem o GRF o teste é ignorado com mensagem.
    [Category("NeedsData")]
    public class RoWaterMeshClientDataTests
    {
        const string GrfPath = @"D:\Games\Ragnarok\data.grf";

        [TestCase("izlude", 13775)]
        [TestCase("iz_int", 0)]
        [TestCase("prontera", 477)]
        [TestCase("prt_fild08", 2504)]
        public void TheQuadCount_MatchesTheWaterSurvey(string map, int expectedQuads)
        {
            if (!File.Exists(GrfPath)) Assert.Ignore($"GRF not found: {GrfPath}");

            var wanted = new HashSet<string> { $"data\\{map}.rsw", $"data\\{map}.gnd" };
            var found = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            var grf = new GrfHolder();
            try
            {
                grf.Open(GrfPath);
                foreach (var entry in grf.FileTable.Entries)
                {
                    var key = entry.RelativePath.Replace('/', '\\');
                    if (wanted.Contains(key.ToLowerInvariant()))
                        found[key.ToLowerInvariant()] = entry.GetDecompressedData();
                }
            }
            finally { grf.Close(); }

            Assert.IsTrue(found.TryGetValue($"data\\{map}.rsw", out var rswBytes), "rsw in the GRF");
            Assert.IsTrue(found.TryGetValue($"data\\{map}.gnd", out var gndBytes), "gnd in the GRF");

            Assert.IsTrue(RoRswReader.TryRead(RoPath.Parse($"{map}.rsw"), rswBytes, out var rsw, out var reason), reason);
            Assert.IsTrue(RoGndReader.TryRead(RoPath.Parse($"{map}.gnd"), gndBytes, new RoReport(), out var gnd, out reason), reason);

            var settings = RoMapSettingsBuilder.Build(rsw, gnd.Width, gnd.Height, gnd.Zoom, "", "");
            var mesh = RoWaterMesh.Build(gnd, settings);

            Assert.AreEqual(expectedQuads, mesh.QuadCount, $"{map} (RSW {settings.RswVersion})");
        }
    }
}
