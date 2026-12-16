using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x0202 (CZ_ADD_FRIENDS), 26 bytes.
    /// Pede amizade a um personagem pelo nome (SPEC-0031 FR-10).
    /// Pacote frio: guarda o texto.
    /// </summary>
    [OutPacket(PacketIds.FRIEND_ADD, Size)]
    public readonly struct FRIEND_ADD : IOutgoingPacket
    {
        public const int Size = 26;
        /// <summary>Campo do nome no fio, com o NUL: o nome é cortado em 23 bytes.</summary>
        public const int NameBytes = 24;

        /// <summary>Nome do personagem.</summary>
        public readonly string Name;

        public FRIEND_ADD(string name)
        {
            Name = name;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.FRIEND_ADD);
            WireText.WriteString(ref w, NameBytes, Name);
        }
    }
}
