using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00E1 (ZC_ROLE_CHANGE), 30 bytes. Um membro passou a ser dono ou deixou de ser (SPEC-0022 FR-27).
    /// Pacote frio: aloca o texto.
    /// </summary>
    [InPacket(PacketIds.ROOM_ROLE_CHANGE, Size)]
    public readonly struct ROOM_ROLE_CHANGE
    {
        public const int Size = 30;
        const int NameBytes = 24;

        /// <summary>Verdadeiro se o nome passa a ser o dono (papel 0 no fio).</summary>
        public readonly bool Owner;
        public readonly string Name;

        public ROOM_ROLE_CHANGE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Owner = r.ReadUInt32() == 0;
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            r.EnsureConsumed();
        }
    }
}
