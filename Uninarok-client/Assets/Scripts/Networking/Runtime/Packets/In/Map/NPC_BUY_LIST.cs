using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x0B77 (<c>ZC_PC_PURCHASE_ITEMLIST</c>), variável. Lista de compra da loja de NPC, com itens
    /// de 19 bytes (SPEC-0029 plano 4.1). Pacote frio: aloca o array de itens na decodificação.
    /// </summary>
    [InPacket(PacketIds.NPC_BUY_LIST, Size)]
    public readonly struct NPC_BUY_LIST
    {
        public const int Size = -1;
        public const int ItemSize = 19;

        public readonly struct Item
        {
            public readonly uint ItemId, Price, DiscountPrice;
            public readonly byte ItemType;
            public readonly ushort ViewSprite;
            public readonly uint Location;

            internal Item(ref PacketReader r)
            {
                ItemId = r.ReadUInt32();
                Price = r.ReadUInt32();
                DiscountPrice = r.ReadUInt32();
                ItemType = r.ReadByte();
                ViewSprite = r.ReadUInt16();
                Location = r.ReadUInt32();
            }
        }

        public readonly Item[] Items;

        public NPC_BUY_LIST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            if (r.Remaining % ItemSize != 0)
                throw new PacketFormatException($"NPC_BUY_LIST item list of {r.Remaining} byte(s) is not a multiple of {ItemSize}");
            Items = new Item[r.Remaining / ItemSize];
            for (int i = 0; i < Items.Length; i++) Items[i] = new Item(ref r);
            r.EnsureConsumed();
        }
    }
}
