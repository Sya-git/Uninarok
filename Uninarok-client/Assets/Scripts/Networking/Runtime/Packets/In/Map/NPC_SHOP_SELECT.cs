using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00C4, 6 bytes. Pergunta se o jogador quer comprar ou vender (SPEC-0028 plan 4.1). Ainda sem lógica: implementado em T1.5.</summary>
    public readonly struct NPC_SHOP_SELECT
    {
        public readonly uint NpcId;

        public NPC_SHOP_SELECT(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
