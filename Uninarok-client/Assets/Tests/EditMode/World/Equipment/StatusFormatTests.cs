using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0027 FR-9 (PLAN-0027 4.3, 6): formatos dos valores de combate. Escritos antes do código (T2.6).
    public class StatusFormatTests
    {
        [Ignore("pending T2.7")]
        [Test]
        public void Pair_JoinsTheTwoValues_WithPlus()
        {
            Assert.AreEqual("12 + 45", StatusFormat.Pair(12, 45));
        }

        [Ignore("pending T2.7")]
        [Test]
        public void Pair_OfZeros_ShowsBoth()
        {
            Assert.AreEqual("0 + 0", StatusFormat.Pair(0, 0));
        }

        [Ignore("pending T2.7")]
        [Test]
        public void Aspd_IsTwoHundredMinusAmotionOverTen()
        {
            Assert.AreEqual(150, StatusFormat.Aspd(500));
        }

        [Ignore("pending T2.7")]
        [Test]
        public void Aspd_UsesIntegerDivision()
        {
            Assert.AreEqual(185, StatusFormat.Aspd(155));
        }

        [Ignore("pending T2.7")]
        [Test]
        public void Aspd_OfZero_IsTwoHundred()
        {
            Assert.AreEqual(200, StatusFormat.Aspd(0));
        }
    }
}
