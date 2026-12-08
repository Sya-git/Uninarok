using System.Collections.Generic;
using System.Globalization;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>One authored or imported value and where it was written: table, file, line, source and to-check (PLAN-0014 4.6, FR-9).</summary>
    public sealed class RoAuthoredAt
    {
        /// <summary>What the row set, e.g. <c>flags</c>, <c>motion Player</c>, <c>part 2</c>, <c>skill-effects Target</c>.</summary>
        public string Field { get; private set; }

        /// <summary>The file as <c>table/file.csv</c>.</summary>
        public string File { get; private set; }

        /// <summary>1-based line of the file.</summary>
        public int Line { get; private set; }

        public DataSource Source { get; private set; }
        public bool ToCheck { get; private set; }

        /// <summary>Free text for values that are not a CSV row (a motion taken from the client's begin-motion state).</summary>
        public string Note { get; private set; }

        public static RoAuthoredAt Of(string table, RoSkillCsvRow row, string field, string note = null)
        {
            return new RoAuthoredAt
            {
                Field = field,
                File = table + "/" + row.File,
                Line = row.Line,
                Source = row.Source,
                ToCheck = row.ToCheck,
                Note = note,
            };
        }

        /// <summary>Um valor importado: a linha do <c>effects.txt</c>, com a revisão da fonte na nota (FR-11, D14).</summary>
        internal static RoAuthoredAt OfImported(string field, int line, string revision)
        {
            return new RoAuthoredAt
            {
                Field = field,
                File = "effects.txt",
                Line = line,
                Source = DataSource.Imported,
                ToCheck = true,
                Note = "revision " + revision,
            };
        }

        /// <summary><c>file:line</c>.</summary>
        public string Where { get { return File + ":" + Line.ToString(CultureInfo.InvariantCulture); } }

        public override string ToString() { return Field + " " + Where; }
    }

    /// <summary>
    /// The file and line of every authored value the builder applied, kept for the editor viewer only (not written to the assets).
    /// Filled by <see cref="RoSkillDataBuilder"/>; reads return empty or null for a key with no authored row.
    /// </summary>
    public sealed class RoSkillProvenance
    {
        static readonly IReadOnlyList<RoAuthoredAt> None = new List<RoAuthoredAt>();

        readonly Dictionary<int, List<RoAuthoredAt>> _skills = new Dictionary<int, List<RoAuthoredAt>>();
        readonly Dictionary<int, List<RoAuthoredAt>> _effects = new Dictionary<int, List<RoAuthoredAt>>();
        readonly Dictionary<int, RoAuthoredAt> _messages = new Dictionary<int, RoAuthoredAt>();
        readonly Dictionary<SkillConstantKey, RoAuthoredAt> _constants = new Dictionary<SkillConstantKey, RoAuthoredAt>();
        readonly Dictionary<int, RoAuthoredAt> _jobs = new Dictionary<int, RoAuthoredAt>();
        readonly RoAuthoredAt[] _motionDefaults = new RoAuthoredAt[3];
        readonly HashSet<int> _partsWithoutAsset = new HashSet<int>();

        /// <summary>The authored values of a skill (flags, motions, skill-effect rows), in the order they were applied.</summary>
        public IReadOnlyList<RoAuthoredAt> ForSkill(int skillId) { return _skills.TryGetValue(skillId, out var l) ? l : None; }

        /// <summary>The authored part rows of an effect id, or the <c>effects.txt</c> lines of an imported one.</summary>
        public IReadOnlyList<RoAuthoredAt> ForEffect(int effectId) { return _effects.TryGetValue(effectId, out var l) ? l : None; }

        /// <summary>The refusal row that mapped a cause, or null.</summary>
        public RoAuthoredAt ForMessage(int cause) { return _messages.TryGetValue(cause, out var a) ? a : null; }

        /// <summary>The constants row of a key, or null.</summary>
        public RoAuthoredAt ForConstant(SkillConstantKey key) { return _constants.TryGetValue(key, out var a) ? a : null; }

        /// <summary>The covered-jobs row that covers a job id, or null.</summary>
        public RoAuthoredAt ForCoveredJob(int job) { return _jobs.TryGetValue(job, out var a) ? a : null; }

        /// <summary>The <c>default</c> motion row of a caster kind, or null.</summary>
        public RoAuthoredAt ForMotionDefault(CasterKind kind) { return _motionDefaults[(int)kind]; }

        /// <summary>True when the part at this index of <c>EffectParts</c> has no asset path, an invalid one, or one the asset check did not find.</summary>
        public bool PartHasNoAsset(int partIndex) { return _partsWithoutAsset.Contains(partIndex); }

        /// <summary>Adds a value; a skill may have several (skill-effect refs).</summary>
        internal void AddSkill(int skillId, RoAuthoredAt at)
        {
            if (!_skills.TryGetValue(skillId, out var list)) _skills[skillId] = list = new List<RoAuthoredAt>();
            list.Add(at);
        }

        /// <summary>Sets a value; a later one with the same field replaces the earlier (the last row wins, as in the build).</summary>
        internal void SetSkill(int skillId, RoAuthoredAt at)
        {
            if (!_skills.TryGetValue(skillId, out var list)) _skills[skillId] = list = new List<RoAuthoredAt>();
            int i = list.FindIndex(a => a.Field == at.Field);
            if (i >= 0) list[i] = at; else list.Add(at);
        }

        internal void AddEffect(int effectId, RoAuthoredAt at)
        {
            if (!_effects.TryGetValue(effectId, out var list)) _effects[effectId] = list = new List<RoAuthoredAt>();
            list.Add(at);
        }

        internal void SetMessage(int cause, RoAuthoredAt at) { _messages[cause] = at; }
        internal void SetConstant(SkillConstantKey key, RoAuthoredAt at) { _constants[key] = at; }
        internal void SetCoveredJob(int job, RoAuthoredAt at) { _jobs[job] = at; }
        internal void SetMotionDefault(CasterKind kind, RoAuthoredAt at) { _motionDefaults[(int)kind] = at; }
        internal void MarkPartWithoutAsset(int partIndex) { _partsWithoutAsset.Add(partIndex); }
    }
}
