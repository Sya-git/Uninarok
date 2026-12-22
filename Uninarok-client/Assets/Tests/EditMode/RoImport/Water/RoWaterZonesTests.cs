using NUnit.Framework;
using Uninarok.Map;
using Uninarok.RoImport.Core.Rsw;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T12.2 (FR-33, PLAN-0006 4.11): cubo -> plano e MapSettings.TryGetWater.
    public class RoWaterZonesTests
    {
        [Test]
        public void ASinglePlane_OwnsEveryCube()
        {
            Assert.AreEqual(0, MapWaterZones.IndexOf(0, 0, 40, 30, 1, 1));
            Assert.AreEqual(0, MapWaterZones.IndexOf(39, 29, 40, 30, 1, 1));
        }

        // Grade 3 x 9 sobre 30 x 90: células de 10 colunas e 10 linhas; índice = zy * 3 + zx.
        [TestCase(0, 0, 0)]
        [TestCase(29, 0, 2)]
        [TestCase(0, 89, 24)]
        [TestCase(29, 89, 26)]
        [TestCase(9, 9, 0)]
        [TestCase(10, 10, 4)]
        [TestCase(19, 19, 4)]
        [TestCase(20, 20, 8)]
        public void TheCorners_AndTheEdgesOfTheCells_FallInTheRightPlane(int col, int row, int expected)
        {
            Assert.AreEqual(expected, MapWaterZones.IndexOf(col, row, 30, 90, 3, 9));
        }

        [Test]
        public void ANonSquareMap_DividesEachAxisByItsOwnSize()
        {
            // 20 colunas por 6 linhas, grade 4 x 2: a última coluna é a célula 3 e a última linha a 1.
            Assert.AreEqual(1 * 4 + 3, MapWaterZones.IndexOf(19, 5, 20, 6, 4, 2));
            Assert.AreEqual(0 * 4 + 3, MapWaterZones.IndexOf(19, 2, 20, 6, 4, 2));
            Assert.AreEqual(1 * 4 + 0, MapWaterZones.IndexOf(4, 3, 20, 6, 4, 2));
        }

        [Test]
        public void AnInexactDivision_UsesIntegerDivision_AndNeverLeavesTheGrid()
        {
            // 200 por 7: col * 7 / 200 com divisão inteira. A coluna 28 ainda é a célula 0 (196 / 200) e a 29 já é a 1 (203 / 200).
            Assert.AreEqual(0, MapWaterZones.IndexOf(28, 0, 200, 200, 7, 7));
            Assert.AreEqual(1, MapWaterZones.IndexOf(29, 0, 200, 200, 7, 7));
            Assert.AreEqual(6, MapWaterZones.IndexOf(199, 0, 200, 200, 7, 7));
            Assert.AreEqual(48, MapWaterZones.IndexOf(199, 199, 200, 200, 7, 7));
        }

        [TestCase(200, 200, 7, 7)]
        [TestCase(30, 90, 3, 9)]
        [TestCase(20, 6, 4, 2)]
        [TestCase(5, 5, 1, 1)]
        public void EveryCube_IsInExactlyOnePlane_AndEveryPlaneHasCubes(int width, int height, int splitW, int splitH)
        {
            var count = new int[splitW * splitH];
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
            {
                int index = MapWaterZones.IndexOf(col, row, width, height, splitW, splitH);
                Assert.That(index, Is.InRange(0, count.Length - 1), $"cube ({col}, {row})");
                count[index]++;
            }

            Assert.AreEqual(width * height, System.Linq.Enumerable.Sum(count));
            Assert.That(count, Has.None.EqualTo(0), "every plane owns at least one cube");
        }

        // T12.5: o importador (RoWaterZones) e o runtime (IndexOf) usam a mesma convenção.
        [TestCase(200, 200, 7, 7)]
        [TestCase(30, 90, 3, 9)]
        [TestCase(20, 6, 4, 2)]
        public void TheImporterPlaneOfACube_EqualsTheRuntimeIndex(int width, int height, int splitW, int splitH)
        {
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
                Assert.AreEqual(MapWaterZones.IndexOf(col, row, width, height, splitW, splitH),
                    Core.Water.RoWaterZones.PlaneOf(col, row, width, height, splitW, splitH), $"cube ({col}, {row})");
        }

        static MapSettings WithRswWater(int major, int minor)
        {
            var rsw = new RoRsw { VersionMajor = major, VersionMinor = minor, Water = new RoRswWater(12f, 4, 0.7f, 5f, 80f, 9) };
            return RoMapSettingsBuilder.Build(rsw, 6, 2, 10f, "1.7", "1.2");
        }

        [Test]
        public void TryGetWater_ReturnsThePlaneOfTheCube()
        {
            var settings = WithRswWater(2, 6);
            var zones = new[]
            {
                new MapWaterZone { Level = -2f, Type = 10, WaveHeight = 0.1f, WaveSpeed = 1f, WavePitch = 50f, AnimPeriod = 3 },
                new MapWaterZone { Level = -0.7f, Type = 11, WaveHeight = 0.1f, WaveSpeed = 1f, WavePitch = 50f, AnimPeriod = 3 },
                new MapWaterZone { Level = -3f, Type = 10, WaveHeight = 0.1f, WaveSpeed = 1f, WavePitch = 50f, AnimPeriod = 3 },
            };
            settings.AssignWaterZones(3, 1, zones);

            Assert.IsTrue(settings.TryGetWater(0, 0, out var first));
            Assert.IsTrue(settings.TryGetWater(2, 1, out var middle));
            Assert.IsTrue(settings.TryGetWater(5, 1, out var last));

            Assert.AreEqual(-2f, first.Level);
            Assert.AreEqual(-0.7f, middle.Level, "column 2 of 6 is in cell 1 of 3");
            Assert.AreEqual(-3f, last.Level);
        }

        [Test]
        public void TryGetWater_OnARswMap_ReturnsTheScalarWaterAsOnePlane()
        {
            var settings = WithRswWater(2, 1);

            Assert.IsTrue(settings.TryGetWater(3, 1, out var zone));
            Assert.AreEqual((settings.WaterLevel, 4, settings.WaveHeight, 5f, 80f, 9),
                (zone.Level, zone.Type, zone.WaveHeight, zone.WaveSpeed, zone.WavePitch, zone.AnimPeriod));
            Assert.AreEqual(0, settings.WaterZones.Length, "the RSW has no zones");
        }

        [Test]
        public void TryGetWater_WithoutWater_ReturnsFalse()
        {
            var settings = WithRswWater(1, 0);   // RSW < 1.3 não tem água

            Assert.IsFalse(settings.TryGetWater(0, 0, out _));
        }
    }
}
