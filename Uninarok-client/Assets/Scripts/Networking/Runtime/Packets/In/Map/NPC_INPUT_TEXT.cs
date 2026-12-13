using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x01D4, 6 bytes. Pede um texto (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.5.</summary>
    public readonly struct NPC_INPUT_TEXT
    {
        public readonly uint NpcId;

        public NPC_INPUT_TEXT(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
