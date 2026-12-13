using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00F2, 6 bytes. Quantidade de itens do armazém aberto (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.6.</summary>
    public readonly struct STORAGE_COUNT
    {
        public readonly ushort Amount;
        public readonly ushort Max;

        public STORAGE_COUNT(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
