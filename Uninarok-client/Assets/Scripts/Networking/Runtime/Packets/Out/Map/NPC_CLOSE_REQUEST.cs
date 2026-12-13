using System;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x0146, 6 bytes. Botão Fechar (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.8.</summary>
    public readonly struct NPC_CLOSE_REQUEST
    {
        public readonly uint NpcId;

        public NPC_CLOSE_REQUEST(uint npcId) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
