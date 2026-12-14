using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00DA (ZC_REFUSE_ENTER_ROOM), 3 bytes. Entrada em sala recusada (SPEC-0022 FR-25).
    /// </summary>
    [InPacket(PacketIds.ROOM_JOIN_REFUSED, Size)]
    public readonly struct ROOM_JOIN_REFUSED
    {
        public const int Size = 3;

        /// <summary>0 cheia, 1 senha errada, 2 expulso, 4 zeny, 5 nível baixo, 6 nível alto, 7 classe.</summary>
        public readonly byte Result;

        public ROOM_JOIN_REFUSED(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
