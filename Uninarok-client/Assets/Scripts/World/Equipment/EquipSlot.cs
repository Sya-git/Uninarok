namespace Uninarok.World
{
    /// <summary>
    /// Os slots da janela Equipamentos (SPEC-0027 FR-2, FR-3; PLAN-0027 4.4). Os onze primeiros são da aba <c>Equip</c>;
    /// os demais (visual e sombrio), da aba <c>Especial</c>.
    /// </summary>
    public enum EquipSlot : byte
    {
        HeadTop, HeadMid, HeadLow, Armor, HandRight, HandLeft, Garment, Shoes, AccLeft, AccRight, Ammo,
        CostumeHeadTop, CostumeHeadMid, CostumeHeadLow, CostumeGarment,
        ShadowArmor, ShadowWeapon, ShadowShield, ShadowShoes, ShadowAccRight, ShadowAccLeft,
    }

    /// <summary>
    /// A máscara <c>EQP_*</c> e a aba de cada <see cref="EquipSlot"/> (PLAN-0027 E1, 4.4).
    /// </summary>
    public static class EquipSlots
    {
        public const int Count = 21;

        // Na ordem do enum (common/mmo.h, EQP_*).
        static readonly uint[] Masks =
        {
            0x100, 0x200, 0x1, 0x10, 0x2, 0x20, 0x4, 0x40, 0x8, 0x80, 0x8000,
            0x400, 0x800, 0x1000, 0x2000,
            0x10000, 0x20000, 0x40000, 0x80000, 0x100000, 0x200000,
        };

        /// <summary>A máscara de <c>Location</c>/<c>WornAt</c> do slot.</summary>
        public static uint Mask(EquipSlot s) => Masks[(int)s];

        /// <summary>Verdadeiro: o slot é da aba <c>Especial</c>.</summary>
        public static bool IsSpecial(EquipSlot s) => s >= EquipSlot.CostumeHeadTop;
    }
}
