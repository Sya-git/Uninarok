using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Client to map server, 0x0368 (CZ_REQNAME2), 6 bytes. Pede o nome de uma unidade visível (SPEC-0021 FR-8).
    /// </summary>
    [OutPacket(PacketIds.REQUEST_UNIT_NAME, Size)]
    public readonly struct REQUEST_UNIT_NAME : IOutgoingPacket
    {
        public const int Size = 6;

        /// <summary>Object ID of the unit.</summary>
        public readonly uint UnitId;

        public REQUEST_UNIT_NAME(uint unitId) => UnitId = unitId;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.REQUEST_UNIT_NAME);
            w.WriteUInt32(UnitId);
        }
    }
}
