using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Uninarok.RoImport.Core.Effects;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// SPEC-0014 FR-11 (PLAN-0014 4.8): o <c>effects.txt</c> do rustnarok-client, campos separados por TAB e <c>#</c> como
    /// comentário. As linhas <c>part</c>, <c>ring</c>, <c>spr</c> e <c>func ... quake</c> são do
    /// <see cref="RoEffectRowParser"/> (PLAN-0012 4.13); este leitor não reinterpreta nenhum parâmetro delas.
    /// </summary>
    public sealed class RoEffectsTxt
    {
        /// <summary>Commit da cópia local, ou "unknown".</summary>
        public string Revision;
        public IReadOnlyDictionary<int, IReadOnlyList<RoEffectsTxtStr>> Strs;
        /// <summary><c>part</c>, <c>ring</c>, <c>spr</c> e <c>quake</c> por id de efeito, com o Index já atribuído.</summary>
        public IReadOnlyDictionary<int, IReadOnlyList<RoEffectRow>> Rows;
        public IReadOnlyDictionary<int, IReadOnlyList<RoEffectsTxtWav>> Wavs;
        /// <summary><c>length</c>, em ticks de 16 ms.</summary>
        public IReadOnlyDictionary<int, int> LengthTicks;
        /// <summary>Na ordem do arquivo, já com a regra de repetição aplicada.</summary>
        public IReadOnlyList<RoEffectsTxtRelation> Relations;
        public IReadOnlyList<RoEffectsTxtUnit> Units;
        /// <summary>Por tipo de linha.</summary>
        public IReadOnlyDictionary<string, int> LineCounts, UnsupportedCounts;
        /// <summary>A primeira linha de cada tipo não suportado, para a listagem (FR-8).</summary>
        internal IReadOnlyDictionary<string, int> UnsupportedFirstLines;
        /// <summary>"linha N: motivo".</summary>
        public IReadOnlyList<string> Problems;
        /// <summary>Chaves repetidas na fonte, com a regra aplicada.</summary>
        public IReadOnlyList<string> Repeated;

        /// <summary>Puro, nunca lança; linhas ruins vão para <see cref="Problems"/> e são puladas.</summary>
        public static RoEffectsTxt Parse(string text, string revision)
        {
            var reader = new Reader();
            string[] lines = (text ?? string.Empty).TrimStart((char)0xFEFF).Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                reader.Read(lines[i].TrimEnd('\r'), i + 1);
            }
            return reader.Result(revision);
        }

        /// <summary><c>null</c> quando o arquivo não existe; a revisão vem de <see cref="RoEffectsTxtRevision"/>.</summary>
        public static RoEffectsTxt Load(string path) =>
            File.Exists(path) ? Parse(File.ReadAllText(path), RoEffectsTxtRevision.Read(path)) : null;

        sealed class Reader
        {
            readonly Dictionary<int, List<RoEffectsTxtStr>> _strs = new Dictionary<int, List<RoEffectsTxtStr>>();
            readonly Dictionary<int, List<RoEffectRow>> _rows = new Dictionary<int, List<RoEffectRow>>();
            readonly Dictionary<int, List<RoEffectsTxtWav>> _wavs = new Dictionary<int, List<RoEffectsTxtWav>>();
            readonly Dictionary<int, int> _lengths = new Dictionary<int, int>();
            readonly List<RoEffectsTxtRelation> _relations = new List<RoEffectsTxtRelation>();
            readonly List<RoEffectsTxtUnit> _units = new List<RoEffectsTxtUnit>();
            readonly Dictionary<string, int> _lineCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            readonly Dictionary<string, int> _unsupported = new Dictionary<string, int>(StringComparer.Ordinal);
            readonly Dictionary<string, int> _unsupportedFirst = new Dictionary<string, int>(StringComparer.Ordinal);
            readonly List<string> _problems = new List<string>();
            readonly List<string> _repeated = new List<string>();

            // Linha que vale para cada chave de `hit`, `caster` e `unit` (D19: a última, como no loader do rustnarok).
            readonly Dictionary<(string, int), int> _lastLine = new Dictionary<(string, int), int>();
            readonly Dictionary<string, int> _accumulated = new Dictionary<string, int>(StringComparer.Ordinal);

            public void Read(string line, int number)
            {
                if (string.IsNullOrWhiteSpace(line) || line[0] == '#') return;

                string[] fields = line.Split('\t');
                string type = fields[0];
                Count(_lineCounts, type);

                bool read;
                switch (type)
                {
                    case "part":
                    case "ring":
                    case "spr":
                        ReadRow(line, number);
                        return;
                    case "func" when fields.Length > 2 && fields[2] == "quake":
                        ReadRow(line, number);
                        return;
                    case "str": read = ReadStr(fields, number); break;
                    case "wav": read = ReadWav(fields, number); break;
                    case "length": read = ReadLength(fields, number); break;
                    case "hit": read = ReadHit(fields, number); break;
                    case "caster": read = ReadSkillEffect(fields, number, RoEffectsTxtRole.Caster); break;
                    case "cast": read = ReadSkillEffect(fields, number, RoEffectsTxtRole.Cast); break;
                    case "struck":
                        read = ReadPlaced(line, fields, number, "caster", RoEffectsTxtRole.StruckCaster, "target", RoEffectsTxtRole.StruckTarget);
                        break;
                    case "used":
                        read = ReadPlaced(line, fields, number, "caster", RoEffectsTxtRole.UsedCaster, "target", RoEffectsTxtRole.UsedTarget);
                        break;
                    case "ground":
                        read = ReadPlaced(line, fields, number, "ground", RoEffectsTxtRole.GroundCell, "caster", RoEffectsTxtRole.GroundCaster);
                        break;
                    case "skill": read = ReadSkill(line, fields, number); break;
                    case "unit": read = ReadUnit(fields, number); break;
                    default:
                        Count(_unsupported, type);
                        if (!_unsupportedFirst.ContainsKey(type)) _unsupportedFirst.Add(type, number);
                        return;
                }

                if (!read) _problems.Add($"linha {number}: {type} malformada");
            }

            public RoEffectsTxt Result(string revision)
            {
                _relations.RemoveAll(r =>
                    (r.Role == RoEffectsTxtRole.Hit && _lastLine[("hit", r.SkillId)] != r.Line)
                    || (r.Role == RoEffectsTxtRole.Caster && _lastLine[("caster", r.SkillId)] != r.Line));
                _units.RemoveAll(u => _lastLine[("unit", u.UnitType)] != u.Line);

                return new RoEffectsTxt
                {
                    Revision = revision,
                    Strs = Freeze(_strs),
                    Rows = Freeze(_rows),
                    Wavs = Freeze(_wavs),
                    LengthTicks = _lengths,
                    Relations = _relations,
                    Units = _units,
                    LineCounts = _lineCounts,
                    UnsupportedCounts = _unsupported,
                    UnsupportedFirstLines = _unsupportedFirst,
                    Problems = _problems,
                    Repeated = _repeated,
                };
            }

            void ReadRow(string line, int number)
            {
                if (!RoEffectRowParser.TryParseLine(line, number, out RoEffectRow row, out string error))
                {
                    _problems.Add(error);
                    return;
                }
                List<RoEffectRow> rows = ListFor(_rows, row.EffectId);
                row.Index = rows.Count(r => r.Kind == row.Kind);
                rows.Add(row);
            }

            // str <id> <arquivo> <pasta|-> <segue 1/0> [sorteio de até] [once|hold]
            bool ReadStr(string[] fields, int number)
            {
                int count = fields.Length;
                if (count < 5) return false;
                string last = fields[count - 1];
                bool once = count > 5 && last == "once";
                bool hold = count > 5 && last == "hold";
                if (once || hold) count--;

                if (!TryNumber(fields[1], out int id) || fields[2].Length == 0 || (fields[4] != "0" && fields[4] != "1")) return false;
                if (!TryRandom(fields, 5, count, out int from, out int to)) return false;

                ListFor(_strs, id).Add(new RoEffectsTxtStr
                {
                    EffectId = id,
                    Line = number,
                    File = fields[2],
                    TextureFolder = fields[3] == "-" ? string.Empty : fields[3],
                    Attached = fields[4] == "1",
                    Once = once,
                    Hold = hold,
                    RandomFrom = from,
                    RandomTo = to,
                });
                return true;
            }

            // wav <id> <arquivo> <atraso ms> [sorteio de até] [listener]
            bool ReadWav(string[] fields, int number)
            {
                int count = fields.Length;
                if (count < 4) return false;
                bool listener = count > 4 && fields[count - 1] == "listener";
                if (listener) count--;

                if (!TryNumber(fields[1], out int id) || fields[2].Length == 0 || !TryNumber(fields[3], out int delay)) return false;
                if (!TryRandom(fields, 4, count, out int from, out int to)) return false;

                // O marcador não tem campo no contrato: o som é lido e o parâmetro é contado como não suportado (FR-11).
                if (listener) Count(_unsupported, "wav listener");
                ListFor(_wavs, id).Add(new RoEffectsTxtWav
                {
                    EffectId = id,
                    Line = number,
                    File = fields[2],
                    DelayMs = delay,
                    Listener = listener,
                    RandomFrom = from,
                    RandomTo = to,
                });
                return true;
            }

            bool ReadLength(string[] fields, int number)
            {
                if (fields.Length != 3 || !TryNumber(fields[1], out int id) || !TryNumber(fields[2], out int ticks)) return false;
                if (_lengths.ContainsKey(id)) _repeated.Add($"linha {number}: length {id} repetida, vale a última");
                _lengths[id] = ticks;
                return true;
            }

            bool ReadHit(string[] fields, int number)
            {
                if (fields.Length != 4 || !TryNumber(fields[1], out int skill)
                    || !TryEffect(fields[2], out int first) || !TryEffect(fields[3], out int second)) return false;

                Replace("hit", skill, number);
                AddRelation(RoEffectsTxtRole.Hit, skill, first, number);
                AddRelation(RoEffectsTxtRole.Hit, skill, second, number);
                return true;
            }

            // caster e cast: <skill> <efeito>
            bool ReadSkillEffect(string[] fields, int number, RoEffectsTxtRole role)
            {
                if (fields.Length != 3 || !TryNumber(fields[1], out int skill) || !TryEffect(fields[2], out int effect)) return false;

                if (role == RoEffectsTxtRole.Caster) Replace("caster", skill, number);
                else Accumulate(string.Join(" ", fields), number);
                AddRelation(role, skill, effect, number);
                return true;
            }

            // struck, used e ground: <skill> <lugar> <efeito>
            bool ReadPlaced(string line, string[] fields, int number,
                string firstPlace, RoEffectsTxtRole firstRole, string secondPlace, RoEffectsTxtRole secondRole)
            {
                if (fields.Length != 4 || !TryNumber(fields[1], out int skill) || !TryEffect(fields[3], out int effect)) return false;
                if (fields[2] != firstPlace && fields[2] != secondPlace) return false;

                Accumulate(line, number);
                AddRelation(fields[2] == firstPlace ? firstRole : secondRole, skill, effect, number);
                return true;
            }

            bool ReadSkill(string line, string[] fields, int number)
            {
                if (fields.Length != 4 || !TryNumber(fields[1], out int skill) || fields[2].Length == 0
                    || !TryEffect(fields[3], out int effect)) return false;

                Accumulate(line, number);
                AddRelation(RoEffectsTxtRole.Skill, skill, effect, number, fields[2]);
                return true;
            }

            bool ReadUnit(string[] fields, int number)
            {
                bool once = fields.Length == 4 && fields[3] == "once";
                if (fields.Length != 3 && !once) return false;
                if (!TryNumber(fields[1], out int type) || !TryEffect(fields[2], out int effect)) return false;

                Replace("unit", type, number);
                _units.Add(new RoEffectsTxtUnit { UnitType = type, EffectId = effect, Line = number, Once = once });
                return true;
            }

            void AddRelation(RoEffectsTxtRole role, int skill, int effect, int number, string when = null)
            {
                _relations.Add(new RoEffectsTxtRelation { Role = role, SkillId = skill, EffectId = effect, Line = number, SkillWhen = when });
            }

            void Replace(string type, int key, int number)
            {
                if (_lastLine.TryGetValue((type, key), out int previous))
                {
                    _repeated.Add($"linha {number}: {type} {key} repete a linha {previous}, vale a última");
                }
                _lastLine[(type, key)] = number;
            }

            // Nos tipos que acumulam, repetição é a mesma linha escrita de novo; as duas entradas ficam (D19).
            void Accumulate(string line, int number)
            {
                if (_accumulated.TryGetValue(line, out int previous))
                {
                    _repeated.Add($"linha {number}: {line.Replace('\t', ' ')} repete a linha {previous}, as duas acumulam");
                    return;
                }
                _accumulated.Add(line, number);
            }

            // Colunas [start, end): nenhuma (sem sorteio) ou o par "de até".
            static bool TryRandom(string[] fields, int start, int end, out int from, out int to)
            {
                from = 0;
                to = 0;
                if (end == start) return true;
                return end == start + 2 && TryNumber(fields[start], out from) && TryNumber(fields[start + 1], out to)
                    && to > 0 && from <= to;
            }

            static bool TryNumber(string text, out int value) =>
                int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);

            static bool TryEffect(string text, out int value)
            {
                if (text != "-1") return TryNumber(text, out value);
                value = -1;
                return true;
            }

            static void Count(Dictionary<string, int> counts, string key)
            {
                counts.TryGetValue(key, out int count);
                counts[key] = count + 1;
            }

            static List<T> ListFor<T>(Dictionary<int, List<T>> map, int key)
            {
                if (!map.TryGetValue(key, out List<T> list)) map.Add(key, list = new List<T>());
                return list;
            }

            static IReadOnlyDictionary<int, IReadOnlyList<T>> Freeze<T>(Dictionary<int, List<T>> map) =>
                map.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<T>)pair.Value);
        }
    }
}
