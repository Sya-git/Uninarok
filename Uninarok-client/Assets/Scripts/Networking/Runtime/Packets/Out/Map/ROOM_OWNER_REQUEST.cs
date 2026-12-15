using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x00E0 (CZ_REQ_ROLE_CHANGE), 30 bytes.
    /// Passa a liderança da sala a um membro (SPEC-0022 FR-27).
    /// </summary>
    [OutPacket(PacketIds.ROOM_OWNER_REQUEST, Size)]
    public readonly struct ROOM_OWNER_REQUEST : IOutgoingPacket
    {
        public const int Size = 30;
        const int NameBytes = 24;

        public readonly string Name;

        public ROOM_OWNER_REQUEST(string name) => Name = name;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.ROOM_OWNER_REQUEST);
            w.WriteUInt32(0);   // papel pedido: dono
            WireText.WriteString(ref w, NameBytes, Name);
        }
    }
}
