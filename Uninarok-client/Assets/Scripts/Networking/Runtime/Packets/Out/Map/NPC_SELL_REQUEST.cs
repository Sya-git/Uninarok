using System;
using Uninarok.Networking.Core.Transport;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Stub de T1.1 (SPEC-0029 plano 4.1): cliente para servidor de mapa, 0x00C9, variável. T1.2 implementa.</summary>
    public readonly struct NPC_SELL_REQUEST : IOutgoingPacket
    {
        public readonly struct Entry
        {
            public Entry(ushort index, ushort amount) { }
        }

        public NPC_SELL_REQUEST(Entry[] entries) { }

        public int WireSize => throw new NotImplementedException("pending T1.2");

        public void Serialize(Span<byte> destination) => throw new NotImplementedException("pending T1.2");
    }
}
