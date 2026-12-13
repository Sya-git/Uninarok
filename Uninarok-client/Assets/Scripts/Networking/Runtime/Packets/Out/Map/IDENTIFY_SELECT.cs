using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0178 (CZ_REQ_ITEMIDENTIFY), 4 bytes. Item escolhido na lista de identificação, ou cancelamento (SPEC-0026 FR-16, plan H8).</summary>
    [OutPacket(PacketIds.IDENTIFY_SELECT, Size)]
    public readonly struct IDENTIFY_SELECT : IOutgoingPacket
    {
        public const int Size = 4;

        /// <summary>Índice que cancela a lista.</summary>
        public const short Cancel = -1;

        /// <summary>O slot mais 2, ou <see cref="Cancel"/>.</summary>
        public readonly short Index;

        public IDENTIFY_SELECT(short index)
        {
            Index = index;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.IDENTIFY_SELECT);
            w.WriteInt16(Index);
        }
    }
}
