using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x0141, 14 bytes. Base e bônus de um atributo (SPEC-0027 FR-8).</summary>
    public readonly struct STATUS_VALUE
    {
        public readonly uint StatusId;
        public readonly int Base;
        public readonly int Bonus;

        public STATUS_VALUE(ReadOnlySpan<byte> payload) => throw new NotImplementedException();
    }
}
