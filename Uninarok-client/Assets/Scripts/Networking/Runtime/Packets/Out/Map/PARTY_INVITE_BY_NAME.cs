using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x02C4 (CZ_PARTY_JOIN_REQ), 26 bytes.
    /// Convida um personagem para o grupo pelo nome (SPEC-0031 FR-3).
    /// Pacote frio: guarda o texto.
    /// </summary>
    [OutPacket(PacketIds.PARTY_INVITE_BY_NAME, Size)]
    public readonly struct PARTY_INVITE_BY_NAME : IOutgoingPacket
    {
        public const int Size = 26;
        /// <summary>Campo do nome no fio, com o NUL: o nome é cortado em 23 bytes.</summary>
        public const int NameBytes = 24;

        /// <summary>Nome do personagem convidado.</summary>
        public readonly string Name;

        public PARTY_INVITE_BY_NAME(string name)
        {
            Name = name;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PARTY_INVITE_BY_NAME);
            WireText.WriteString(ref w, NameBytes, Name);
        }
    }
}
