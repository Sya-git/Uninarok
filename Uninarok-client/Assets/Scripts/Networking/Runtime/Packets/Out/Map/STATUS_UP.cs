using System;
using Uninarok.Networking.Core.Transport;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00BB, 5 bytes. Pede para subir um atributo (SPEC-0027 FR-8).</summary>
    public readonly struct STATUS_UP : IOutgoingPacket
    {
        public readonly ushort StatusId;
        public readonly byte Amount;

        public STATUS_UP(ushort statusId, byte amount) => throw new NotImplementedException();

        public int WireSize => throw new NotImplementedException();

        public void Serialize(Span<byte> destination) => throw new NotImplementedException();
    }
}
