using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00D6 (ZC_ACK_CREATE_CHATROOM), 3 bytes. Resposta a um <c>ROOM_CREATE</c> (SPEC-0022 FR-23).
    /// </summary>
    [InPacket(PacketIds.ROOM_CREATE_ACK, Size)]
    public readonly struct ROOM_CREATE_ACK
    {
        public const int Size = 3;

        /// <summary>0 criada, 1 limite de salas atingido, 2 nome repetido.</summary>
        public readonly byte Result;

        public ROOM_CREATE_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
