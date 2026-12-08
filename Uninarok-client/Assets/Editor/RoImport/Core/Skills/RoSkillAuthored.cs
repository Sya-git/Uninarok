using System.Collections.Generic;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// The authored data of PLAN-0014 §4.4, all ten tables read from CSV (FR-2..FR-8, FR-10). Every row knows its file and line; malformed
    /// cells, wrong headers and duplicate keys are in <see cref="Issues"/>. A missing file or folder is an empty table, not an issue.
    /// </summary>
    public sealed class RoSkillAuthored
    {
        /// <summary>The authored data folder, relative to the Unity project root.</summary>
        public const string DefaultRelativeRoot = "Assets/Editor/RoImport/Skills/Data";

        public IReadOnlyList<RoCoveredJobRow> CoveredJobs { get; private set; }
        public IReadOnlyList<RoSkillFlagRow> Flags { get; private set; }
        public IReadOnlyList<RoActorStateRow> ActorStates { get; private set; }
        public IReadOnlyList<RoMotionRow> Motions { get; private set; }
        public IReadOnlyList<RoEffectPartRow> Effects { get; private set; }
        public IReadOnlyList<RoSkillEffectRow> SkillEffects { get; private set; }
        public IReadOnlyList<RoGlobalRow> Globals { get; private set; }
        public IReadOnlyList<RoRefusalRow> Refusals { get; private set; }
        public IReadOnlyList<RoConstantRow> Constants { get; private set; }
        public IReadOnlyList<RoFamilyRow> Families { get; private set; }
        public IReadOnlyList<RoSkillCsvIssue> Issues { get; private set; }

        /// <summary>Reads every table from a source. Never throws.</summary>
        public static RoSkillAuthored Load(IRoSkillCsvSource source)
        {
            var issues = new List<RoSkillCsvIssue>();
            return new RoSkillAuthored
            {
                CoveredJobs = RoSkillCsv.ReadCoveredJobs(source, issues),
                Flags = RoSkillCsv.ReadFlags(source, issues),
                ActorStates = RoSkillCsv.ReadActorStates(source, issues),
                Motions = RoSkillCsv.ReadMotions(source, issues),
                Effects = RoSkillCsv.ReadEffects(source, issues),
                SkillEffects = RoSkillCsv.ReadSkillEffects(source, issues),
                Globals = RoSkillCsv.ReadGlobals(source, issues),
                Refusals = RoSkillCsv.ReadRefusals(source, issues),
                Constants = RoSkillCsv.ReadConstants(source, issues),
                Families = RoSkillCsv.ReadFamilies(source, issues),
                Issues = issues,
            };
        }

        /// <summary>Reads the tables under <paramref name="dataRoot"/> (the folder that holds covered-jobs/, flags/, …) from disk.</summary>
        public static RoSkillAuthored LoadFromDisk(string dataRoot)
        {
            return Load(new RoSkillCsvDiskSource(dataRoot));
        }
    }
}
