using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00DC (ZC_MEMBER_NEWENTRY), 28 bytes. Alguém entrou na sala (SPEC-0022 FR-26).
    /// Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.ROOM_MEMBER_ENTRY, Size)]
    public readonly struct ROOM_MEMBER_ENTRY
    {
        public const int Size = 28;
        const int NameBytes = 24;

        /// <summary>Ocupação depois da entrada.</summary>
        public readonly ushort Users;
        public readonly string Name;

        public ROOM_MEMBER_ENTRY(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Users = r.ReadUInt16();
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            r.EnsureConsumed();
        }
    }
}
