using NUnit.Framework;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Gnd;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using GrfGnd = GRF.FileFormats.GndFormat.Gnd;

namespace Uninarok.RoImport.Tests.Gnd
{
    // TASKS-0006 T12.2 (FR-33, PLAN-0006 4.11): o reader copia os blocos de água do GND (Gnd.Water do GRF) para RoGnd.Water.
    // Os valores esperados são os do levantamento de 2026-12-20 lidos dos GRFs; a comparação com o próprio GRF confere a cópia.
    [Category(GrfTestData.Category)]
    public class RoGndWaterReaderTests
    {
        static RoGnd Read(string map, out GrfGnd grf)
        {
            byte[] bytes = GrfTestData.MapFile(map, ".gnd");
            Assert.IsTrue(RoGndReader.TryRead(RoPath.Parse(map + ".gnd"), bytes, new RoReport(), out var gnd, out var reason), reason);
            grf = new GrfGnd((GRF.MultiType)bytes);
            return gnd;
        }

        // mapa, divisão (largura x altura), zonas, tipo, altura da onda, velocidade, pitch, período do primeiro plano
        [TestCase("1@iwp", 1, 1, 1, 10, 1f, 1f, 2f, 3)]
        [TestCase("bl_grass", 1, 1, 1, 0, 1f, 2f, 50f, 3)]
        public void ASinglePlaneMap_HasOneZone(string map, int splitW, int splitH, int zones, int type, float height, float speed, float pitch, int period)
        {
            var gnd = Read(map, out _);

            Assert.IsNotNull(gnd.Water, "GND 1.8 and 1.9 carry the water block");
            Assert.AreEqual((splitW, splitH, zones), (gnd.Water.SplitWidth, gnd.Water.SplitHeight, gnd.Water.Zones.Length));
            var z = gnd.Water.Zones[0];
            Assert.AreEqual((type, height, speed, pitch, period), (z.Type, z.WaveHeight, z.WaveSpeed, z.WavePitch, z.TextureCycling));
        }

        // Níveis das 27 zonas do icecastle, na ordem do arquivo (lidos do GRF em 2026-12-20).
        static readonly float[] IcecastleLevels =
        {
            20, 20, 20, 20, 20, 20, 20, 20, 20, 7, 7, 20, 7, 7, 20, 20, 3, 20, 20, -34, 20, 20, -71, 20, 20, -105, 20
        };

        [Test]
        public void Icecastle_HasTheSurveyGrid_WithItsRealLevels()
        {
            var gnd = Read("icecastle", out _);

            Assert.AreEqual((3, 9, 27), (gnd.Water.SplitWidth, gnd.Water.SplitHeight, gnd.Water.Zones.Length));
            CollectionAssert.AreEqual(IcecastleLevels, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(gnd.Water.Zones, z => z.Level)));
            foreach (var z in gnd.Water.Zones)
                Assert.AreEqual((10, 1f, 1f, 50f, 3), (z.Type, z.WaveHeight, z.WaveSpeed, z.WavePitch, z.TextureCycling));
        }

        [Test]
        public void JorBack3_HasTheSurveyGrid_WithOneLevelAndOneException()
        {
            var gnd = Read("jor_back3", out _);

            Assert.AreEqual((8, 8, 64), (gnd.Water.SplitWidth, gnd.Water.SplitHeight, gnd.Water.Zones.Length));
            for (int i = 0; i < gnd.Water.Zones.Length; i++)
            {
                var z = gnd.Water.Zones[i];
                Assert.AreEqual((i == 49 ? 100f : -28f, 10, 0.5f, 2f, 50f, 3),
                    (z.Level, z.Type, z.WaveHeight, z.WaveSpeed, z.WavePitch, z.TextureCycling), $"zone {i}");
            }
        }

        [TestCase("icecastle")]
        [TestCase("jor_back3")]
        [TestCase("1@iwp")]
        [TestCase("bl_grass")]
        public void EveryZone_EqualsWhatTheGrfReads_InFileOrder(string map)
        {
            var gnd = Read(map, out var grf);

            Assert.AreEqual(grf.Water.WaterSplitWidth, gnd.Water.SplitWidth);
            Assert.AreEqual(grf.Water.WaterSplitHeight, gnd.Water.SplitHeight);
            Assert.AreEqual(grf.Water.Zones.Count, gnd.Water.Zones.Length);
            for (int i = 0; i < gnd.Water.Zones.Length; i++)
            {
                var g = grf.Water.Zones[i];
                var z = gnd.Water.Zones[i];
                Assert.AreEqual((g.Level, g.Type, g.WaveHeight, g.WaveSpeed, g.WavePitch, g.TextureCycling),
                    (z.Level, z.Type, z.WaveHeight, z.WaveSpeed, z.WavePitch, z.TextureCycling), $"{map} zone {i}");
            }
        }

        [Test]
        public void AGnd17_HasNoWaterBlock()
        {
            var report = new RoReport();
            byte[] bytes = GndTestData.MapBytes("prontera");
            Assert.IsTrue(RoGndReader.TryRead(RoPath.Parse("prontera.gnd"), bytes, report, out var gnd, out var reason), reason);

            Assert.IsNull(gnd.Water);
        }
    }
}
