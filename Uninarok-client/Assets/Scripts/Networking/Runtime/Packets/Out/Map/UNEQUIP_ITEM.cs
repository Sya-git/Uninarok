using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00AB (pUnequipItem), 4 bytes. Pede para retirar um item vestido (SPEC-0027 FR-6).</summary>
    [OutPacket(PacketIds.UNEQUIP_ITEM, Size)]
    public readonly struct UNEQUIP_ITEM : IOutgoingPacket
    {
        public const int Size = 4;

        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;

        public UNEQUIP_ITEM(ushort index)
        {
            Index = index;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.UNEQUIP_ITEM);
            w.WriteUInt16(Index);
        }
    }
}
