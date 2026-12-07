using UnityEngine;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.1. Arrays gerados. Um ScriptableObject por arquivo, com o nome da classe:
    // sem isso o Unity grava o asset sem referência de script.
    public sealed class SkillCatalogAsset : ScriptableObject
    {
        public SkillRecord[] Skills;      // ordered by Id
        public JobRecord[] Jobs;          // ordered by Job
        public int[] SkillIdsByJob;
    }
}
