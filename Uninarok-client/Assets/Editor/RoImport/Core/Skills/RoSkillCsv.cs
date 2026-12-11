using System;
using System.Collections.Generic;
using System.Globalization;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// Reads the authored CSV tables of PLAN-0014 §4.4 (FR-2..FR-5, FR-7, FR-8). Every <c>*.csv</c> of a table folder is read in ordinal
    /// file order; the header is fixed per table, <c>#</c> lines are comments, cells are trimmed. A bad header skips the file, a bad cell
    /// skips the row, a duplicate key keeps the first (file order, then line) and lists the other; all as <see cref="RoSkillCsvIssue"/>.
    /// Never throws. Skill and effect names are kept as written: the builder resolves them.
    /// </summary>
    public static class RoSkillCsv
    {
        public const string CoveredJobsFolder = "covered-jobs";
        public const string FlagsFolder = "flags";
        public const string ActorStatesFolder = "actor-states";
        public const string MotionsFolder = "motions";
        public const string EffectsFolder = "effects";
        public const string SkillEffectsFolder = "skill-effects";
        public const string GlobalsFolder = "globals";
        public const string RefusalsFolder = "refusals";
        public const string ConstantsFolder = "constants";
        public const string FamiliesFolder = "families";

        public static readonly string[] CoveredJobsHeader = { "Job", "Source", "ToCheck", "Note" };
        public static readonly string[] FlagsHeader = { "Skill", "HideName", "HideCastBar", "HideCastAura", "Guild", "FreeCastNormal", "FreeCastReduced", "HealAmount", "NameOnUse", "Source", "ToCheck", "Note" };
        public static readonly string[] ActorStatesHeader = { "State", "Action", "Source", "ToCheck", "Note" };
        public static readonly string[] MotionsHeader = { "Skill", "Caster", "Cast", "CastFrozen", "Use", "SliceFirst", "SliceCount", "FastMove", "Source", "ToCheck", "Note" };
        public static readonly string[] EffectsHeader = { "Effect", "Name", "Part", "Kind", "Asset", "Wav", "DelayMs", "DurationMs", "Loop", "Duplicates", "IntervalMs", "Attached", "Height", "Scale", "Direction", "Source", "ToCheck", "Note" };
        public static readonly string[] SkillEffectsHeader = { "Skill", "Role", "Level", "Effect", "Source", "ToCheck", "Note" };
        public static readonly string[] GlobalsHeader = { "Kind", "Key", "Effect", "Source", "ToCheck", "Note" };
        public static readonly string[] RefusalsHeader = { "Cause", "HerculesName", "MsiKey", "Source", "ToCheck", "Note" };
        public static readonly string[] ConstantsHeader = { "Key", "Value", "Unit", "Source", "ToCheck", "Note" };
        public static readonly string[] FamiliesHeader = { "Effect", "Family", "Reference", "Source", "ToCheck", "Note" };

        public static List<RoCoveredJobRow> ReadCoveredJobs(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            return ReadTable(src, CoveredJobsFolder, CoveredJobsHeader, issues, r =>
            {
                var row = new RoCoveredJobRow { Job = r.Required(0) };
                return row;
            }, row => row.Job);
        }

        public static List<RoSkillFlagRow> ReadFlags(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            return ReadTable(src, FlagsFolder, FlagsHeader, issues, r => new RoSkillFlagRow
            {
                Skill = r.Skill(0),
                HideName = r.Bool(1),
                HideCastBar = r.Bool(2),
                HideCastAura = r.Bool(3),
                Guild = r.Bool(4),
                FreeCastNormal = r.Bool(5),
                FreeCastReduced = r.Bool(6),
                HealAmount = r.Bool(7),
                NameOnUse = r.Bool(8),
            }, row => row.Skill == null ? null : row.Skill.Text);
        }

        public static List<RoActorStateRow> ReadActorStates(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            return ReadTable(src, ActorStatesFolder, ActorStatesHeader, issues, r =>
            {
                string state = r.Required(0);
                SkillAction? action = r.EnumCell<SkillAction>(1, true);
                return new RoActorStateRow { State = state, Action = action ?? SkillAction.None };
            }, row => row.State);
        }

        public static List<RoMotionRow> ReadMotions(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            return ReadTable(src, MotionsFolder, MotionsHeader, issues, r =>
            {
                RoSkillRef skill = r.Skill(0);
                RoMotionCaster? caster = r.EnumCell<RoMotionCaster>(1, true);
                return new RoMotionRow
                {
                    Skill = skill,
                    Caster = caster ?? RoMotionCaster.All,
                    Cast = r.EnumCell<SkillAction>(2, false),
                    CastFrozen = r.Bool(3),
                    Use = r.EnumCell<SkillAction>(4, false),
                    SliceFirst = r.Byte(5),
                    SliceCount = r.Byte(6),
                    FastMove = r.Bool(7),
                };
            }, row => row.Skill == null ? null : row.Skill.Text + "|" + row.Caster);
        }

        public static List<RoEffectPartRow> ReadEffects(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            return ReadTable(src, EffectsFolder, EffectsHeader, issues, r =>
            {
                RoEffectRef effect = r.Effect(0, true, false);
                int? part = r.Int(2, true);
                EffectPartKind? kind = r.EnumCell<EffectPartKind>(3, true);
                // Loop aceita 1, 0 ou `once` (D39): uma vez numa unidade de chão, sem laço nem recomeço.
                bool once = string.Equals(r.Text(8), "once", StringComparison.OrdinalIgnoreCase);
                return new RoEffectPartRow
                {
                    Effect = effect,
                    Name = r.Text(1),
                    Part = part ?? 0,
                    Kind = kind ?? EffectPartKind.Str,
                    Asset = r.Text(4),
                    Wav = r.Text(5),
                    DelayMs = r.Int(6, false),
                    DurationMs = r.Int(7, false),
                    Loop = once ? false : r.Bool(8, "expected 1, 0 or once"),
                    Once = once,
                    Duplicates = r.Byte(9),
                    IntervalMs = r.Int(10, false),
                    Attached = r.Bool(11),
                    Height = r.Float(12),
                    Scale = r.Float(13),
                    Direction = r.EnumCell<EffectDirection>(14, false),
                };
            }, row => row.Effect == null ? null : row.Effect.Text + "|" + row.Part.ToString(CultureInfo.InvariantCulture));
        }

        public static List<RoSkillEffectRow> ReadSkillEffects(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            // No uniqueness: several rows per skill and role are allowed (Magnum Break hit 49 and 17).
            return ReadTable(src, SkillEffectsFolder, SkillEffectsHeader, issues, r =>
            {
                RoSkillRef skill = r.Skill(0);
                string roleText = r.Required(1);
                bool none = string.Equals(roleText, "none", StringComparison.OrdinalIgnoreCase);
                SkillEffectRole role = SkillEffectRole.Caster;
                if (!none && roleText.Length > 0)
                {
                    SkillEffectRole? parsed = r.EnumText<SkillEffectRole>(1, roleText);
                    if (parsed.HasValue) role = parsed.Value;
                }
                byte? level = r.Byte(2);
                RoEffectRef effect = none ? null : r.Effect(3, true, true);
                return new RoSkillEffectRow { Skill = skill, NoEffect = none, Role = role, Level = level ?? 0, Effect = effect };
            }, null);
        }

        public static List<RoGlobalRow> ReadGlobals(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            return ReadTable(src, GlobalsFolder, GlobalsHeader, issues, r =>
            {
                string kind = r.Required(0).ToLowerInvariant();
                string key = r.Text(1);
                var row = new RoGlobalRow { Kind = kind, Key = key, KeyNumber = -1 };
                bool effectRequired = true;
                switch (kind)
                {
                    case "unit":
                    case "aura":
                        row.KeyNumber = r.Int(1, true) ?? -1;
                        break;
                    case "perblow-damagetype":
                        row.KeyNumber = r.Int(1, true) ?? -1;
                        effectRequired = false;
                        break;
                    case "perblow-except":
                        row.KeySkill = r.Skill(1);
                        break;
                    case "lockon":
                    case "cellmarker":
                    case "perblow":
                        break;
                    case "":
                        break;
                    default:
                        r.Fail(0, "unknown kind (unit, aura, lockon, cellmarker, perblow, perblow-except, perblow-damagetype)");
                        break;
                }
                row.Effect = r.Effect(2, effectRequired, true);
                return row;
            }, row => row.Kind + "|" + row.Key);
        }

        public static List<RoRefusalRow> ReadRefusals(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            return ReadTable(src, RefusalsFolder, RefusalsHeader, issues, r => new RoRefusalRow
            {
                Cause = r.Required(0),
                HerculesName = r.Text(1),
                MsiKey = r.Text(2),
            }, row => row.Cause);
        }

        public static List<RoConstantRow> ReadConstants(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            return ReadTable(src, ConstantsFolder, ConstantsHeader, issues, r =>
            {
                SkillConstantKey? key = r.EnumCell<SkillConstantKey>(0, true);
                string value = r.Required(1);
                if (value.Length > 0 && !IsNumber(value) && !IsColour(value))
                    r.Fail(1, "expected a number or a #rrggbbaa colour");
                return new RoConstantRow { Key = key ?? SkillConstantKey.CastBarWidth, Value = value, Unit = r.Text(2) };
            }, row => row.Key.ToString());
        }

        /// <summary>FR-10: id (ou intervalo) de efeito e a família de procedural que o desenha. Só o editor lê esta tabela.</summary>
        public static List<RoFamilyRow> ReadFamilies(IRoSkillCsvSource src, List<RoSkillCsvIssue> issues)
        {
            return ReadTable(src, FamiliesFolder, FamiliesHeader, issues, r =>
            {
                var row = new RoFamilyRow();
                if (r.IdRange(0, out int first, out int last))
                {
                    row.First = first;
                    row.Last = last;
                }
                row.Family = r.Required(1);
                row.Reference = r.Text(2);
                return row;
            }, row => row.First.ToString(CultureInfo.InvariantCulture) + "-" + row.Last.ToString(CultureInfo.InvariantCulture));
        }

        static bool IsNumber(string s)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) && !float.IsNaN(f) && !float.IsInfinity(f);
        }

        static bool IsColour(string s)
        {
            if (s.Length != 9 || s[0] != '#') return false;
            for (int i = 1; i < s.Length; i++)
            {
                char c = s[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return false;
            }
            return true;
        }

        // The shared loop: files in ordinal order, header check, comment and blank lines, row parse, duplicate rule.
        static List<T> ReadTable<T>(IRoSkillCsvSource src, string folder, string[] header, List<RoSkillCsvIssue> issues,
                                    Func<RowReader, T> parse, Func<T, string> key) where T : RoSkillCsvRow
        {
            var rows = new List<T>();
            if (src == null) return rows;
            var seen = key == null ? null : new Dictionary<string, RoSkillCsvRow>(StringComparer.Ordinal);

            IReadOnlyList<string> files;
            try
            {
                files = src.ListFiles(folder);
            }
            catch (Exception e)
            {
                issues.Add(new RoSkillCsvIssue(string.Empty, 0, folder, "cannot list the folder: " + e.Message));
                return rows;
            }
            if (files == null) return rows;

            var ordered = new List<string>(files);
            ordered.Sort(StringComparer.Ordinal);
            foreach (string file in ordered)
            {
                string text;
                try
                {
                    text = src.ReadText(folder, file);
                }
                catch (Exception e)
                {
                    issues.Add(new RoSkillCsvIssue(file, 0, folder, "cannot read the file: " + e.Message));
                    continue;
                }
                if (string.IsNullOrEmpty(text)) continue;
                if (text[0] == '﻿') text = text.Substring(1);

                string[] lines = text.Split('\n');
                bool headerSeen = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    int lineNo = i + 1;
                    if (line.Length == 0 || line[0] == '#') continue;

                    string[] cells = SplitCells(line);
                    if (!headerSeen)
                    {
                        headerSeen = true;
                        if (!HeaderMatches(cells, header))
                        {
                            issues.Add(new RoSkillCsvIssue(file, lineNo, folder, "wrong header, expected '" + string.Join(",", header) + "'; the file is skipped"));
                            break;
                        }
                        continue;
                    }

                    var reader = new RowReader(file, lineNo, folder, header, cells, issues);
                    if (!reader.CountOk()) continue;
                    T row = parse(reader);
                    reader.Tail(row);
                    if (reader.Failed) continue;

                    if (seen != null)
                    {
                        string k = key(row);
                        if (k != null)
                        {
                            if (seen.TryGetValue(k, out RoSkillCsvRow first))
                            {
                                issues.Add(new RoSkillCsvIssue(file, lineNo, folder,
                                    "duplicate key '" + k + "', already defined at " + first.File + ":" + first.Line.ToString(CultureInfo.InvariantCulture) + "; this row is ignored"));
                                continue;
                            }
                            seen[k] = row;
                        }
                    }
                    rows.Add(row);
                }
            }
            return rows;
        }

        static string[] SplitCells(string line)
        {
            string[] cells = line.Split(',');
            for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Trim();
            return cells;
        }

        static bool HeaderMatches(string[] cells, string[] header)
        {
            if (cells.Length != header.Length) return false;
            for (int i = 0; i < header.Length; i++)
                if (!string.Equals(cells[i], header[i], StringComparison.Ordinal)) return false;
            return true;
        }

        /// <summary>Typed access to the cells of one row; every bad cell becomes an issue with file and line and marks the row failed.</summary>
        sealed class RowReader
        {
            readonly string _file, _table;
            readonly int _line;
            readonly string[] _header;
            readonly string[] _cells;
            readonly List<RoSkillCsvIssue> _issues;

            public RowReader(string file, int line, string table, string[] header, string[] cells, List<RoSkillCsvIssue> issues)
            {
                _file = file;
                _line = line;
                _table = table;
                _header = header;
                _issues = issues;
                // Note is optional (last): a row may omit just that cell.
                _cells = new string[header.Length];
                for (int i = 0; i < _cells.Length; i++) _cells[i] = i < cells.Length ? cells[i] : string.Empty;
                _count = cells.Length;
            }

            readonly int _count;

            public bool Failed { get; private set; }

            public bool CountOk()
            {
                if (_count == _header.Length || _count == _header.Length - 1) return true;
                Failed = true;
                _issues.Add(new RoSkillCsvIssue(_file, _line, _table,
                    "expected " + (_header.Length - 1).ToString(CultureInfo.InvariantCulture) + " or " + _header.Length.ToString(CultureInfo.InvariantCulture)
                    + " cells (commas are not allowed inside a cell), found " + _count.ToString(CultureInfo.InvariantCulture) + "; the row is skipped"));
                return false;
            }

            public string Text(int col) { return _cells[col]; }

            public void Fail(int col, string message)
            {
                Failed = true;
                _issues.Add(new RoSkillCsvIssue(_file, _line, _table, "column " + _header[col] + ": " + message + " (value '" + _cells[col] + "'); the row is skipped"));
            }

            public string Required(int col)
            {
                if (_cells[col].Length == 0) Fail(col, "a value is required");
                return _cells[col];
            }

            public bool? Bool(int col, string expected = "expected 1 or 0")
            {
                string s = _cells[col];
                if (s.Length == 0) return null;
                if (s == "1" || string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)) return true;
                if (s == "0" || string.Equals(s, "false", StringComparison.OrdinalIgnoreCase)) return false;
                Fail(col, expected);
                return null;
            }

            public int? Int(int col, bool required)
            {
                string s = _cells[col];
                if (s.Length == 0)
                {
                    if (required) Fail(col, "a number is required");
                    return null;
                }
                if (!RoSkillRef.IsDigits(s) || !int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int v))
                {
                    Fail(col, "expected a non-negative whole number");
                    return null;
                }
                return v;
            }

            public byte? Byte(int col)
            {
                string s = _cells[col];
                if (s.Length == 0) return null;
                if (!RoSkillRef.IsDigits(s) || !byte.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out byte v))
                {
                    Fail(col, "expected a whole number from 0 to 255");
                    return null;
                }
                return v;
            }

            public float? Float(int col)
            {
                string s = _cells[col];
                if (s.Length == 0) return null;
                if (!float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || float.IsNaN(v) || float.IsInfinity(v))
                {
                    Fail(col, "expected a number");
                    return null;
                }
                return v;
            }

            public TEnum? EnumCell<TEnum>(int col, bool required) where TEnum : struct, Enum
            {
                string s = _cells[col];
                if (s.Length == 0)
                {
                    if (required) Fail(col, "a value is required");
                    return null;
                }
                return EnumText<TEnum>(col, s);
            }

            public TEnum? EnumText<TEnum>(int col, string s) where TEnum : struct, Enum
            {
                // Numbers are not enum names: Enum.TryParse would accept "7".
                if (s.Length > 0 && char.IsLetter(s[0]) && System.Enum.TryParse(s, true, out TEnum v) && System.Enum.IsDefined(typeof(TEnum), v))
                    return v;
                Fail(col, "not one of " + string.Join("|", System.Enum.GetNames(typeof(TEnum))));
                return null;
            }

            public RoSkillRef Skill(int col)
            {
                string s = _cells[col];
                if (s.Length == 0)
                {
                    Fail(col, "a skill is required");
                    return null;
                }
                if (!RoSkillRef.TryParse(s, out RoSkillRef value))
                {
                    Fail(col, "expected a skill id name, a number or a range a-b");
                    return null;
                }
                return value;
            }

            // Um id numérico ou um intervalo a-b; nomes não são aceitos.
            public bool IdRange(int col, out int first, out int last)
            {
                first = last = 0;
                if (!RoSkillRef.TryParse(_cells[col], out RoSkillRef value) || value.IsName)
                {
                    Fail(col, "expected an effect number or a range a-b");
                    return false;
                }
                first = value.First;
                last = value.Last;
                return true;
            }

            public RoEffectRef Effect(int col, bool required, bool allowNone)
            {
                string s = _cells[col];
                if (s.Length == 0)
                {
                    if (required) Fail(col, "an effect is required");
                    return null;
                }
                if (!RoEffectRef.TryParse(s, allowNone, out RoEffectRef value))
                {
                    Fail(col, allowNone ? "expected an effect number, an EF_* name or none" : "expected an effect number or an EF_* name");
                    return null;
                }
                return value;
            }

            // Source, ToCheck and Note are the last three columns of every table.
            public void Tail(RoSkillCsvRow row)
            {
                int n = _header.Length;
                row.File = _file;
                row.Line = _line;
                row.Note = _cells[n - 1];

                string src = _cells[n - 3];
                row.Source = DataSource.Unknown;
                if (src.Length == 0) Fail(n - 3, "a value is required (Data, Server, Lead or Unknown)");
                else
                {
                    DataSource? parsed = EnumText<DataSource>(n - 3, src);
                    // Imported e so da importacao do effects.txt (SPEC-0014 FR-11): um CSV autorado nao o escreve.
                    if (parsed == DataSource.Imported) Fail(n - 3, "not one of Data|Server|Lead|Unknown (Imported is written by the importer only)");
                    else if (parsed.HasValue) row.Source = parsed.Value;
                }

                string check = _cells[n - 2];
                if (check == "1") row.ToCheck = true;
                else if (check == "0") row.ToCheck = false;
                else Fail(n - 2, check.Length == 0 ? "a value is required (1 or 0)" : "expected 1 or 0");
            }
        }
    }
}
