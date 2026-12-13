using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x08D6, 6 bytes. Esvazia o texto da caixa (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.4.</summary>
    public readonly struct NPC_DIALOG_CLEAR
    {
        public readonly uint NpcId;

        public NPC_DIALOG_CLEAR(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
