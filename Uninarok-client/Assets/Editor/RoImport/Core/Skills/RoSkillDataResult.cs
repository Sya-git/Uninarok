using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// The content of the generated assets as plain arrays (PLAN-0014 4.5) plus the listing.
    /// </summary>
    public sealed class RoSkillDataResult
    {
        // SkillCatalog.asset
        public SkillRecord[] Skills = Array.Empty<SkillRecord>();
        public JobRecord[] Jobs = Array.Empty<JobRecord>();
        public int[] SkillIdsByJob = Array.Empty<int>();
        // SPEC-0019 4.1 e 4.10 (stub da T1.1: preenchidos pelo builder na T1.4).
        public SkillPrerequisite[] Prerequisites = Array.Empty<SkillPrerequisite>();
        public int[] SpAmounts = Array.Empty<int>();
        public int[] SkillSlotsByJob = Array.Empty<int>();
        public SkillCastTime[] CastTimes = Array.Empty<SkillCastTime>();

        // SkillDescriptions.asset (SPEC-0019 4.10): as linhas de cada skill, em ordem crescente de id.
        public int[] DescriptionSkillIds = Array.Empty<int>();
        public int[] DescriptionFirstLine = Array.Empty<int>();
        public int[] DescriptionLineCount = Array.Empty<int>();
        public string[] DescriptionLines = Array.Empty<string>();

        // SkillMotions.asset: only explicit rows (authored or client state); the caster defaults are apart, indexed by CasterKind.
        public SkillMotionRow[] MotionRows = Array.Empty<SkillMotionRow>();
        public SkillMotion[] MotionDefaults = new SkillMotion[3];

        // EffectTable.asset
        public EffectEntry[] Effects = Array.Empty<EffectEntry>();
        public EffectPart[] EffectParts = Array.Empty<EffectPart>();
        public EffectNameId[] EffectNames = Array.Empty<EffectNameId>();

        // SkillEffects.asset
        public SkillEffectRow[] SkillEffectRows = Array.Empty<SkillEffectRow>();
        public SkillEffectRef[] SkillEffectRefs = Array.Empty<SkillEffectRef>();
        public GroundUnitEffect[] GroundUnits = Array.Empty<GroundUnitEffect>();
        public int[] CastAuraByElement = NoEffects(10);
        public int LockOnEffect = -1;
        public int CellMarkerEffect = -1;
        public PerBlowRule PerBlow = new PerBlowRule
        {
            DefaultEffect = -1,
            ExceptSkills = Array.Empty<int>(),
            ExceptEffects = Array.Empty<int>(),
            DamageTypes = Array.Empty<byte>(),
        };

        // SkillMessages.asset, SkillConstants.asset
        public SkillMessage[] Messages = Array.Empty<SkillMessage>();
        public SkillConstant[] Constants = Array.Empty<SkillConstant>();

        public RoSkillDataReport Report = new RoSkillDataReport();

        /// <summary>false sem o <c>effects.txt</c>: o importador não reescreve EffectTable nem SkillEffects (FR-11, D16).</summary>
        public bool HasImported;

        /// <summary>The file and line of each authored value; for the editor viewer, not part of any asset.</summary>
        public RoSkillProvenance Provenance = new RoSkillProvenance();

        static int[] NoEffects(int count)
        {
            var a = new int[count];
            for (int i = 0; i < a.Length; i++) a[i] = -1;
            return a;
        }
    }

    /// <summary>
    /// The import listing (FR-8): problems by section and the decoded-versus-authored conflicts, each item once, plus counts.
    /// <see cref="ToText"/> is deterministic (invariant culture, sections in a fixed order, items in the order they were found).
    /// </summary>
    public sealed class RoSkillDataReport
    {
        readonly Dictionary<string, List<string>> _problems = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        readonly List<string> _conflicts = new List<string>();
        readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);
        readonly SortedDictionary<string, int> _decoded = new SortedDictionary<string, int>(StringComparer.Ordinal);

        // Section names (also the titles in the listing); the builder files its problems under these.
        internal const string SectionDecoded = "decoded entries per file";
        internal const string SectionMissingFiles = "missing client files";
        internal const string SectionUndecodable = "undecodable entries";
        internal const string SectionCoverage = "skills without an effect row";
        internal const string SectionUnresolved = "unresolved effect names";
        internal const string SectionEffectIds = "skill effect ids without an effect entry";
        internal const string SectionEffectDuplicates = "duplicate effect names";
        internal const string SectionEffectNames = "effect names without an id";
        internal const string SectionEffectPaths = "effect part paths without an asset";
        internal const string SectionWavs = "wavs without a cue";
        internal const string SectionActorStates = "actor states without an action";
        internal const string SectionConflicts = "conflicts";
        internal const string SectionCatalog = "catalog";
        internal const string SectionJobs = "jobs";
        internal const string SectionMotions = "motions";
        internal const string SectionRefusals = "refusals";
        internal const string SectionConstants = "constants";
        internal const string SectionSkillEffects = "skill effects";
        internal const string SectionGlobals = "globals";
        internal const string SectionAuthored = "authored rows";
        internal const string SectionImport = "effects.txt import";
        internal const string SectionFamilies = "effect families";
        internal const string SectionSp = "SP cliente × servidor";
        internal const string SectionNeeds = "Pré-requisitos cliente × servidor";

        /// <summary>The fixed order of the sections of the listing (not a sort of their names).</summary>
        static readonly string[] SectionOrder =
        {
            SectionDecoded, SectionMissingFiles, SectionUndecodable,
            SectionCoverage, SectionUnresolved, SectionEffectIds, SectionFamilies,
            SectionEffectDuplicates, SectionEffectNames, SectionEffectPaths, SectionWavs,
            SectionActorStates, SectionConflicts, SectionImport,
            SectionCatalog, SectionJobs, SectionMotions, SectionRefusals, SectionConstants, SectionSkillEffects, SectionGlobals,
            SectionSp, SectionNeeds,
            SectionAuthored,
        };

        /// <summary>Rows (skills, motions, messages, constants) still marked "to check".</summary>
        public int ToCheckRows;

        /// <summary>Skills a covered job or the server's NPC_* list needs an effect row for and has none (a skill that several covered jobs list counts under each).</summary>
        public int MissingInCovered;

        public int SkillCount;
        public int JobCount;
        public int MotionRowCount;
        public int MessageCount;
        public int ConstantCount;
        public int EffectCount;
        public int SkillEffectRowCount;

        /// <summary>Skill-to-effect refs whose effect name or id resolved to an id, and those whose EF_* name has no id (FR-5, FR-8).</summary>
        public int ResolvedEffectRefs;
        public int UnresolvedEffectRefs;

        /// <summary>Caminho do <c>effects.txt</c>, dado por quem leu o arquivo; null imprime só o nome.</summary>
        public string ImportSource;

        /// <summary>Texturas citadas pelas linhas e ausentes dos dados, contadas por quem escreve os assets; null sem fonte.</summary>
        public int? ImportMissingTextures;

        /// <summary>Revisão da fonte; null = sem fonte, impressa como "ausente" (FR-11, D16).</summary>
        internal string ImportRevision;

        // Linhas informativas da seção de importação: impressas antes dos problemas e fora da contagem deles.
        internal readonly List<string> ImportSummary = new List<string>();

        /// <summary>Authored value used over a different decoded one, each pair once per run (D3).</summary>
        public IReadOnlyList<string> Conflicts { get { return _conflicts; } }

        /// <summary>The section names that have problems, ordinal.</summary>
        public IReadOnlyList<string> Sections
        {
            get
            {
                var names = new List<string>(_problems.Keys);
                names.Sort(StringComparer.Ordinal);
                return names;
            }
        }

        /// <summary>The problems of a section in the order they were found; empty for an unknown section.</summary>
        public IReadOnlyList<string> Problems(string section)
        {
            return _problems.TryGetValue(section, out var list) ? list : (IReadOnlyList<string>)Array.Empty<string>();
        }

        public int ProblemCount
        {
            get
            {
                int n = 0;
                foreach (var list in _problems.Values) n += list.Count;
                return n;
            }
        }

        internal void AddProblem(string section, string text)
        {
            if (!_seen.Add("P|" + section + "|" + text)) return;
            if (!_problems.TryGetValue(section, out var list)) _problems[section] = list = new List<string>();
            list.Add(text);
        }

        internal void AddConflict(string text)
        {
            if (_seen.Add("C|" + text)) _conflicts.Add(text);
        }

        /// <summary>
        /// Takes the summary of the decoding of the client files: decoded counts per file, missing files and entries that could
        /// not be decoded (PLAN-0014 4.5). Called by the importer after <see cref="RoSkillDataBuilder.Build"/>; calling it again
        /// with the same log adds nothing.
        /// </summary>
        public void AddDecodeLog(RoSkillDecodeLog log)
        {
            if (log == null) return;
            foreach (string file in log.DecodedFiles) _decoded[file] = log.DecodedCount(file);
            foreach (string file in log.MissingFiles) AddProblem(SectionMissingFiles, file);
            foreach (string entry in log.UndecodableEntries) AddProblem(SectionUndecodable, entry);
        }

        /// <summary>
        /// The listing text: the counts, then every section of <see cref="SectionOrder"/> in that order with its count (0 when
        /// empty, so the owner sees the check ran), then any other section by ordinal name. Each item appears once.
        /// </summary>
        public string ToText()
        {
            var sb = new StringBuilder();
            Line(sb, "Skill data listing");
            Line(sb, "skills: " + Num(SkillCount));
            Line(sb, "jobs: " + Num(JobCount));
            Line(sb, "motion rows: " + Num(MotionRowCount));
            Line(sb, "messages: " + Num(MessageCount));
            Line(sb, "constants: " + Num(ConstantCount));
            Line(sb, "effects: " + Num(EffectCount));
            Line(sb, "skill effect rows: " + Num(SkillEffectRowCount));
            Line(sb, "effect refs resolved: " + Num(ResolvedEffectRefs) + ", unresolved: " + Num(UnresolvedEffectRefs));
            Line(sb, "skills missing in covered jobs and NPC_*: " + Num(MissingInCovered));
            Line(sb, "rows to check: " + Num(ToCheckRows));
            var printed = new HashSet<string>(StringComparer.Ordinal);
            foreach (string section in SectionOrder)
            {
                printed.Add(section);
                PrintSection(sb, section);
            }
            foreach (string section in Sections)
                if (!printed.Contains(section)) PrintSection(sb, section);
            return sb.ToString();
        }

        void PrintSection(StringBuilder sb, string section)
        {
            IReadOnlyList<string> items;
            if (section == SectionConflicts) items = _conflicts;
            else if (section == SectionDecoded)
            {
                var lines = new List<string>();
                foreach (var kv in _decoded) lines.Add(kv.Key + ": " + Num(kv.Value));
                items = lines;
            }
            else items = Problems(section);
            Line(sb, section + " (" + Num(items.Count) + ")");
            if (section == SectionImport)
            {
                Line(sb, "  source: " + (ImportRevision == null
                    ? "ausente" + (ImportSource == null ? "" : " (" + ImportSource + ")")
                    : (ImportSource ?? "effects.txt") + ", revision " + ImportRevision));
                foreach (string line in ImportSummary) Line(sb, "  " + line);
                if (ImportMissingTextures.HasValue) Line(sb, "  line asset textures missing: " + Num(ImportMissingTextures.Value));
            }
            foreach (string item in items) Line(sb, "  " + item);
        }

        static string Num(int n) { return n.ToString(CultureInfo.InvariantCulture); }

        static void Line(StringBuilder sb, string text) { sb.Append(text).Append('\n'); }
    }
}
