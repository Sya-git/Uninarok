using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00D8 (ZC_DESTROY_ROOM), 6 bytes. A placa de uma sala sumiu (SPEC-0022 FR-24).
    /// </summary>
    [InPacket(PacketIds.ROOM_REMOVE, Size)]
    public readonly struct ROOM_REMOVE
    {
        public const int Size = 6;

        public readonly uint ChatId;

        public ROOM_REMOVE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            ChatId = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
