using NUnit.Framework;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-7 (plan 4.1, 6): CZ_STANDING_RESURRECTION (0x0292), 2 bytes, sem campos. Escrito antes do pacote (T1.1):
    // o corpo usa só bytes literais, sem o tipo STANDING_RESURRECTION, para o assembly de testes compilar até T1.2.
    public class StandingResurrectionPacketTests
    {
        private static readonly byte[] ExpectedBytes = { 0x92, 0x02 };

        [Test]
        [Ignore("pending T1.2")]
        public void Size_IsTwoBytes()
        {
            Assert.AreEqual(2, ExpectedBytes.Length, "STANDING_RESURRECTION tem 2 bytes");
            Assert.Fail("pending T1.2");
        }

        [Test]
        [Ignore("pending T1.2")]
        public void Serialize_WritesOnlyTheId()
        {
            // 0x0292 little-endian, sem nenhum campo depois do id
            Assert.Fail("pending T1.2");
        }
    }
}
