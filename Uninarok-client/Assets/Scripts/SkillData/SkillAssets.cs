using UnityEngine;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.1. Generated arrays; each is ordered as the plan states.
    public sealed class SkillCatalogAsset : ScriptableObject
    {
        public SkillRecord[] Skills;      // ordered by Id
        public JobRecord[] Jobs;          // ordered by Job
        public int[] SkillIdsByJob;
    }

    public sealed class SkillMotionAsset : ScriptableObject
    {
        public SkillMotionRow[] Rows;     // ordered by SkillId, Caster
        public SkillMotion[] Defaults;    // length 3, indexed by CasterKind
    }

    public sealed class EffectTableAsset : ScriptableObject
    {
        public EffectEntry[] Entries;     // ordered by Id
        public EffectPart[] Parts;
        public EffectNameId[] Names;
    }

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

    public sealed class SkillMessageAsset : ScriptableObject
    {
        public SkillMessage[] Messages;   // ordered by Cause
    }

    public sealed class SkillConstantsAsset : ScriptableObject
    {
        public SkillConstant[] Constants; // ordered by Key
    }
}
