using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Gnd;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Space;
using Uninarok.RoImport.Core.Water;
using Uninarok.RoImport.Tests.Gnd;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T12.5 (FR-33, D26): os planos de mapas reais, lidos dos GRFs (icecastle e jor_back3 do levantamento).
    [Category(GrfTestData.Category)]
    public class RoWaterPlanClientDataTests
    {
        static (RoGnd gnd, Uninarok.RoImport.Core.Rsw.RoRsw rsw) Read(string map)
        {
            Assert.IsTrue(RoGndReader.TryRead(RoPath.Parse(map + ".gnd"), GrfTestData.MapFile(map, ".gnd"), new RoReport(), out var gnd, out var reason), reason);
            Assert.IsTrue(RoRswReader.TryRead(RoPath.Parse(map + ".rsw"), GrfTestData.MapFile(map, ".rsw"), out var rsw, out reason), reason);
            return (gnd, rsw);
        }

        [Test]
        public void Icecastle_ResolvesTo27PlanesWithDifferentLevels()
        {
            var (gnd, rsw) = Read("icecastle");

            var plan = RoWaterRules.Resolve(rsw, gnd, out var issue);

            Assert.IsNull(issue);
            Assert.AreEqual((3, 9, 27), (plan.SplitWidth, plan.SplitHeight, plan.Zones.Length));
            Assert.AreEqual(-2f, plan.Zones[0].Level, 1e-4f);
            Assert.AreEqual(-0.7f, plan.Zones[9].Level, 1e-4f);
            Assert.AreEqual(10.5f, plan.Zones[25].Level, 1e-4f);
            Assert.Greater(plan.Zones.Select(z => z.Level).Distinct().Count(), 1);
        }

        // Nível 100 (índice 49) entre 63 planos de nível -28: nenhuma regra especial, o nível 100 é só o plano mais fundo (y = -10).
        [Test]
        public void JorBack3_Level100_IsAPlainPlane_NoSpecialCase()
        {
            var (gnd, rsw) = Read("jor_back3");

            var plan = RoWaterRules.Resolve(rsw, gnd, out var issue);

            Assert.IsNull(issue);
            Assert.AreEqual((8, 8, 64), (plan.SplitWidth, plan.SplitHeight, plan.Zones.Length));
            for (int i = 0; i < plan.Zones.Length; i++)
                Assert.AreEqual(i == 49 ? -10f : 2.8f, plan.Zones[i].Level, 1e-4f, $"plane {i}");

            // Cada plano tem cubos e cada cubo cai em um só plano.
            var owned = new int[64];
            var qualifying = new int[64];
            for (int row = 0; row < gnd.Height; row++)
            for (int col = 0; col < gnd.Width; col++)
            {
                int p = RoWaterZones.PlaneOf(col, row, gnd.Width, gnd.Height, 8, 8);
                Assert.That(p, Is.InRange(0, 63));
                owned[p]++;
                var cube = gnd.CubeAt(col, row);
                if (cube.TileUp < 0) continue;
                float limit = plan.Zones[p].Level + plan.Zones[p].WaveHeight;
                if (Under(cube.H00, limit) || Under(cube.H10, limit) || Under(cube.H01, limit) || Under(cube.H11, limit)) qualifying[p]++;
            }
            Assert.That(owned, Has.None.EqualTo(0));
            TestContext.WriteLine($"jor_back3 {gnd.Width}x{gnd.Height}: cubes in plane 49 = {owned[49]}, qualifying = {qualifying[49]}; "
                                  + $"qualifying elsewhere (63 planes) = {qualifying.Sum() - qualifying[49]}");
        }

        static bool Under(float roHeight, float unityLimit) => -roHeight * RoUnits.Scale < unityLimit;
    }
}
