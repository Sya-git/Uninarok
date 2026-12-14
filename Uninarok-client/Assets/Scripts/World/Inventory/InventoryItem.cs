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

        /// <summary>A mesma entrada com os campos dados trocados.</summary>
        internal InventoryItem With(ushort? amount = null, bool? identified = null, bool? favorite = null, uint? wornAt = null) =>
            new InventoryItem(Index, ItemId, Type, amount ?? Amount, identified ?? Identified, Damaged, favorite ?? Favorite, Refine,
                Cards, Location, wornAt ?? WornAt);

        // Tipos do fio (H9).
        const byte HealingType = 0, UsableType = 2, ArmorType = 4, WeaponType = 5, AmmoType = 10, DelayedType = 11,
            CashType = 12, DelayedConsumeType = 18;

        /// <summary>Consumível: é usado, não vestido.</summary>
        public bool Usable => Type == HealingType || Type == UsableType || Type == DelayedType || Type == CashType ||
                              Type == DelayedConsumeType;

        /// <summary>Arma, armadura ou munição: pode ser vestido.</summary>
        public bool Equippable => Type == ArmorType || Type == WeaponType || Type == AmmoType;

        /// <summary><see cref="InventoryTab.Fav"/> se favorito; senão pelo tipo (FR-4). A munição fica em <c>Etc</c>.</summary>
        public InventoryTab Tab =>
            Favorite ? InventoryTab.Fav
            : Usable ? InventoryTab.Item
            : Type == ArmorType || Type == WeaponType ? InventoryTab.Equip
            : InventoryTab.Etc;

        /// <summary>Falso: vestido e não é munição; não aparece na janela (FR-4).</summary>
        public bool Listed => WornAt == 0 || Type == AmmoType;
    }
}
