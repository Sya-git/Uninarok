using System;
using System.Globalization;
using System.Text;

namespace Uninarok.ClientData
{
    // SPEC-0021 FR-14, plano §4.1. Preenche os %s e %d dos textos do cliente, na ordem dos argumentos.
    public static class ClientText
    {
        // Marcador sem argumento correspondente fica como está no texto; argumentos a mais são ignorados.
        public static string Format(string template, params object[] args)
        {
            if (string.IsNullOrEmpty(template))
                return string.Empty;

            var result = new StringBuilder(template.Length);
            var next = 0;
            for (var i = 0; i < template.Length; i++)
            {
                if (args != null && next < args.Length && IsMarker(template, i))
                {
                    result.Append(Convert.ToString(args[next++], CultureInfo.InvariantCulture));
                    i++; // pula o 's' ou 'd'
                }
                else
                {
                    result.Append(template[i]);
                }
            }

            return result.ToString();
        }

        private static bool IsMarker(string text, int index) =>
            text[index] == '%' && index + 1 < text.Length && (text[index + 1] == 's' || text[index + 1] == 'd');
    }
}
