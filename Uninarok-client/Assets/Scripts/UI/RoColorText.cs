using System;
using System.Text;

namespace Uninarok.UI
{
    // Códigos de cor ^RRGGBB do servidor em rich text (SPEC-0028 FR-3; PLAN-0028 4.4).
    public static class RoColorText
    {
        private const int HexLength = 6;

        // O texto do servidor não pode injetar tags: todo '<' vai dentro de <noparse>.
        private const string EscapedLessThan = "<noparse><</noparse>";

        public static string ToRichText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var result = new StringBuilder(text.Length);
            var colorOpen = false;

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c == '^' && IsColorCode(text, i + 1))
                {
                    if (colorOpen)
                    {
                        result.Append("</color>");
                    }

                    result.Append("<color=#").Append(text, i + 1, HexLength).Append('>');
                    colorOpen = true;
                    i += HexLength;
                }
                else if (c == '<')
                {
                    result.Append(EscapedLessThan);
                }
                else
                {
                    result.Append(c);
                }
            }

            if (colorOpen)
            {
                result.Append("</color>");
            }

            return result.ToString();
        }

        private static bool IsColorCode(string text, int start)
        {
            if (start + HexLength > text.Length)
            {
                return false;
            }

            for (var i = start; i < start + HexLength; i++)
            {
                if (!Uri.IsHexDigit(text[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
