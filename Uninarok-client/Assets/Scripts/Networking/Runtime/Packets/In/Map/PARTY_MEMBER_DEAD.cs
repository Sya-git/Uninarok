using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0AB2 (ZC_GROUP_ISALIVE), 7 bytes.
    /// Um membro do grupo morreu ou reviveu (SPEC-0031 FR-19). Não aloca.
    /// </summary>
    [InPacket(PacketIds.PARTY_MEMBER_DEAD, Size)]
    public readonly struct PARTY_MEMBER_DEAD
    {
        public const int Size = 7;

        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>Verdadeiro se morreu, falso se reviveu.</summary>
        public readonly bool Dead;

        public PARTY_MEMBER_DEAD(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            AccountId = r.ReadUInt32();
            Dead = r.ReadByte() != 0;
            r.EnsureConsumed();
        }
    }
}
