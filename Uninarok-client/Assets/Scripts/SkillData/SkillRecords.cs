using System;
using UnityEngine;
using Uninarok.Audio;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.1.
    [Serializable] public struct SkillRecord
    {
        public int Id; public string IdName; public string[] Names;        // Names[(int)SkillLanguage], "" when absent
        public bool HasIcon;
        public SkillFlags Flags; public DataSource HideSource; public bool HideToCheck;
        // SPEC-0019 plano 4.1 e 4.10 (campos novos no fim). Stub da T1.1: preenchidos pelas tarefas do importador.
        public bool SeparateLevels;            // bSeperateLv; false se ausente ou skill só do servidor
        public byte MaxLevel;                  // MaxLv da lista base; 0 = sem dado
        public int FirstNeed, NeedCount;       // _NeedSkillList em SkillCatalogAsset.Prerequisites
        public int FirstSp, SpCount;           // SpAmount em SkillCatalogAsset.SpAmounts; SpCount 0 = sem dado
        public int FirstCast, CastCount;       // SkillCatalogAsset.CastTimes, por nível; CastCount 0 = sem dado
    }

    // SPEC-0019 plano 4.1: pré-requisito de uma skill (skill e nível necessário).
    [Serializable] public struct SkillPrerequisite { public int SkillId; public byte Level; }

    // SPEC-0019 plano 4.10: tempos do servidor, em ms, de um nível.
    [Serializable] public struct SkillCastTime { public int Fixed, Variable, AfterCast, Cooldown; }

    // Parent -1 = none; skills index SkillIdsByJob.
    [Serializable] public struct JobRecord { public int Job; public string Name; public int Parent; public int FirstSkill, SkillCount; public bool Covered; }

    [Serializable] public struct SkillMotion
    {
        public SkillAction Cast; public bool CastFrozen;
        public SkillAction Use; public byte SliceFirst, SliceCount;         // SliceCount 0 = whole action
        public bool FastMove; public MotionOrigin Origin; public DataSource Source; public bool ToCheck;
    }

    // One motion row per (skill, caster); Rows is ordered by SkillId, Caster.
    [Serializable] public struct SkillMotionRow { public int SkillId; public CasterKind Caster; public SkillMotion Motion; }

    [Serializable] public struct EffectPart
    {
        public EffectPartKind Kind; public string Asset;
        public string Wav; public SoundCue Cue; public int DelayMs;          // SoundCue from Uninarok.Audio; null when none
        public int DurationMs; public bool Loop; public byte Duplicates; public int DuplicateIntervalMs;
        public bool Attached; public float HeightOffset, Scale; public EffectDirection Direction;
        public bool Once;                                                    // SPEC-0014 D39: toca uma vez numa unidade de chao, sem laco nem recomeco
    }

    [Serializable] public struct EffectEntry { public int Id; public string Name; public int FirstPart, PartCount; public DataSource Source; public bool ToCheck; }

    // EF_* name to effect id.
    [Serializable] public struct EffectNameId { public string Name; public int Id; }

    // Level 0 = every level; EffectId -1 = unresolved.
    [Serializable] public struct SkillEffectRef { public SkillEffectRole Role; public byte Level; public int EffectId; public string Given; }

    [Serializable] public struct SkillEffectRow
    {
        public int SkillId; public bool NoEffect; public int FirstRef, RefCount;
        public string WaveName, TargetWaveName; public SoundCue Wave, TargetWave;
        public bool LaunchOnUseSkill; public DataSource Source; public bool ToCheck;
    }

    // ExceptEffects -1 = none.
    [Serializable] public struct PerBlowRule { public int DefaultEffect; public int[] ExceptSkills; public int[] ExceptEffects; public byte[] DamageTypes; }

    // Unit type to effect id for ground skills.
    [Serializable] public struct GroundUnitEffect { public int UnitType; public int EffectId; }

    [Serializable] public struct SkillMessage { public int Cause; public string CauseName, Key; public string[] Texts; public DataSource Source; public bool ToCheck; }

    [Serializable] public struct SkillConstant { public SkillConstantKey Key; public float Number; public Color32 Colour; public DataSource Source; public bool ToCheck; }
}
