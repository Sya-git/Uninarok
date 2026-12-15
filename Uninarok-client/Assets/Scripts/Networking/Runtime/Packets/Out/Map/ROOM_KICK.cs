using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x00E2 (CZ_REQ_EXPEL_MEMBER), 26 bytes.
    /// O dono expulsa um membro (SPEC-0022 FR-27).
    /// </summary>
    [OutPacket(PacketIds.ROOM_KICK, Size)]
    public readonly struct ROOM_KICK : IOutgoingPacket
    {
        public const int Size = 26;
        const int NameBytes = 24;

        public readonly string Name;

        public ROOM_KICK(string name) => Name = name;

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.ROOM_KICK);
            WireText.WriteString(ref w, NameBytes, Name);
        }
    }
}
