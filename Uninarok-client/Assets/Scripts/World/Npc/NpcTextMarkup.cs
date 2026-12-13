using System;
using System.Text.RegularExpressions;

namespace Uninarok.World
{
    // Tags de link do texto de NPC reduzidas ao nome (SPEC-0028 FR-3; PLAN-0028 4.4).
    // Aplicar antes de RoColorText.ToRichText, que escapa todo '<' que sobrar.
    public static class NpcTextMarkup
    {
        private const uint Base = 62;

        // Duas formas; o que não casar por inteiro fica como texto:
        // <ITEML>: 5 caracteres de posição, 1 marcador, id em base62 e sufixos (refino, cartas, opções).
        // <TAG>nome<INFO>dados</INFO></TAG>: ITEM, ITEMLINK, NAVI, URL e afins.
        private static readonly Regex Link = new Regex(
            @"<ITEML>[^<]{6}(?<id>[0-9a-zA-Z]+)[^<]*</ITEML>" +
            @"|<(?<tag>[A-Z]+)>(?<name>[^<]*)<INFO>[^<]*</INFO></\k<tag>>");

        public static string StripLinks(string text, Func<uint, string> itemName)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return Link.Replace(text, match =>
            {
                var id = match.Groups["id"];
                if (!id.Success)
                {
                    return match.Groups["name"].Value;
                }

                return TryDecodeBase62(id.Value, out var itemId) ? itemName(itemId) : match.Value;
            });
        }

        // Os dígitos já foram validados pela expressão; só falha se o valor não couber em uint.
        private static bool TryDecodeBase62(string digits, out uint value)
        {
            value = 0;
            ulong total = 0;
            foreach (var c in digits)
            {
                var digit = c <= '9' ? c - '0' : c >= 'a' ? c - 'a' + 10 : c - 'A' + 36;
                total = total * Base + (ulong)digit;
                if (total > uint.MaxValue)
                {
                    return false;
                }
            }

            value = (uint)total;
            return true;
        }
    }
}
