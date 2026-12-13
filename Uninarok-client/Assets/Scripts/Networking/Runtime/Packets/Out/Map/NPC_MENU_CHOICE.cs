using System;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00B8, 7 bytes. Opção do menu, de 1 a 254; 255 cancela (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.7.</summary>
    public readonly struct NPC_MENU_CHOICE
    {
        public readonly uint NpcId;
        public readonly byte Choice;

        public NPC_MENU_CHOICE(uint npcId, byte choice) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
