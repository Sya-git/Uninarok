using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x02C6 (ZC_PARTY_JOIN_REQ), 30 bytes.
    /// Convite para entrar em um grupo (SPEC-0031 FR-3). Aloca o texto.
    /// </summary>
    [InPacket(PacketIds.PARTY_INVITE, Size)]
    public readonly struct PARTY_INVITE
    {
        public const int Size = 30;
        private const int NameBytes = 24;

        /// <summary>Id do grupo, devolvido na resposta.</summary>
        public readonly uint PartyId;
        /// <summary>Nome do grupo.</summary>
        public readonly string PartyName;

        public PARTY_INVITE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            PartyId = r.ReadUInt32();
            PartyName = WireText.ReadString(r.ReadSpan(NameBytes));
            r.EnsureConsumed();
        }
    }
}
