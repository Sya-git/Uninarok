using NUnit.Framework;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-4, FR-5 (plan 4.1, 6): ZC_ACK_REQ_DISCONNECT (0x018B), 4 bytes, Result W: 0 aceita, 1 recusa.
    // Escrito antes do pacote (T1.1): o corpo usa só bytes literais, sem o tipo DISCONNECT_ACK, para o assembly compilar até T1.2.
    public class DisconnectAckPacketTests
    {
        private static readonly byte[] WireAccepted = { 0x8B, 0x01, 0x00, 0x00 };
        private static readonly byte[] WireRefused = { 0x8B, 0x01, 0x01, 0x00 };
        private static readonly byte[] PayloadAccepted = { 0x00, 0x00 };
        private static readonly byte[] PayloadRefused = { 0x01, 0x00 };

        [Test]
        [Ignore("pending T1.2")]
        public void Size_IsFourBytes()
        {
            Assert.AreEqual(4, WireAccepted.Length, "DISCONNECT_ACK tem 4 bytes");
            Assert.AreEqual(4, WireRefused.Length, "DISCONNECT_ACK tem 4 bytes");
            Assert.AreEqual(2, PayloadAccepted.Length, "o payload não traz o id de 2 bytes");
            Assert.Fail("pending T1.2");
        }

        [Test]
        [Ignore("pending T1.2")]
        public void Decode_ResultZero_IsAccepted()
        {
            // Result 0: o servidor aceitou o pedido de saída (FR-4)
            Assert.AreEqual(PayloadAccepted.Length, 2);
            Assert.Fail("pending T1.2");
        }

        [Test]
        [Ignore("pending T1.2")]
        public void Decode_ResultOne_IsRefused()
        {
            // Result 1: recusa por luta recente ou por esconder-se (FR-5); é o único caminho de recusa
            Assert.AreEqual(PayloadRefused.Length, 2);
            Assert.Fail("pending T1.2");
        }
    }
}
