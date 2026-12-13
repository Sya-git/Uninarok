using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Map server to client, 0x0B41 (<c>PACKET_ZC_ITEM_PICKUP_ACK</c>), 70 bytes. An item came into the inventory (or could not).
    /// What nothing uses yet (options, grade) is skipped.
    /// </summary>
    [InPacket(PacketIds.ITEM_PICKUP_ACK, Size)]
    public readonly struct ITEM_PICKUP_ACK
    {
        public const int Size = 70;

        /// <summary>The inventory slot plus 2.</summary>
        public readonly ushort InventoryIndex;
        /// <summary>The amount added.</summary>
        public readonly ushort Amount;
        public readonly uint ItemId;
        public readonly bool Identified;
        public readonly byte ItemType;
        /// <summary>0 success, else the failure.</summary>
        public readonly byte Result;
        /// <summary>Nível de refino do item.</summary>
        public readonly byte Refine;
        public readonly bool Damaged, Favorite;
        public readonly ItemCards Cards;
        /// <summary>Onde o item pode ser vestido; 0: em lugar nenhum.</summary>
        public readonly uint Location;

        public ITEM_PICKUP_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            InventoryIndex = r.ReadUInt16();
            Amount = r.ReadUInt16();
            ItemId = r.ReadUInt32();
            Identified = r.ReadByte() != 0;
            Damaged = r.ReadByte() != 0;
            Cards = new ItemCards(ref r);
            Location = r.ReadUInt32();
            ItemType = r.ReadByte();
            Result = r.ReadByte();
            r.Skip(4 + 2 + 25); // expiry, bind, options
            Favorite = r.ReadByte() != 0;
            r.Skip(2); // look
            Refine = r.ReadByte();
            r.Skip(1); // grade
            r.EnsureConsumed();
        }
    }
}
