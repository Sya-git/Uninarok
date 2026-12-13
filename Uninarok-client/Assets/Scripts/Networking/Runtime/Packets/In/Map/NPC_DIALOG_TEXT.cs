using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00B4, variável. Fala do NPC (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.4.</summary>
    public readonly struct NPC_DIALOG_TEXT
    {
        public readonly uint NpcId;
        public readonly string Text;

        public NPC_DIALOG_TEXT(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
