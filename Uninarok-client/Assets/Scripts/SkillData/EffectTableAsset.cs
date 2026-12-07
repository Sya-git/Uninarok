using UnityEngine;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.1. Arrays gerados. Um ScriptableObject por arquivo, com o nome da classe:
    // sem isso o Unity grava o asset sem referência de script.
    public sealed class EffectTableAsset : ScriptableObject
    {
        public EffectEntry[] Entries;     // ordered by Id
        public EffectPart[] Parts;
        public EffectNameId[] Names;
    }
}
