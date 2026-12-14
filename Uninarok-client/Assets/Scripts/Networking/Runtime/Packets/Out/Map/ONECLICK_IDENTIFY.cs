using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0A35 (CZ_REQ_ONECLICK_ITEMIDENTIFY), 4 bytes. Identifica um item gastando uma lupa, sem abrir a lista (SPEC-0026 FR-15, plan H6).</summary>
    [OutPacket(PacketIds.ONECLICK_IDENTIFY, Size)]
    public readonly struct ONECLICK_IDENTIFY : IOutgoingPacket
    {
        public const int Size = 4;

        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;

        public ONECLICK_IDENTIFY(ushort index)
        {
            Index = index;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.ONECLICK_IDENTIFY);
            w.WriteUInt16(Index);
        }
    }
}
