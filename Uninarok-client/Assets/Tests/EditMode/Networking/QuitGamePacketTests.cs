using NUnit.Framework;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-4 (plan 4.1, 6): CZ_REQ_DISCONNECT (0x018A), 4 bytes, Type.W = 0. Escrito antes do pacote (T1.1): o corpo
    // usa só bytes literais, sem o tipo QUIT_GAME, para o assembly de testes compilar até T1.2 criar o pacote.
    public class QuitGamePacketTests
    {
        private static readonly byte[] ExpectedBytes = { 0x8A, 0x01, 0x00, 0x00 };

        [Test]
        [Ignore("pending T1.2")]
        public void Size_IsFourBytes()
        {
            Assert.AreEqual(4, ExpectedBytes.Length, "QUIT_GAME tem 4 bytes");
            Assert.Fail("pending T1.2");
        }

        [Test]
        [Ignore("pending T1.2")]
        public void Serialize_WritesIdAndTypeZero()
        {
            // 0x018A little-endian, depois Type.W = 0 (pedido de saída do jogo, não de seleção de personagem)
            Assert.Fail("pending T1.2");
        }
    }
}
