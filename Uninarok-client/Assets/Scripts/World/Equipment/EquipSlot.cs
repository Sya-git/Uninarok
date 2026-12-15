using System;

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
    /// Esqueleto da T3.1: a implementação entra na T3.2.
    /// </summary>
    public static class EquipSlots
    {
        public const int Count = 21;

        /// <summary>A máscara de <c>Location</c>/<c>WornAt</c> do slot.</summary>
        public static uint Mask(EquipSlot s) => throw new NotImplementedException();

        /// <summary>Verdadeiro: o slot é da aba <c>Especial</c>.</summary>
        public static bool IsSpecial(EquipSlot s) => throw new NotImplementedException();
    }
}
