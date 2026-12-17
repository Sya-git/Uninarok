using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-7 (PLAN-0024 §4.2, T1.7): ressurreição no lugar pelo OwnLeave.
    // Test-first: os corpos reais entram em T1.8, junto com o OwnLeave.
    public class OwnLeaveTests
    {
        // Cadeia de itens de ressurreição: 7621, 6293, 6316.
        [Ignore("pending T1.8")]
        [TestCase(7621)]
        [TestCase(6293)]
        [TestCase(6316)]
        public void CanResurrect_ComItemDaCadeiaEMorto_EVerdadeiro(int itemId)
        {
            Assert.Fail("pending T1.8: item " + itemId);
        }

        [Ignore("pending T1.8")]
        [Test]
        public void CanResurrect_SemItem_EFalso()
        {
            Assert.Fail("pending T1.8");
        }

        [Ignore("pending T1.8")]
        [Test]
        public void CanResurrect_ComItemEVivo_EFalso()
        {
            Assert.Fail("pending T1.8");
        }

        // Envia 0x0292 (STANDING_RESURRECTION).
        [Ignore("pending T1.8")]
        [Test]
        public void ResurrectInPlace_EnviaPacote0x0292()
        {
            Assert.Fail("pending T1.8");
        }
    }
}
