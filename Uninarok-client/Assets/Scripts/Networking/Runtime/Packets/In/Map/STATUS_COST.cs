using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x00BE, 5 bytes. Custo do próximo ponto de um atributo (SPEC-0027 FR-8).</summary>
    public readonly struct STATUS_COST
    {
        public readonly ushort StatusId;
        public readonly byte Cost;

        public STATUS_COST(ReadOnlySpan<byte> payload) => throw new NotImplementedException();
    }
}
