using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x01E8 (CZ_MAKE_GROUP2), 28 bytes.
    /// Cria um grupo (SPEC-0031 FR-2).
    /// Pacote frio: guarda o texto.
    /// </summary>
    [OutPacket(PacketIds.PARTY_CREATE, Size)]
    public readonly struct PARTY_CREATE : IOutgoingPacket
    {
        public const int Size = 28;
        /// <summary>Campo do nome no fio, com o NUL: o nome é cortado em 23 bytes.</summary>
        public const int NameBytes = 24;

        /// <summary>Nome do grupo.</summary>
        public readonly string Name;
        /// <summary>Coleta de itens: 0 cada um, 1 grupo.</summary>
        public readonly byte Pickup;
        /// <summary>Divisão de itens: 0 individual, 1 compartilhada.</summary>
        public readonly byte Share;

        public PARTY_CREATE(string name, byte pickup, byte share)
        {
            Name = name;
            Pickup = pickup;
            Share = share;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PARTY_CREATE);
            WireText.WriteString(ref w, NameBytes, Name);
            w.WriteByte(Pickup);
            w.WriteByte(Share);
        }
    }
}
