using System;
using Uninarok.Networking.Core.Transport;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x02D8, 10 bytes. Muda uma opção guardada no servidor (SPEC-0027 FR-10).</summary>
    public readonly struct CONFIG_SET : IOutgoingPacket
    {
        public readonly uint Type;
        public readonly uint Value;

        public CONFIG_SET(uint type, uint value) => throw new NotImplementedException();

        public int WireSize => throw new NotImplementedException();

        public void Serialize(Span<byte> destination) => throw new NotImplementedException();
    }
}
