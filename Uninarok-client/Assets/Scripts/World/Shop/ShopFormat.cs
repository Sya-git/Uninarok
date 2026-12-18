namespace Uninarok.World
{
    /// <summary>Textos de zeny e preço da loja (SPEC-0029 FR-6, FR-7; PLAN-0029 4.4).</summary>
    public static class ShopFormat
    {
        /// <summary>Seta entre o preço de lista e o final (U+2192). Se a fonte do painel não a tiver, trocar por "->" só aqui.</summary>
        public const string Arrow = "\u2192";

        public static string Zeny(long value) => BasicInfoFormat.Thousands(value) + "z";

        /// <summary>"50z", ou "50z → 46z" quando o preço final difere do de lista (FR-6).</summary>
        public static string Price(uint list, uint final) =>
            list == final ? Zeny(list) : $"{Zeny(list)} {Arrow} {Zeny(final)}";
    }
}
