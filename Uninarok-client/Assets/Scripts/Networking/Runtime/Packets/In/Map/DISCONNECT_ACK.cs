using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Map server to client, 0x018B (ZC_ACK_REQ_DISCONNECT), 4 bytes. Result 0 aceita o pedido de saída; 1 recusa (SPEC-0024 FR-4, FR-5).
    /// </summary>
    [InPacket(PacketIds.DISCONNECT_ACK, Size)]
    public readonly struct DISCONNECT_ACK
    {
        public const int Size = 4;

        public readonly ushort Result;

        public DISCONNECT_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Result = r.ReadUInt16();
            r.EnsureConsumed();
        }
    }
}
