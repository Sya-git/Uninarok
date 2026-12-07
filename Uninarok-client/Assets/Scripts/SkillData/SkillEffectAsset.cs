using UnityEngine;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.1. Arrays gerados. Um ScriptableObject por arquivo, com o nome da classe:
    // sem isso o Unity grava o asset sem referência de script.
    public sealed class SkillEffectAsset : ScriptableObject
    {
        public SkillEffectRow[] Rows;     // ordered by SkillId
        public SkillEffectRef[] Refs;
        public GroundUnitEffect[] GroundUnits;
        public int[] CastAuraByElement;   // length 10
        public int LockOnEffect;
        public int CellMarkerEffect;
        public PerBlowRule PerBlow;
    }
}
