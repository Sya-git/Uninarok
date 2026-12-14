using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x00E3 (CZ_EXIT_ROOM), 2 bytes.
    /// Sai da sala de chat (SPEC-0022 FR-28).
    /// </summary>
    [OutPacket(PacketIds.ROOM_LEAVE, Size)]
    public readonly struct ROOM_LEAVE : IOutgoingPacket
    {
        public const int Size = 2;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.ROOM_LEAVE);
        }
    }
}
