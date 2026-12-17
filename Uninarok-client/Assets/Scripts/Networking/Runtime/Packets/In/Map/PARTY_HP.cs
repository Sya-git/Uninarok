using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x080E (ZC_NOTIFY_HP_TO_GROUPM), 14 bytes.
    /// HP de um membro do grupo (SPEC-0031 FR-4). Não aloca.
    /// </summary>
    [InPacket(PacketIds.PARTY_HP, Size)]
    public readonly struct PARTY_HP
    {
        public const int Size = 14;

        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>HP atual.</summary>
        public readonly int Hp;
        /// <summary>HP máximo.</summary>
        public readonly int MaxHp;

        public PARTY_HP(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            AccountId = r.ReadUInt32();
            Hp = r.ReadInt32();
            MaxHp = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
