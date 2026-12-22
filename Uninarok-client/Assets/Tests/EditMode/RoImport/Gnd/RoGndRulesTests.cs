using NUnit.Framework;
using Uninarok.RoImport.Core.Gnd;

namespace Uninarok.RoImport.Tests.Gnd
{
    // TASKS-0006 T12.7b (FR-33, PLAN-0006 D38): a tabela de versões do GND; 1.8 e 1.9 usam a regra do 1.7.
    public class RoGndRulesTests
    {
        [TestCase(1, 7)]
        [TestCase(1, 8)]
        [TestCase(1, 9)]
        public void Versions17To19_TakeTheSameRules(int major, int minor)
        {
            Assert.IsTrue(RoGndRules.TryGet(major, minor, out var rules));
            Assert.AreEqual((major, minor), (rules.VersionMajor, rules.VersionMinor));
            Assert.IsTrue(RoGndRules.TryGet(1, 7, out var reference));
            Assert.AreEqual((reference.Diagonal, reference.WallFacing), (rules.Diagonal, rules.WallFacing));
        }

        [TestCase(1, 5)]
        [TestCase(1, 6)]
        [TestCase(1, 10)]
        [TestCase(0, 7)]
        [TestCase(2, 7)]
        [TestCase(2, 0)]
        public void OtherVersions_AreRefused(int major, int minor)
        {
            Assert.IsFalse(RoGndRules.TryGet(major, minor, out _));
        }
    }
}
