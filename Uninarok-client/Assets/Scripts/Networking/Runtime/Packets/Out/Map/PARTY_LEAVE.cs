using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x0100 (CZ_REQ_LEAVE_GROUP), 2 bytes.
    /// Sai do grupo (SPEC-0031 FR-6).
    /// </summary>
    [OutPacket(PacketIds.PARTY_LEAVE, Size)]
    public readonly struct PARTY_LEAVE : IOutgoingPacket
    {
        public const int Size = 2;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PARTY_LEAVE);
        }
    }
}
