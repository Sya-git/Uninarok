using UnityEditor;

namespace Uninarok.RoImport.Editor.Skills
{
    /// <summary>Editor menu of the skill data import (PLAN-0014 4.6; SPEC-0014 FR-1, FR-9). Editor only: the assembly is `includePlatforms: [Editor]`.</summary>
    public static class RoSkillDataMenu
    {
        /// <summary>Builds, writes what changed and prints the listing.</summary>
        [MenuItem("Tools/Ragnarok/Skills/Import Skill Data", priority = 50)]
        static void ImportSkillData() => RoSkillDataImporter.Run();

        /// <summary>Builds and prints the listing; writes no asset.</summary>
        [MenuItem("Tools/Ragnarok/Skills/Print Skill Data Listing", priority = 51)]
        static void PrintSkillDataListing() => RoSkillDataImporter.Run(write: false);

        /// <summary>Opens the read-only viewer of the built skill data (FR-9).</summary>
        [MenuItem("Tools/Ragnarok/Skills/Skill Data Viewer", priority = 52)]
        static void OpenSkillDataViewer() => RoSkillDataWindow.Open();

        /// <summary>Regenerates docs/specs/0014-skill-data/rustnarok-paths.md when its content changes (FR-12).</summary>
        [MenuItem("Tools/Ragnarok/Skills/Update Rustnarok Path Inventory")]
        static void UpdateRustPathInventory() => RoRustPathInventoryTool.Run();

        /// <summary>Regenerates docs/specs/0014-skill-data/visual-check.md, merging the existing file (FR-10, FR-11).</summary>
        [MenuItem("Tools/Ragnarok/Skills/Update Visual Check List")]
        static void UpdateVisualCheckList() => RoSkillVisualCheckTool.Run();
    }
}
