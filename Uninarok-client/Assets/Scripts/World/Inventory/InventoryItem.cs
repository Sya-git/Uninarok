using Uninarok.Networking.Data;

namespace Uninarok.World
{
    /// <summary>Aba da janela de inventário (SPEC-0026 FR-4).</summary>
    public enum InventoryTab : byte { Item, Equip, Etc, Fav }

    /// <summary>Um item do inventário, como o servidor o disse (SPEC-0026 FR-4, FR-5; PLAN-0026 4.2).</summary>
    public readonly struct InventoryItem
    {
        /// <summary>Índice do servidor (slot + 2); é a ordem (FR-5).</summary>
        public readonly ushort Index;
        public readonly uint ItemId;
        /// <summary>Tipo no fio (H9).</summary>
        public readonly byte Type;
        public readonly ushort Amount;
        public readonly bool Identified, Damaged, Favorite;
        public readonly byte Refine;
        public readonly ItemCards Cards;
        /// <summary>Onde pode e onde está vestido (0: não).</summary>
        public readonly uint Location, WornAt;

        internal InventoryItem(ushort index, uint itemId, byte type, ushort amount, bool identified = true, bool damaged = false,
            bool favorite = false, byte refine = 0, ItemCards cards = default, uint location = 0, uint wornAt = 0)
        {
            Index = index;
            ItemId = itemId;
            Type = type;
            Amount = amount;
            Identified = identified;
            Damaged = damaged;
            Favorite = favorite;
            Refine = refine;
            Cards = cards;
            Location = location;
            WornAt = wornAt;
        }

        // Stubs: T2.2 implementa.
        public bool Usable => false;
        public bool Equippable => false;
        public InventoryTab Tab => InventoryTab.Item;
        public bool Listed => false;
    }
}
