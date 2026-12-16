using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x07D8 (ZC_REQ_GROUPINFO_CHANGE_V2), 8 bytes.
    /// Divisão de EXP e regras de item do grupo (SPEC-0031 FR-7). Não aloca.
    /// </summary>
    [InPacket(PacketIds.PARTY_OPTIONS, Size)]
    public readonly struct PARTY_OPTIONS
    {
        public const int Size = 8;

        /// <summary>0 cada um, 1 igual, 2 mudança recusada.</summary>
        public readonly uint Exp;
        /// <summary>Coleta de itens do grupo.</summary>
        public readonly bool SharePickup;
        /// <summary>Divisão de itens compartilhada.</summary>
        public readonly bool ShareLoot;

        public PARTY_OPTIONS(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Exp = r.ReadUInt32();
            SharePickup = r.ReadByte() != 0;
            ShareLoot = r.ReadByte() != 0;
            r.EnsureConsumed();
        }
    }
}
