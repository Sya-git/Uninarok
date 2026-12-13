using System;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0143, 10 bytes. Resposta numérica (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.8.</summary>
    public readonly struct NPC_NUMBER_ANSWER
    {
        public readonly uint NpcId;
        public readonly int Value;

        public NPC_NUMBER_ANSWER(uint npcId, int value) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
