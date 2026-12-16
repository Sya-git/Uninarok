using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0105 (ZC_DELETE_MEMBER_FROM_GROUP), 31 bytes.
    /// Um membro saiu do grupo, ou a saída foi recusada (SPEC-0031 FR-6). Aloca o texto.
    /// </summary>
    [InPacket(PacketIds.PARTY_MEMBER_LEFT, Size)]
    public readonly struct PARTY_MEMBER_LEFT
    {
        public const int Size = 31;
        private const int NameBytes = 24;

        /// <summary>AID.</summary>
        public readonly uint AccountId;
        /// <summary>Nome do personagem.</summary>
        public readonly string Name;
        /// <summary>0 saiu, 1 expulso, 2 não pode sair neste mapa, 3 não pode expulsar neste mapa.</summary>
        public readonly byte Result;

        public PARTY_MEMBER_LEFT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            AccountId = r.ReadUInt32();
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
