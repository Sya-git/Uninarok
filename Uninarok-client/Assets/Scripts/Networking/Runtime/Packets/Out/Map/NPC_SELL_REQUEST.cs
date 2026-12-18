using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para servidor de mapa, 0x00C9 (<c>CZ_PC_SELL_ITEMLIST</c>), variável. Pedido de venda com entradas de 4 bytes, uma por
    /// índice do inventário (SPEC-0029 plano 4.1). Pacote frio: guarda o array de entradas.
    /// </summary>
    [OutPacket(PacketIds.NPC_SELL_REQUEST, Size)]
    public readonly struct NPC_SELL_REQUEST : IOutgoingPacket
    {
        public const int Size = -1;
        const int HeaderSize = 4;
        const int EntrySize = 4;

        public readonly struct Entry
        {
            public readonly ushort Index, Amount;

            public Entry(ushort index, ushort amount)
            {
                Index = index;
                Amount = amount;
            }
        }

        public readonly Entry[] Entries;

        public NPC_SELL_REQUEST(Entry[] entries) => Entries = entries;

        public int WireSize => HeaderSize + Entries.Length * EntrySize;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.NPC_SELL_REQUEST);
            w.WriteUInt16((ushort)WireSize);
            for (int i = 0; i < Entries.Length; i++)
            {
                w.WriteUInt16(Entries[i].Index);
                w.WriteUInt16(Entries[i].Amount);
            }
        }
    }
}
