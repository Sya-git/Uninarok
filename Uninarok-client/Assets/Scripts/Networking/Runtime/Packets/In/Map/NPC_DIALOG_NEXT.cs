using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00B5, 6 bytes. Pede o botão Avançar (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.4.</summary>
    public readonly struct NPC_DIALOG_NEXT
    {
        public readonly uint NpcId;

        public NPC_DIALOG_NEXT(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
