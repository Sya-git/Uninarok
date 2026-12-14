using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0998 (CZ_REQ_WEAR_EQUIP), 8 bytes. Pede para vestir um item (SPEC-0026 FR-10).</summary>
    [OutPacket(PacketIds.EQUIP_ITEM, Size)]
    public readonly struct EQUIP_ITEM : IOutgoingPacket
    {
        public const int Size = 8;

        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;
        /// <summary>Máscara de onde vestir.</summary>
        public readonly uint Location;

        public EQUIP_ITEM(ushort index, uint location)
        {
            Index = index;
            Location = location;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.EQUIP_ITEM);
            w.WriteUInt16(Index);
            w.WriteUInt32(Location);
        }
    }
}
