using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0101 (ZC_GROUPINFO_CHANGE), 6 bytes.
    /// Divisão de EXP do grupo (SPEC-0031 FR-7). Não aloca.
    /// </summary>
    [InPacket(PacketIds.PARTY_EXP_OPTION, Size)]
    public readonly struct PARTY_EXP_OPTION
    {
        public const int Size = 6;

        /// <summary>0 cada um, 1 igual, 2 mudança recusada.</summary>
        public readonly uint Exp;

        public PARTY_EXP_OPTION(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Exp = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
