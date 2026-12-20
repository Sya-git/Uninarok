using NUnit.Framework;
using Uninarok.RoImport.Core.Rsw;
using Uninarok.RoImport.Core.Water;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T11.2 (FR-14, FR-31, D22, D25): a água por versão do RSW. Sem bytes: RoRsw em memória.
    [Ignore("pending T11.3")]
    public class RoWaterRulesTests
    {
        static RoRsw Rsw(int major, int minor, float level = 12f) => new RoRsw
        {
            VersionMajor = major,
            VersionMinor = minor,
            Water = new RoRswWater(level, 4, 0.7f, 5f, 80f, 9)
        };

        [TestCase(1, 0)]
        [TestCase(1, 2)]
        public void BeforeVersion13_ThereIsNoWater(int major, int minor)
        {
            bool has = RoWaterRules.TryResolve(Rsw(major, minor), false, out _, out bool unsupported);

            Assert.IsFalse(has);
            Assert.IsFalse(unsupported, "an old file is not an unsupported source");
        }

        [TestCase(1, 3)]
        [TestCase(1, 7)]
        public void From13To17_OnlyTheLevelComesFromTheFile_WithDefaultsForTheRest(int major, int minor)
        {
            bool has = RoWaterRules.TryResolve(Rsw(major, minor, level: 12f), false, out var water, out bool unsupported);

            Assert.IsTrue(has);
            Assert.IsFalse(unsupported);
            Assert.AreEqual(12f, water.Level);
            Assert.AreEqual(0, water.Type);
            Assert.AreEqual(0.2f, water.WaveHeight, 1e-6f);
            Assert.AreEqual(2f, water.WaveSpeed);
            Assert.AreEqual(50f, water.WavePitch);
            Assert.AreEqual(3, water.TextureCycling);
        }

        [TestCase(1, 8)]
        [TestCase(1, 9)]
        [TestCase(2, 1)]
        [TestCase(2, 5)]
        public void FromVersion18_EverythingComesFromTheFile(int major, int minor)
        {
            bool has = RoWaterRules.TryResolve(Rsw(major, minor), false, out var water, out bool unsupported);

            Assert.IsTrue(has);
            Assert.IsFalse(unsupported);
            Assert.AreEqual((12f, 4, 0.7f, 5f, 80f), (water.Level, water.Type, water.WaveHeight, water.WaveSpeed, water.WavePitch));
        }

        [Test]
        public void TheAnimationPeriod_ComesFromTheFile_FromVersion19()
        {
            RoWaterRules.TryResolve(Rsw(1, 9), false, out var water, out _);

            Assert.AreEqual(9, water.TextureCycling);
        }

        [Test]
        public void ALevelOfZero_IsKeptAsAValidLevel_D25()
        {
            bool has = RoWaterRules.TryResolve(Rsw(2, 1, level: 0f), false, out var water, out _);

            Assert.IsTrue(has);
            Assert.AreEqual(0f, water.Level);
        }

        [TestCase(2, 6)]
        [TestCase(2, 7)]
        public void FromVersion26_TheWaterIsInTheGnd_AndIsNotSupportedYet(int major, int minor)
        {
            bool has = RoWaterRules.TryResolve(Rsw(major, minor), false, out _, out bool unsupported);

            Assert.IsFalse(has, "the RSW level is 0 there; using it would create a phantom water");
            Assert.IsTrue(unsupported);
        }

        [Test]
        public void AGndWithWaterZones_ConvertsWithoutWater_AndIsReported()
        {
            bool has = RoWaterRules.TryResolve(Rsw(2, 1), true, out _, out bool unsupported);

            Assert.IsFalse(has);
            Assert.IsTrue(unsupported);
        }
    }
}
