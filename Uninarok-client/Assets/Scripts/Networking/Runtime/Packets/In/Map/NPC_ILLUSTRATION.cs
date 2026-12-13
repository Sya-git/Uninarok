using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x01B3, 67 bytes. Mostra ou esconde (posição 255) uma ilustração (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.5.</summary>
    public readonly struct NPC_ILLUSTRATION
    {
        public readonly string Image;
        public readonly byte Position;

        public NPC_ILLUSTRATION(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
