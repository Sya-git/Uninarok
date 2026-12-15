using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x00BC, 6 bytes. Resposta ao pedido de subir um atributo (SPEC-0027 FR-8).</summary>
    public readonly struct STATUS_UP_ACK
    {
        public readonly ushort StatusId;
        public readonly bool Ok;
        public readonly byte Value;

        public STATUS_UP_ACK(ReadOnlySpan<byte> payload) => throw new NotImplementedException();
    }
}
