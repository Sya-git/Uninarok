using UnityEngine;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.1. Arrays gerados. Um ScriptableObject por arquivo, com o nome da classe:
    // sem isso o Unity grava o asset sem referência de script.
    public sealed class SkillMotionAsset : ScriptableObject
    {
        public SkillMotionRow[] Rows;     // ordered by SkillId, Caster
        public SkillMotion[] Defaults;    // length 3, indexed by CasterKind
    }
}
