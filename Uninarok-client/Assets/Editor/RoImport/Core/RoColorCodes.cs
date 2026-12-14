using System;
using System.Text;

namespace Uninarok.RoImport.Core
{
    /// <summary>
    /// Converte os códigos de cor do cliente RO (^RRGGBB) em rich text do Unity (SPEC-0026 §4.9, FR-9).
    /// Não sabe de skill nem de item: quem precisa de uma troca específica (como o " l " das tabelas de skill) a faz antes de chamar.
    /// </summary>
    public static class RoColorCodes
    {
        // ^RRGGBB abre <color>; ^000000 (a cor do texto) fecha; cor aberta no fim da linha é fechada ali; '<' literal vira &lt;.
        public static string ToRichText(string line)
        {
            var sb = new StringBuilder(line.Length + 16);
            bool open = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '^' && IsHex6(line, i + 1))
                {
                    if (open) { sb.Append("</color>"); open = false; }
                    string hex = line.Substring(i + 1, 6);
                    if (hex != "000000")
                    {
                        sb.Append("<color=#").Append(hex.ToUpperInvariant()).Append('>');
                        open = true;
                    }
                    i += 6;
                }
                else if (c == '<')
                {
                    sb.Append("&lt;");
                }
                else
                {
                    sb.Append(c);
                }
            }
            if (open) sb.Append("</color>");
            return sb.ToString();
        }

        static bool IsHex6(string s, int start)
        {
            if (start + 6 > s.Length) return false;
            for (int i = start; i < start + 6; i++)
                if (!Uri.IsHexDigit(s[i])) return false;
            return true;
        }
    }
}
