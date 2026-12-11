using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Uninarok.RoImport.Core.Audio
{
    /// <summary>
    /// Leitor do texto de mp3nametable.txt (PLAN-0016 4.2, D6; FR-1). Linha válida: <c>mapa.rsw#bgm\\N.mp3#</c>, com
    /// as duas barras no arquivo.
    /// </summary>
    public static class RoMp3NameTable
    {
        static readonly Regex ValidLine = new Regex(@"^([^#\\]+)\.rsw#bgm\\\\([^#\\]+\.mp3)#$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// Pares mapa (sem <c>.rsw</c>) e arquivo (<c>"210.mp3"</c>). Linhas <c>//</c> e vazias são ignoradas; em mapa
        /// repetido (sem diferenciar maiúsculas) vale o último; cada linha ruim entra em <paramref name="badLines"/>.
        /// </summary>
        public static IReadOnlyList<(string Map, string File)> Parse(string text, List<string> badLines)
        {
            var result = new List<(string Map, string File)>();
            if (string.IsNullOrEmpty(text)) return result;

            var indexByMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal)) continue;

                Match match = ValidLine.Match(line);
                if (!match.Success)
                {
                    badLines.Add("linha " + (i + 1) + ": " + line);
                    continue;
                }

                var entry = (Map: match.Groups[1].Value, File: match.Groups[2].Value);
                if (indexByMap.TryGetValue(entry.Map, out int index))
                {
                    result[index] = entry;
                }
                else
                {
                    indexByMap.Add(entry.Map, result.Count);
                    result.Add(entry);
                }
            }
            return result;
        }
    }
}
