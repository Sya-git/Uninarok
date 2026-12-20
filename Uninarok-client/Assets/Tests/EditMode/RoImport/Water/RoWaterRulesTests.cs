using NUnit.Framework;
using Uninarok.RoImport.Core.Gnd;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Rsw;
using Uninarok.RoImport.Core.Water;
using Uninarok.RoImport.Tests.Gnd;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T11.2 (FR-14, FR-31, D22, D25): a água por versão do RSW. Sem bytes: RoRsw em memória.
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

        // TASKS-0006 T12.2 (FR-33, PLAN-0006 4.11, D26): a fonte da água por plano. Ignorados até a T12.5.
        const string Pending = "pending T12.5";

        static RoGnd GndWithZones(params RoGndWaterZone[] zones)
        {
            var gnd = GndTestMaps.Flat(4, 2);
            gnd.Water = new RoGndWater { SplitWidth = zones.Length, SplitHeight = 1, Zones = zones };
            return gnd;
        }

        static RoGndWaterZone GndZone(float level, int type = 10) => new RoGndWaterZone(level, type, 1f, 1f, 50f, 3);

        [TestCase(2, 6)]
        [TestCase(2, 7)]
        [Ignore(Pending)]
        public void Rsw26OrLater_WithGndZones_UsesTheZones_AndIgnoresTheRswLevel(int major, int minor)
        {
            var plan = RoWaterRules.Resolve(Rsw(major, minor, level: 99f), GndWithZones(GndZone(20f), GndZone(7f, 11)), out var issue);

            Assert.IsNull(issue);
            Assert.AreEqual((2, 1, 2), (plan.SplitWidth, plan.SplitHeight, plan.Zones.Length));
            Assert.AreEqual(-2f, plan.Zones[0].Level, 1e-5f, "level in Unity units, as the terrain heights");
            Assert.AreEqual(-0.7f, plan.Zones[1].Level, 1e-5f);
            Assert.AreEqual((10, 11), (plan.Zones[0].Type, plan.Zones[1].Type));
            Assert.AreEqual((0.1f, 1f, 50f, 3), (plan.Zones[0].WaveHeight, plan.Zones[0].WaveSpeed, plan.Zones[0].WavePitch, plan.Zones[0].AnimPeriod));
        }

        [Test, Ignore(Pending)]
        public void Rsw26_WithoutAGnd_ReportsWaterSourceMissing_AndHasNoWater()
        {
            var plan = RoWaterRules.Resolve(Rsw(2, 6), null, out var issue);

            Assert.AreEqual(RoIssueCode.WaterSourceMissing, issue);
            Assert.IsTrue(plan.IsEmpty);
        }

        [Test, Ignore(Pending)]
        public void Rsw26_WithAGndWithoutTheBlockOrWithoutZones_ReportsWaterSourceMissing()
        {
            var noBlock = GndTestMaps.Flat(4, 2);
            var noZones = GndTestMaps.Flat(4, 2);
            noZones.Water = new RoGndWater { SplitWidth = 1, SplitHeight = 1 };

            var a = RoWaterRules.Resolve(Rsw(2, 6), noBlock, out var issueA);
            var b = RoWaterRules.Resolve(Rsw(2, 7), noZones, out var issueB);

            Assert.AreEqual(RoIssueCode.WaterSourceMissing, issueA);
            Assert.AreEqual(RoIssueCode.WaterSourceMissing, issueB);
            Assert.IsTrue(a.IsEmpty);
            Assert.IsTrue(b.IsEmpty);
        }

        [Test, Ignore(Pending)]
        public void RswBefore26_WithGndZones_UsesTheRsw_AsOneUnitPlane()
        {
            var plan = RoWaterRules.Resolve(Rsw(2, 1, level: 12f), GndWithZones(GndZone(20f), GndZone(7f)), out var issue);

            Assert.IsNull(issue);
            Assert.AreEqual((1, 1, 1), (plan.SplitWidth, plan.SplitHeight, plan.Zones.Length));
            Assert.AreEqual(-1.2f, plan.Zones[0].Level, 1e-5f);
            Assert.AreEqual((4, 5f, 80f, 9), (plan.Zones[0].Type, plan.Zones[0].WaveSpeed, plan.Zones[0].WavePitch, plan.Zones[0].AnimPeriod));
        }

        [Test, Ignore(Pending)]
        public void RswBefore13_HasNoWater_AndNoIssue()
        {
            var plan = RoWaterRules.Resolve(Rsw(1, 2), GndWithZones(GndZone(20f)), out var issue);

            Assert.IsNull(issue);
            Assert.IsTrue(plan.IsEmpty);
        }
    }
}
