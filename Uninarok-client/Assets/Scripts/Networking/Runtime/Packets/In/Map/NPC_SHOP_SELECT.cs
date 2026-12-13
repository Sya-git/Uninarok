using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x00C4, 6 bytes. Pergunta se o jogador quer comprar ou vender (SPEC-0028 plan 4.1).</summary>
    [InPacket(PacketIds.NPC_SHOP_SELECT, Size)]
    public readonly struct NPC_SHOP_SELECT
    {
        public const int Size = 6;

        public readonly uint NpcId;

        public NPC_SHOP_SELECT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            NpcId = r.ReadUInt32();
            r.EnsureConsumed();
        }
    }
}
