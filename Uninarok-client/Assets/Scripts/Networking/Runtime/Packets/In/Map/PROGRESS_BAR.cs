using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x02F0, 10 bytes. Barra de progresso pedida pelo script (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.6.</summary>
    public readonly struct PROGRESS_BAR
    {
        public readonly uint Color;
        public readonly uint Seconds;

        public PROGRESS_BAR(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
