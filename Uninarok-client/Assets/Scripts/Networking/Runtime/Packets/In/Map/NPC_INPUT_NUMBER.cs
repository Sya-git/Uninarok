using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x0142, 6 bytes. Pede um número (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.5.</summary>
    public readonly struct NPC_INPUT_NUMBER
    {
        public readonly uint NpcId;

        public NPC_INPUT_NUMBER(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
