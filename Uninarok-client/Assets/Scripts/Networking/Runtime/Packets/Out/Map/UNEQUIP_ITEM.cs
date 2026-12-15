using System;
using Uninarok.Networking.Core.Transport;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00AB, 4 bytes. Pede para retirar um item vestido (SPEC-0027 FR-6).</summary>
    public readonly struct UNEQUIP_ITEM : IOutgoingPacket
    {
        public readonly ushort Index;

        public UNEQUIP_ITEM(ushort index) => throw new NotImplementedException();

        public int WireSize => throw new NotImplementedException();

        public void Serialize(Span<byte> destination) => throw new NotImplementedException();
    }
}
