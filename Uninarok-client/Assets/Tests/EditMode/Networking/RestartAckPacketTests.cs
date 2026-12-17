using NUnit.Framework;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-3 (plan 4.1, 6): ZC_RESTART_ACK (0x00B3), 3 bytes, Type 1 = autorização para a seleção de personagem.
    // Escrito antes do pacote (T1.1): o corpo usa só bytes literais, sem o tipo RESTART_ACK, para o assembly compilar até T1.2.
    public class RestartAckPacketTests
    {
        private static readonly byte[] WireBytes = { 0xB3, 0x00, 0x01 };
        private static readonly byte[] Payload = { 0x01 };

        [Test]
        [Ignore("pending T1.2")]
        public void Size_IsThreeBytes()
        {
            Assert.AreEqual(3, WireBytes.Length, "RESTART_ACK tem 3 bytes");
            Assert.AreEqual(1, Payload.Length, "o payload não traz o id de 2 bytes");
            Assert.Fail("pending T1.2");
        }

        [Test]
        [Ignore("pending T1.2")]
        public void Decode_TypeOne_IsCharacterSelectGranted()
        {
            // o construtor recebe o payload (ReadOnlySpan<byte>), sem o id; Type 1 é a seleção de personagem
            Assert.Fail("pending T1.2");
        }
    }
}
