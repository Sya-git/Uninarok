using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Stub de T1.1 (SPEC-0029 plano 4.1): servidor de mapa para cliente, 0x0B77, variável. T1.2 implementa.</summary>
    public readonly struct NPC_BUY_LIST
    {
        public readonly struct Item
        {
            public readonly uint ItemId, Price, DiscountPrice;
            public readonly byte ItemType;
            public readonly ushort ViewSprite;
            public readonly uint Location;
        }

        public readonly Item[] Items;

        public NPC_BUY_LIST(ReadOnlySpan<byte> payload) => throw new NotImplementedException("pending T1.2");
    }
}
