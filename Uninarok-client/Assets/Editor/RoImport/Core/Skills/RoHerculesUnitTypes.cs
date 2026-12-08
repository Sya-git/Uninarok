using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// Nomes <c>UNT_*</c> por tipo de unidade de chão, lidos do enum "client view ids for land skills" do <c>src/map/skill.h</c>
    /// do Hercules (PLAN-0014 4.8, FR-11). Serve para conferência na listagem; não filtra nada.
    /// </summary>
    public sealed class RoHerculesUnitTypes
    {
        const string Marker = "client view ids for land skills";

        // Uma passada só para os dois estilos: um "/*" dentro de um comentário de linha não abre bloco.
        static readonly Regex Comment = new Regex(@"/\*.*?\*/|//[^\r\n]*", RegexOptions.Singleline | RegexOptions.Compiled);
        static readonly Regex EnumHead = new Regex(@"^\s*enum\b[^{;]*\{", RegexOptions.Compiled);
        static readonly Regex EnumEnd = new Regex(@"\}\s*;", RegexOptions.Compiled);
        static readonly Regex Entry = new Regex(@"^([A-Za-z_]\w*)(?:\s*=\s*(0[xX][0-9A-Fa-f]+|\d+))?$", RegexOptions.Compiled);

        readonly Dictionary<int, List<string>> _names;

        RoHerculesUnitTypes(Dictionary<int, List<string>> names) => _names = names;

        /// <summary>
        /// Falso, com o motivo, quando o enum não é achado, não fecha, está vazio ou tem um item que este leitor não entende
        /// (pular o item daria números errados aos seguintes).
        /// </summary>
        public static bool TryRead(string skillH, out RoHerculesUnitTypes units, out string reason)
        {
            units = null;
            if (string.IsNullOrEmpty(skillH))
            {
                reason = "skill.h is empty";
                return false;
            }

            // O enum é anônimo: quem o identifica é o comentário logo antes dele.
            Match marker = Comment.Match(skillH);
            while (marker.Success && marker.Value.IndexOf(Marker, StringComparison.OrdinalIgnoreCase) < 0)
                marker = marker.NextMatch();
            if (!marker.Success)
            {
                reason = "no '" + Marker + "' comment in skill.h";
                return false;
            }
            string text = Comment.Replace(skillH.Substring(marker.Index + marker.Length), " ");
            Match head = EnumHead.Match(text);
            if (!head.Success)
            {
                reason = "no enum after the '" + Marker + "' comment";
                return false;
            }
            int start = head.Length;
            Match end = EnumEnd.Match(text, start);
            if (!end.Success)
            {
                reason = "the unit type enum is not closed";
                return false;
            }

            var names = new Dictionary<int, List<string>>();
            int next = 0;
            foreach (string raw in text.Substring(start, end.Index - start).Split(','))
            {
                string item = raw.Trim();
                if (item.Length == 0) continue;
                Match entry = Entry.Match(item);
                int number = next;
                if (!entry.Success || (entry.Groups[2].Success && !TryParseNumber(entry.Groups[2].Value, out number)))
                {
                    reason = "the unit type enum has an item that cannot be read: " + item;
                    return false;
                }
                if (!names.TryGetValue(number, out List<string> list))
                    names.Add(number, list = new List<string>(1));
                list.Add(entry.Groups[1].Value);
                next = number + 1;
            }
            if (names.Count == 0)
            {
                reason = "the unit type enum is empty";
                return false;
            }
            units = new RoHerculesUnitTypes(names);
            reason = null;
            return true;
        }

        /// <summary>Os nomes do tipo na ordem do arquivo; mais de um nome é colisão. Falso (lista vazia) quando não há nome.</summary>
        public bool TryGetNames(int unitType, out IReadOnlyList<string> names)
        {
            bool found = _names.TryGetValue(unitType, out List<string> list);
            names = found ? (IReadOnlyList<string>)list : Array.Empty<string>();
            return found;
        }

        static bool TryParseNumber(string text, out int number) =>
            text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? int.TryParse(text.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out number)
                : int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }
}
