using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x02F2, 2 bytes. Cancela a barra de progresso (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.6.</summary>
    public readonly struct PROGRESS_CANCEL
    {
        public PROGRESS_CANCEL(ReadOnlySpan<byte> payload)
        {
        }
    }
}
