using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x0103 (CZ_REQ_EXPEL_GROUP_MEMBER), 30 bytes.
    /// Expulsa um membro do grupo (SPEC-0031 FR-6).
    /// Pacote frio: guarda o texto.
    /// </summary>
    [OutPacket(PacketIds.PARTY_EXPEL, Size)]
    public readonly struct PARTY_EXPEL : IOutgoingPacket
    {
        public const int Size = 30;
        /// <summary>Campo do nome no fio, com o NUL: o nome é cortado em 23 bytes.</summary>
        public const int NameBytes = 24;

        /// <summary>AID do membro.</summary>
        public readonly uint AccountId;
        /// <summary>Nome do personagem.</summary>
        public readonly string Name;

        public PARTY_EXPEL(uint accountId, string name)
        {
            AccountId = accountId;
            Name = name;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PARTY_EXPEL);
            w.WriteUInt32(AccountId);
            WireText.WriteString(ref w, NameBytes, Name);
        }
    }
}
