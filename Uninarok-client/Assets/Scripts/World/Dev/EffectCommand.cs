using System;
using System.Globalization;

namespace Uninarok.World.Dev
{
    /// <summary>What a /effect command asks for (SPEC-0012 FR-8, PLAN-0012 4.8).</summary>
    public enum EffectCommandKind
    {
        PlayOnSelf,
        PlayAtCell,
        Stop,
    }

    /// <summary>Tipo de uma ponta escrita no comando.</summary>
    public enum EffectCommandEndKind
    {
        None,
        Self,
        Unit,
        Cell,
    }

    /// <summary>Uma ponta (âncora ou outra ponta) como escrita no /effect (SPEC-0012 FR-13, plano 4.8).</summary>
    public readonly struct EffectCommandEnd
    {
        public EffectCommandEndKind Kind { get; }
        /// <summary>Id de servidor (<see cref="EffectCommandEndKind.Unit"/>).</summary>
        public uint UnitId { get; }
        public int CellX { get; }
        public int CellY { get; }

        EffectCommandEnd(EffectCommandEndKind kind, uint unitId, int cellX, int cellY)
        {
            Kind = kind;
            UnitId = unitId;
            CellX = cellX;
            CellY = cellY;
        }

        public static EffectCommandEnd None => default;
        public static EffectCommandEnd Self => new EffectCommandEnd(EffectCommandEndKind.Self, 0, 0, 0);
        public static EffectCommandEnd Unit(uint id) => new EffectCommandEnd(EffectCommandEndKind.Unit, id, 0, 0);
        public static EffectCommandEnd Cell(int x, int y) => new EffectCommandEnd(EffectCommandEndKind.Cell, 0, x, y);

        public override string ToString() => $"{Kind} id={UnitId} cell={CellX},{CellY}";
    }

    /// <summary>A parsed /effect command line (the text after "/effect").</summary>
    public readonly struct EffectCommand
    {
        public EffectCommandKind Kind { get; }
        public string Path { get; }
        public int CellX { get; }
        public int CellY { get; }
        public bool Loop { get; }

        /// <summary>Onde o efeito acontece: <c>on=</c> ou, sem ele, a célula dada ou o próprio personagem.</summary>
        public EffectCommandEnd Anchor { get; }
        /// <summary>A outra ponta (<c>other=</c>); <see cref="EffectCommandEndKind.None"/> sem a opção.</summary>
        public EffectCommandEnd Other { get; }
        /// <summary>Golpes (<c>hits=</c>), de 1 a 999; padrão 1.</summary>
        public int Hits { get; }

        const int MaxHits = 999;

        public EffectCommand(EffectCommandKind kind, string path, int cellX, int cellY, bool loop)
            : this(kind, path, cellX, cellY, loop, DefaultAnchor(kind, cellX, cellY), EffectCommandEnd.None, 1)
        {
        }

        EffectCommand(EffectCommandKind kind, string path, int cellX, int cellY, bool loop,
            EffectCommandEnd anchor, EffectCommandEnd other, int hits)
        {
            Kind = kind;
            Path = path;
            CellX = cellX;
            CellY = cellY;
            Loop = loop;
            Anchor = anchor;
            Other = other;
            Hits = hits;
        }

        static EffectCommandEnd DefaultAnchor(EffectCommandKind kind, int cellX, int cellY)
        {
            switch (kind)
            {
                case EffectCommandKind.PlayOnSelf: return EffectCommandEnd.Self;
                case EffectCommandKind.PlayAtCell: return EffectCommandEnd.Cell(cellX, cellY);
                default: return EffectCommandEnd.None;
            }
        }

        /// <summary>Parses the arguments of /effect; false with a message in <paramref name="error"/> when they do not fit a form.</summary>
        public static bool TryParse(string args, out EffectCommand cmd, out string error)
        {
            cmd = default;
            error = null;
            const string usage =
                "usage: /effect <path> [x y] [on=<unit>] [other=<unit|x,y>] [hits=<n>] [loop] | /effect stop";

            var rest = (args ?? string.Empty).Trim();
            if (rest.Length == 0)
            {
                error = usage;
                return false;
            }

            // Parse a partir do fim: "loop", opções chave=valor e a célula (dois inteiros), todos opcionais.
            var loop = false;
            if (TryPopToken(rest, out var head, out var last)
                && string.Equals(last, "loop", StringComparison.OrdinalIgnoreCase))
            {
                loop = true;
                rest = head;
            }

            EffectCommandEnd? on = null, other = null;
            int? hits = null;
            // Um token terminado em aspas é o fim de um caminho entre aspas, não uma opção.
            while (TryPopToken(rest, out var optionHead, out var option)
                   && option.IndexOf('=') >= 0
                   && option[option.Length - 1] != '"')
            {
                if (!TryReadOption(option, ref on, ref other, ref hits, out error)) return false;
                rest = optionHead;
            }

            var hasCell = false;
            int cellX = 0, cellY = 0;
            if (TryPopToken(rest, out var h1, out var tokY)
                && TryPopToken(h1, out var h2, out var tokX)
                && int.TryParse(tokY, NumberStyles.Integer, CultureInfo.InvariantCulture, out cellY)
                && int.TryParse(tokX, NumberStyles.Integer, CultureInfo.InvariantCulture, out cellX))
            {
                hasCell = true;
                rest = h2;
            }

            var quoted = rest.Length >= 2 && rest[0] == '"' && rest[rest.Length - 1] == '"';
            var path = quoted ? rest.Substring(1, rest.Length - 2).Trim() : rest;
            if (path.Length == 0)
            {
                error = usage;
                return false;
            }

            var hasOptions = on.HasValue || other.HasValue || hits.HasValue;
            if (!quoted && !loop && !hasCell && !hasOptions
                && string.Equals(path, "stop", StringComparison.OrdinalIgnoreCase))
            {
                cmd = new EffectCommand(EffectCommandKind.Stop, null, 0, 0, false);
                return true;
            }

            var kind = hasCell ? EffectCommandKind.PlayAtCell : EffectCommandKind.PlayOnSelf;
            // Com on=, a âncora é a unidade, mesmo que uma célula também tenha sido dada.
            cmd = new EffectCommand(kind, path, cellX, cellY, loop,
                on ?? DefaultAnchor(kind, cellX, cellY), other ?? EffectCommandEnd.None, hits ?? 1);
            return true;
        }

        // Lê um token chave=valor; false quando a chave é desconhecida ou repetida, ou o valor não serve.
        static bool TryReadOption(string token, ref EffectCommandEnd? on, ref EffectCommandEnd? other,
            ref int? hits, out string error)
        {
            error = null;
            var split = token.IndexOf('=');
            var key = token.Substring(0, split).ToLowerInvariant();
            var value = token.Substring(split + 1);
            bool repeated, valid;
            switch (key)
            {
                case "on":
                    repeated = on.HasValue;
                    valid = TryReadUnit(value, out var anchor);
                    on = anchor;
                    break;
                case "other":
                    repeated = other.HasValue;
                    valid = TryReadUnit(value, out var end) || TryReadCell(value, out end);
                    other = end;
                    break;
                case "hits":
                    repeated = hits.HasValue;
                    valid = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
                            && count >= 1 && count <= MaxHits;
                    hits = count;
                    break;
                default:
                    error = "unknown option: " + token;
                    return false;
            }

            if (repeated) error = "repeated option: " + key + "=";
            else if (!valid) error = "invalid value: " + token;
            return error == null;
        }

        // "self" ou o id de servidor de uma unidade.
        static bool TryReadUnit(string value, out EffectCommandEnd end)
        {
            end = EffectCommandEnd.None;
            if (string.Equals(value, "self", StringComparison.OrdinalIgnoreCase))
                end = EffectCommandEnd.Self;
            else if (uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
                end = EffectCommandEnd.Unit(id);
            return end.Kind != EffectCommandEndKind.None;
        }

        // Célula escrita como x,y.
        static bool TryReadCell(string value, out EffectCommandEnd end)
        {
            end = EffectCommandEnd.None;
            var parts = value.Split(',');
            if (parts.Length != 2
                || !int.TryParse(parts[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var x)
                || !int.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var y))
                return false;
            end = EffectCommandEnd.Cell(x, y);
            return true;
        }

        // Splits the last whitespace-delimited token off s; head is trimmed of trailing whitespace.
        static bool TryPopToken(string s, out string head, out string token)
        {
            var end = s.Length;
            while (end > 0 && char.IsWhiteSpace(s[end - 1])) end--;
            var start = end;
            while (start > 0 && !char.IsWhiteSpace(s[start - 1])) start--;
            if (start == end)
            {
                head = s;
                token = null;
                return false;
            }
            token = s.Substring(start, end - start);
            head = s.Substring(0, start).TrimEnd();
            return true;
        }
    }
}
