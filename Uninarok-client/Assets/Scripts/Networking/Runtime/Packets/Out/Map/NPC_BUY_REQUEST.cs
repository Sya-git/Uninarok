using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para servidor de mapa, 0x00C8 (<c>CZ_PC_PURCHASE_ITEMLIST</c>), variável. Pedido de compra com entradas de 6 bytes;
    /// equipamento com várias unidades vai em várias entradas de 1 (SPEC-0029 plano 4.1). Pacote frio: guarda o array de entradas.
    /// </summary>
    [OutPacket(PacketIds.NPC_BUY_REQUEST, Size)]
    public readonly struct NPC_BUY_REQUEST : IOutgoingPacket
    {
        public const int Size = -1;
        const int HeaderSize = 4;
        const int EntrySize = 6;

        public readonly struct Entry
        {
            public readonly ushort Amount;
            public readonly uint ItemId;

            public Entry(ushort amount, uint itemId)
            {
                Amount = amount;
                ItemId = itemId;
            }
        }

        public readonly Entry[] Entries;

        public NPC_BUY_REQUEST(Entry[] entries) => Entries = entries;

        public int WireSize => HeaderSize + Entries.Length * EntrySize;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.NPC_BUY_REQUEST);
            w.WriteUInt16((ushort)WireSize);
            for (int i = 0; i < Entries.Length; i++)
            {
                w.WriteUInt16(Entries[i].Amount);
                w.WriteUInt32(Entries[i].ItemId);
            }
        }
    }
}
