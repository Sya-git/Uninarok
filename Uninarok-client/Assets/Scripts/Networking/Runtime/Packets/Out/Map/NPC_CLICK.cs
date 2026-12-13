using System;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0090, 7 bytes. Inicia a conversa com um NPC (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.7.</summary>
    public readonly struct NPC_CLICK
    {
        public readonly uint NpcId;
        public readonly byte Type;

        public NPC_CLICK(uint npcId) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
