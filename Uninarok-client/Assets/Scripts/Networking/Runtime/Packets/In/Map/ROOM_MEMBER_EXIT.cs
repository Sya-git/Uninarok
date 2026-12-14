using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00DD (ZC_MEMBER_EXIT), 29 bytes. Alguém saiu da sala ou foi expulso (SPEC-0022 FR-26, FR-27).
    /// Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.ROOM_MEMBER_EXIT, Size)]
    public readonly struct ROOM_MEMBER_EXIT
    {
        public const int Size = 29;
        const int NameBytes = 24;

        /// <summary>Ocupação depois da saída.</summary>
        public readonly ushort Users;
        public readonly string Name;
        public readonly bool Kicked;

        public ROOM_MEMBER_EXIT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Users = r.ReadUInt16();
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            Kicked = r.ReadByte() != 0;
            r.EnsureConsumed();
        }
    }
}
