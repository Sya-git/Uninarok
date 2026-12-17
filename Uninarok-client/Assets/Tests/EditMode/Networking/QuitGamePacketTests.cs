using System;
using NUnit.Framework;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-4 (plan 4.1, 6): CZ_REQ_DISCONNECT (0x018A), 4 bytes, Type.W = 0.
    public class QuitGamePacketTests
    {
        private static readonly byte[] ExpectedBytes = { 0x8A, 0x01, 0x00, 0x00 };

        [Test]
        public void Size_IsFourBytes()
        {
            Assert.AreEqual(4, QUIT_GAME.Size);
            Assert.AreEqual(QUIT_GAME.Size, new QUIT_GAME().WireSize, "QUIT_GAME tem 4 bytes");
            Assert.AreEqual(0x018A, PacketIds.QUIT_GAME);
        }

        [Test]
        public void Serialize_WritesIdAndTypeZero()
        {
            // 0x018A little-endian, depois Type.W = 0 (pedido de saída do jogo, não de seleção de personagem)
            var bytes = new byte[QUIT_GAME.Size];
            new QUIT_GAME().Serialize(bytes);
            CollectionAssert.AreEqual(ExpectedBytes, bytes);
        }
    }
}
