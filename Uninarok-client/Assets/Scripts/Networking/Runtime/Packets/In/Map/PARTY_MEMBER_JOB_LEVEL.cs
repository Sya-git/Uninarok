using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0ABD (ZC_NOTIFY_MEMBERINFO_TO_GROUPM), 10 bytes.
    /// Classe e nível de um membro do grupo (SPEC-0031 FR-18). Não aloca.
    /// </summary>
    [InPacket(PacketIds.PARTY_MEMBER_JOB_LEVEL, Size)]
    public readonly struct PARTY_MEMBER_JOB_LEVEL
    {
        public const int Size = 10;

        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>Classe (job).</summary>
        public readonly ushort Class;
        /// <summary>Nível base.</summary>
        public readonly ushort Level;

        public PARTY_MEMBER_JOB_LEVEL(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            AccountId = r.ReadUInt32();
            Class = r.ReadUInt16();
            Level = r.ReadUInt16();
            r.EnsureConsumed();
        }
    }
}
