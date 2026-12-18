using System.Globalization;

namespace Uninarok.World
{
    /// <summary>Textos de zeny e preço da loja (SPEC-0029 FR-6, FR-7; PLAN-0029 4.4), no formato do cliente original.</summary>
    public static class ShopFormat
    {
        /// <summary>Seta entre o preço de lista e o final (U+2192). Se a fonte do painel não a tiver, trocar por "->" só aqui.</summary>
        public const string Arrow = "\u2192";

        /// <summary>"1,000 Z": milhar com vírgula (como na loja do cliente), espaço e Z maiúsculo.</summary>
        public static string Zeny(long value) => value.ToString("#,0", CultureInfo.InvariantCulture) + " Z";

        /// <summary>"Total : 1,000 Zeny", a linha do rodapé do carrinho (FR-7).</summary>
        public static string Total(long value) => "Total : " + value.ToString("#,0", CultureInfo.InvariantCulture) + " Zeny";

        /// <summary>"50 Z", ou "50 Z → 46 Z" quando o preço final difere do de lista (FR-6).</summary>
        public static string Price(uint list, uint final) =>
            list == final ? Zeny(list) : $"{Zeny(list)} {Arrow} {Zeny(final)}";
    }
}
