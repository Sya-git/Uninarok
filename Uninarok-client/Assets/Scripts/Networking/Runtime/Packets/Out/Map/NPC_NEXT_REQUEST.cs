using System;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00B9, 6 bytes. Botão Avançar (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.7.</summary>
    public readonly struct NPC_NEXT_REQUEST
    {
        public readonly uint NpcId;

        public NPC_NEXT_REQUEST(uint npcId) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
