using System;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00F7, 2 bytes. Fecha o armazém (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.9.</summary>
    public readonly struct STORAGE_CLOSE_REQUEST
    {
        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
