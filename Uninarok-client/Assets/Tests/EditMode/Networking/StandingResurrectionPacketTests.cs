using System;
using NUnit.Framework;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-7 (plan 4.1, 6): CZ_STANDING_RESURRECTION (0x0292), 2 bytes, sem campos.
    public class StandingResurrectionPacketTests
    {
        private static readonly byte[] ExpectedBytes = { 0x92, 0x02 };

        [Test]
        public void Size_IsTwoBytes()
        {
            Assert.AreEqual(2, STANDING_RESURRECTION.Size);
            Assert.AreEqual(STANDING_RESURRECTION.Size, new STANDING_RESURRECTION().WireSize, "STANDING_RESURRECTION tem 2 bytes");
            Assert.AreEqual(0x0292, PacketIds.STANDING_RESURRECTION);
        }

        [Test]
        public void Serialize_WritesOnlyTheId()
        {
            // 0x0292 little-endian, sem nenhum campo depois do id
            var bytes = new byte[STANDING_RESURRECTION.Size];
            new STANDING_RESURRECTION().Serialize(bytes);
            CollectionAssert.AreEqual(ExpectedBytes, bytes);
        }
    }
}
