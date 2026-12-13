using System;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x02F1, 2 bytes. Fim da barra de progresso (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.9.</summary>
    public readonly struct PROGRESS_DONE
    {
        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
