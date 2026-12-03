using System;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.2. Stub: the body arrives in T1.3.
    public sealed class SkillDatabase
    {
        public static AsyncOperationHandle<SkillDatabase> LoadAsync() => throw new NotImplementedException();
        public static SkillDatabase Create(SkillCatalogAsset c, SkillMotionAsset m, EffectTableAsset e,
                                           SkillEffectAsset s, SkillMessageAsset g, SkillConstantsAsset k) => throw new NotImplementedException();
        public void Release() => throw new NotImplementedException();
        public bool TryGetSkill(int skillId, out SkillRecord skill) => throw new NotImplementedException();
        public string DisplayName(int skillId, SkillLanguage preferred = SkillLanguage.EnUs) => throw new NotImplementedException();
        public bool TryGetJob(int job, out JobRecord record) => throw new NotImplementedException();
        public ArraySegment<int> SkillsOf(in JobRecord record) => throw new NotImplementedException();
        public SkillMotion Motion(int skillId, CasterKind caster) => throw new NotImplementedException();
        public SkillEffectAnswer GetSkillEffects(int skillId, out SkillEffectRow row) => throw new NotImplementedException();
        public ArraySegment<SkillEffectRef> Refs(in SkillEffectRow row) => throw new NotImplementedException();
        public bool TryGetEffect(int effectId, out EffectEntry entry) => throw new NotImplementedException();
        public bool TryGetEffect(string efName, out EffectEntry entry) => throw new NotImplementedException();
        public ArraySegment<EffectPart> Parts(in EffectEntry entry) => throw new NotImplementedException();
        public int GroundUnitEffect(int unitType) => throw new NotImplementedException();
        public int CastAura(int element) => throw new NotImplementedException();
        public int LockOnEffect => throw new NotImplementedException();
        public int CellMarkerEffect => throw new NotImplementedException();
        public PerBlowRule PerBlow => throw new NotImplementedException();
        public bool TryGetRefusal(int cause, out SkillMessage message) => throw new NotImplementedException();
        public string Text(in SkillMessage message, SkillLanguage preferred = SkillLanguage.EnUs) => throw new NotImplementedException();
        public SkillConstant Constant(SkillConstantKey key) => throw new NotImplementedException();
    }
}
