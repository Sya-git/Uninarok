using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x07FC (partyleaderchangedType), 10 bytes.
    /// A liderança do grupo passou a outro membro (SPEC-0031 FR-6). Não aloca.
    /// </summary>
    [InPacket(PacketIds.PARTY_LEADER, Size)]
    public readonly struct PARTY_LEADER
    {
        public const int Size = 10;

        /// <summary>AID do líder anterior.</summary>
        public readonly uint PreviousAccountId;
        /// <summary>AID do novo líder.</summary>
        public readonly uint NewAccountId;

        public PARTY_LEADER(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            PreviousAccountId = r.ReadUInt32();
            NewAccountId = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
