using System;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x01D5, variável. Resposta em texto, com NUL e até 70 bytes mais o NUL (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.8.</summary>
    public readonly struct NPC_TEXT_ANSWER
    {
        public readonly uint NpcId;
        public readonly string Text;

        public NPC_TEXT_ANSWER(uint npcId, string text) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
