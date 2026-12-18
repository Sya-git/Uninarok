using NUnit.Framework;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-4, FR-5 (plan 4.1, 6): ZC_ACK_REQ_DISCONNECT (0x018B), 4 bytes, Result W: 0 aceita, 1 recusa.
    public class DisconnectAckPacketTests
    {
        private static readonly byte[] WireAccepted = { 0x8B, 0x01, 0x00, 0x00 };
        private static readonly byte[] WireRefused = { 0x8B, 0x01, 0x01, 0x00 };
        private static readonly byte[] PayloadAccepted = { 0x00, 0x00 };
        private static readonly byte[] PayloadRefused = { 0x01, 0x00 };

        [Test]
        public void Size_IsFourBytes()
        {
            Assert.AreEqual(4, DISCONNECT_ACK.Size, "DISCONNECT_ACK tem 4 bytes");
            Assert.AreEqual(0x018B, PacketIds.DISCONNECT_ACK);
            Assert.AreEqual(4, WireAccepted.Length);
            Assert.AreEqual(4, WireRefused.Length);
            Assert.AreEqual(2, PayloadAccepted.Length, "o payload não traz o id de 2 bytes");
        }

        [Test]
        public void Decode_ResultZero_IsAccepted()
        {
            // Result 0: o servidor aceitou o pedido de saída (FR-4)
            Assert.AreEqual(0, new DISCONNECT_ACK(PayloadAccepted).Result);
        }

        [Test]
        public void Decode_ResultOne_IsRefused()
        {
            // Result 1: recusa por luta recente ou por esconder-se (FR-5); é o único caminho de recusa
            Assert.AreEqual(1, new DISCONNECT_ACK(PayloadRefused).Result);
        }
    }
}
