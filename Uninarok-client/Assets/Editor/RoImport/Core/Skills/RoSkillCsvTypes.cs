using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>Where the authored CSV text comes from (PLAN-0014 §4.4): disk in the importer, memory in tests.</summary>
    public interface IRoSkillCsvSource
    {
        /// <summary>The <c>*.csv</c> file names of a table folder in ordinal order; an absent folder is an empty list.</summary>
        IReadOnlyList<string> ListFiles(string folder);

        /// <summary>The text of one listed file.</summary>
        string ReadText(string folder, string file);
    }

    /// <summary>Reads <c>&lt;root&gt;/&lt;folder&gt;/*.csv</c> from disk (root is <c>Assets/Editor/RoImport/Skills/Data</c> in the project).</summary>
    public sealed class RoSkillCsvDiskSource : IRoSkillCsvSource
    {
        readonly string _root;

        public RoSkillCsvDiskSource(string root)
        {
            _root = root;
        }

        public IReadOnlyList<string> ListFiles(string folder)
        {
            string dir = Path.Combine(_root ?? string.Empty, folder);
            var names = new List<string>();
            if (!Directory.Exists(dir)) return names;
            foreach (string path in Directory.GetFiles(dir, "*.csv"))
                names.Add(Path.GetFileName(path));
            names.Sort(StringComparer.Ordinal);
            return names;
        }

        public string ReadText(string folder, string file)
        {
            return File.ReadAllText(Path.Combine(_root ?? string.Empty, folder, file), System.Text.Encoding.UTF8);
        }
    }

    /// <summary>A malformed cell, a wrong header or a duplicate key of an authored file (FR-8). Line is 1-based, 0 when the whole file is meant.</summary>
    public sealed class RoSkillCsvIssue
    {
        public RoSkillCsvIssue(string file, int line, string table, string message)
        {
            File = file;
            Line = line;
            Table = table;
            Message = message;
        }

        public string File { get; }
        public int Line { get; }
        public string Table { get; }
        public string Message { get; }

        public override string ToString()
        {
            return Table + "/" + File + ":" + Line.ToString(CultureInfo.InvariantCulture) + " " + Message;
        }
    }

    /// <summary>A skill as written in a CSV: an id name (<c>SM_BASH</c>), a number or a number range <c>5401-5507</c>. Resolved by the builder.</summary>
    public sealed class RoSkillRef
    {
        RoSkillRef(string text) { Text = text; }

        public string Text { get; private set; }
        public bool IsRange { get; private set; }
        public bool IsNumber { get; private set; }
        public bool IsName { get { return !IsRange && !IsNumber; } }
        /// <summary>The number, or the first id of a range.</summary>
        public int First { get; private set; }
        /// <summary>The last id of a range (equal to First for a number).</summary>
        public int Last { get; private set; }

        public static bool TryParse(string text, out RoSkillRef value)
        {
            value = null;
            if (string.IsNullOrEmpty(text)) return false;
            if (IsDigits(text))
            {
                if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int n)) return false;
                value = new RoSkillRef(text) { IsNumber = true, First = n, Last = n };
                return true;
            }
            int dash = text.IndexOf('-');
            if (dash > 0)
            {
                string a = text.Substring(0, dash), b = text.Substring(dash + 1);
                if (!IsDigits(a) || !IsDigits(b)) return false;
                if (!int.TryParse(a, NumberStyles.None, CultureInfo.InvariantCulture, out int first)) return false;
                if (!int.TryParse(b, NumberStyles.None, CultureInfo.InvariantCulture, out int last)) return false;
                if (last < first) return false;
                value = new RoSkillRef(text) { IsRange = true, First = first, Last = last };
                return true;
            }
            if (!IsIdentifier(text)) return false;
            value = new RoSkillRef(text);
            return true;
        }

        internal static bool IsDigits(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (c < '0' || c > '9') return false;
            return true;
        }

        internal static bool IsIdentifier(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool letter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '_';
                if (!letter && !(i > 0 && c >= '0' && c <= '9')) return false;
            }
            return true;
        }

        public override string ToString() { return Text; }
    }

    /// <summary>An effect as written in a CSV: a number, an <c>EF_*</c> name, or <c>none</c> where the column allows it. Resolved by the builder.</summary>
    public sealed class RoEffectRef
    {
        RoEffectRef(string text) { Text = text; }

        public string Text { get; private set; }
        public bool IsNone { get; private set; }
        public bool IsNumber { get; private set; }
        public bool IsName { get { return !IsNone && !IsNumber; } }
        /// <summary>The effect id when IsNumber, else -1.</summary>
        public int Number { get; private set; }

        public static bool TryParse(string text, bool allowNone, out RoEffectRef value)
        {
            value = null;
            if (string.IsNullOrEmpty(text)) return false;
            if (RoSkillRef.IsDigits(text))
            {
                if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int n)) return false;
                value = new RoEffectRef(text) { IsNumber = true, Number = n };
                return true;
            }
            if (allowNone && string.Equals(text, "none", StringComparison.OrdinalIgnoreCase))
            {
                value = new RoEffectRef(text) { IsNone = true, Number = -1 };
                return true;
            }
            if (text.StartsWith("EF_", StringComparison.Ordinal) && RoSkillRef.IsIdentifier(text))
            {
                value = new RoEffectRef(text) { Number = -1 };
                return true;
            }
            return false;
        }

        public override string ToString() { return Text; }
    }

    /// <summary>Which caster kinds a motion row is for; <c>All</c> expands to the three kinds in the builder.</summary>
    public enum RoMotionCaster : byte { Player, Doram, Monster, All }

    /// <summary>Common to every authored row: where it was written and its Source, ToCheck and Note (FR-7, FR-8).</summary>
    public abstract class RoSkillCsvRow
    {
        public string File { get; internal set; }
        public int Line { get; internal set; }
        public DataSource Source { get; internal set; }
        public bool ToCheck { get; internal set; }
        public string Note { get; internal set; }
    }

    /// <summary><c>covered-jobs/</c>: a <c>JT_*</c> job whose skill list must be covered.</summary>
    public sealed class RoCoveredJobRow : RoSkillCsvRow
    {
        public string Job { get; internal set; }
    }

    /// <summary><c>flags/</c>: catalog flags of a skill or a skill range. A null flag is "not given" (the server db decides).</summary>
    public sealed class RoSkillFlagRow : RoSkillCsvRow
    {
        public RoSkillRef Skill { get; internal set; }
        public bool? HideName { get; internal set; }
        public bool? HideCastBar { get; internal set; }
        public bool? HideCastAura { get; internal set; }
        public bool? Guild { get; internal set; }
        public bool? FreeCastNormal { get; internal set; }
        public bool? FreeCastReduced { get; internal set; }
        public bool? HealAmount { get; internal set; }
        /// <summary>SPEC-0014 FR-2, D47: o nome sai no uso, não no começo do cast.</summary>
        public bool? NameOnUse { get; internal set; }
    }

    /// <summary><c>actor-states/</c>: an <c>ST_*</c> actor state mapped to a SkillAction.</summary>
    public sealed class RoActorStateRow : RoSkillCsvRow
    {
        public string State { get; internal set; }
        public SkillAction Action { get; internal set; }
    }

    /// <summary><c>motions/</c>: a motion override; Skill may be the name <c>default</c> for the per-caster default (FR-3).</summary>
    public sealed class RoMotionRow : RoSkillCsvRow
    {
        public RoSkillRef Skill { get; internal set; }
        public RoMotionCaster Caster { get; internal set; }
        public SkillAction? Cast { get; internal set; }
        public bool? CastFrozen { get; internal set; }
        public SkillAction? Use { get; internal set; }
        public byte? SliceFirst { get; internal set; }
        public byte? SliceCount { get; internal set; }
        public bool? FastMove { get; internal set; }
    }

    /// <summary><c>effects/</c>: one part of an effect.</summary>
    public sealed class RoEffectPartRow : RoSkillCsvRow
    {
        public RoEffectRef Effect { get; internal set; }
        public string Name { get; internal set; }
        public int Part { get; internal set; }
        public EffectPartKind Kind { get; internal set; }
        public string Asset { get; internal set; }
        public string Wav { get; internal set; }
        public int? DelayMs { get; internal set; }
        public int? DurationMs { get; internal set; }
        public bool? Loop { get; internal set; }
        /// <summary>Loop = <c>once</c> (D39): a parte toca uma vez numa unidade de chão; Loop fica falso.</summary>
        public bool Once { get; internal set; }
        public byte? Duplicates { get; internal set; }
        public int? IntervalMs { get; internal set; }
        public bool? Attached { get; internal set; }
        public float? Height { get; internal set; }
        public float? Scale { get; internal set; }
        public EffectDirection? Direction { get; internal set; }
    }

    /// <summary><c>skill-effects/</c>: one skill-to-effect ref (several per role are allowed) or <c>none</c>.</summary>
    public sealed class RoSkillEffectRow : RoSkillCsvRow
    {
        public RoSkillRef Skill { get; internal set; }
        /// <summary>True for the role <c>none</c> (no explicit effect); Role and Effect are then unused.</summary>
        public bool NoEffect { get; internal set; }
        public SkillEffectRole Role { get; internal set; }
        /// <summary>0 = every level.</summary>
        public byte Level { get; internal set; }
        public RoEffectRef Effect { get; internal set; }
    }

    /// <summary><c>globals/</c>: unit, aura, lockon, cellmarker, perblow, perblow-except, perblow-damagetype.</summary>
    public sealed class RoGlobalRow : RoSkillCsvRow
    {
        public string Kind { get; internal set; }
        /// <summary>As written (empty for lockon, cellmarker, perblow).</summary>
        public string Key { get; internal set; }
        /// <summary>The key as a number for unit, aura and perblow-damagetype, else -1.</summary>
        public int KeyNumber { get; internal set; }
        /// <summary>The key as a skill for perblow-except, else null.</summary>
        public RoSkillRef KeySkill { get; internal set; }
        /// <summary>Null when the cell is empty (only perblow-damagetype may leave it so).</summary>
        public RoEffectRef Effect { get; internal set; }
    }

    /// <summary><c>refusals/</c>: a use-skill failure cause of Hercules mapped to a client message key.</summary>
    public sealed class RoRefusalRow : RoSkillCsvRow
    {
        public string Cause { get; internal set; }
        public string HerculesName { get; internal set; }
        public string MsiKey { get; internal set; }
    }

    /// <summary><c>constants/</c>: a SkillConstantKey value, as text (a number or a <c>#rrggbbaa</c> colour) with its unit.</summary>
    public sealed class RoConstantRow : RoSkillCsvRow
    {
        public SkillConstantKey Key { get; internal set; }
        public string Value { get; internal set; }
        public string Unit { get; internal set; }
    }

    /// <summary><c>families/</c>: ids de efeito desenhados por uma família de procedural (SPEC-0014 FR-10).</summary>
    public sealed class RoFamilyRow : RoSkillCsvRow
    {
        /// <summary>O id, ou o primeiro do intervalo.</summary>
        public int First { get; internal set; }
        /// <summary>O último id do intervalo (igual a First para um id só).</summary>
        public int Last { get; internal set; }
        /// <summary>Nome da família em <c>EffectProcedures</c>, como escrito.</summary>
        public string Family { get; internal set; }
        /// <summary>Arquivo de referência no rustnarok; vazio quando não informado.</summary>
        public string Reference { get; internal set; }
    }
}
