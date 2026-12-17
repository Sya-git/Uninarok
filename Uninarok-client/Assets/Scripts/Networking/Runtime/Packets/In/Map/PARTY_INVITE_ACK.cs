using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x02C5 (ZC_PARTY_JOIN_REQ_ACK), 30 bytes.
    /// Resultado de um convite para o grupo (SPEC-0031 FR-3). Aloca o texto.
    /// </summary>
    [InPacket(PacketIds.PARTY_INVITE_ACK, Size)]
    public readonly struct PARTY_INVITE_ACK
    {
        public const int Size = 30;
        private const int NameBytes = 24;

        /// <summary>Nome do convidado; vazio se ele não foi encontrado.</summary>
        public readonly string Name;
        /// <summary>Código do Hercules (0 já em grupo, 1 recusado, 2 aceito...).</summary>
        public readonly int Result;

        public PARTY_INVITE_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            Result = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
