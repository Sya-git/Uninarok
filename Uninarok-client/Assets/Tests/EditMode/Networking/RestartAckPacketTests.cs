using NUnit.Framework;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-3 (plan 4.1, 6): ZC_RESTART_ACK (0x00B3), 3 bytes, Type 1 = autorização para a seleção de personagem.
    public class RestartAckPacketTests
    {
        private static readonly byte[] WireBytes = { 0xB3, 0x00, 0x01 };
        private static readonly byte[] Payload = { 0x01 };

        [Test]
        public void Size_IsThreeBytes()
        {
            Assert.AreEqual(3, RESTART_ACK.Size, "RESTART_ACK tem 3 bytes");
            Assert.AreEqual(0x00B3, PacketIds.RESTART_ACK);
            Assert.AreEqual(3, WireBytes.Length);
            Assert.AreEqual(1, Payload.Length, "o payload não traz o id de 2 bytes");
        }

        [Test]
        public void Decode_TypeOne_IsCharacterSelectGranted()
        {
            // o construtor recebe o payload (ReadOnlySpan<byte>), sem o id; Type 1 é a seleção de personagem
            var ack = new RESTART_ACK(Payload);
            Assert.AreEqual(RESTART.CharacterSelect, ack.Type);
            Assert.AreEqual(1, RESTART.CharacterSelect, "a constante de seleção de personagem é o tipo 1");
        }
    }
}
