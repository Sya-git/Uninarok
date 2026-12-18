using System;
using Uninarok.Networking.Core.Transport;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Stub de T1.1 (SPEC-0029 plano 4.1): cliente para servidor de mapa, 0x00C5, 7 bytes. T1.2 implementa.</summary>
    public readonly struct NPC_SHOP_CHOICE : IOutgoingPacket
    {
        public const byte Buy = 0;
        public const byte Sell = 1;

        public NPC_SHOP_CHOICE(uint npcId, byte type) { }

        public int WireSize => throw new NotImplementedException("pending T1.2");

        public void Serialize(Span<byte> destination) => throw new NotImplementedException("pending T1.2");
    }
}
