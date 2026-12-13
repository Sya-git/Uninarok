using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00B7, variável. Menu; as opções vêm separadas por ':' (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.4.</summary>
    public readonly struct NPC_DIALOG_MENU
    {
        public readonly uint NpcId;
        public readonly string Options;

        public NPC_DIALOG_MENU(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
