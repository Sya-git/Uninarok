using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00C2 (ZC_USER_COUNT), 6 bytes. Jogadores online, resposta a <c>USER_COUNT_REQUEST</c> (SPEC-0022 FR-18).</summary>
    [InPacket(PacketIds.USER_COUNT, Size)]
    public readonly struct USER_COUNT
    {
        public const int Size = 6;

        public readonly int Count;

        public USER_COUNT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Count = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
