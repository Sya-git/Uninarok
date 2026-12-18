using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Stub de T1.1 (SPEC-0029 plano 4.1): servidor de mapa para cliente, 0x00C7, variável. T1.2 implementa.</summary>
    public readonly struct NPC_SELL_LIST
    {
        public readonly struct Item
        {
            public readonly ushort Index;
            public readonly uint Price, OverchargePrice;
        }

        public readonly Item[] Items;

        public NPC_SELL_LIST(ReadOnlySpan<byte> payload) => throw new NotImplementedException("pending T1.2");
    }
}
