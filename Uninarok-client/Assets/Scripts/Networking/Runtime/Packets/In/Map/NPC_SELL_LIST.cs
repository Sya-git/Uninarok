using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00C7 (<c>ZC_PC_SELL_ITEMLIST</c>), variável. Lista de venda da loja de NPC, com itens de
    /// 10 bytes (SPEC-0029 plano 4.1). Pacote frio: aloca o array de itens na decodificação.
    /// </summary>
    [InPacket(PacketIds.NPC_SELL_LIST, Size)]
    public readonly struct NPC_SELL_LIST
    {
        public const int Size = -1;
        public const int ItemSize = 10;

        public readonly struct Item
        {
            /// <summary>O slot mais 2, o mesmo índice do inventário.</summary>
            public readonly ushort Index;
            public readonly uint Price, OverchargePrice;

            internal Item(ref PacketReader r)
            {
                Index = r.ReadUInt16();
                Price = r.ReadUInt32();
                OverchargePrice = r.ReadUInt32();
            }
        }

        public readonly Item[] Items;

        public NPC_SELL_LIST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            if (r.Remaining % ItemSize != 0)
                throw new PacketFormatException($"NPC_SELL_LIST item list of {r.Remaining} byte(s) is not a multiple of {ItemSize}");
            Items = new Item[r.Remaining / ItemSize];
            for (int i = 0; i < Items.Length; i++) Items[i] = new Item(ref r);
            r.EnsureConsumed();
        }
    }
}
