using System;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>One row of <c>SKILL_EFFECT_INFO_LIST</c> (PLAN-0014 4.3). Effect ids are kept as the <c>EF_*</c> names written in the file; the builder resolves them through <c>EffectIds</c>.</summary>
    public sealed class RoSkillEffectInfo
    {
        public int SkillId;

        /// <summary>The SKID constant of <see cref="SkillId"/> ("" when skillid.lub does not name it).</summary>
        public string IdName = "";

        /// <summary>The ACTOR_STATE name of beginMotionType (e.g. "ST_ATTACK2"); null when absent.</summary>
        public string BeginMotionType;

        /// <summary>waveFileName as written, normalized to NFC; null when absent.</summary>
        public string WaveFileName;

        /// <summary>targetWaveFileName as written, normalized to NFC; null when absent.</summary>
        public string TargetWaveFileName;

        /// <summary>targetEffectID.</summary>
        public string[] Target = Array.Empty<string>();

        /// <summary>onTarget = true.</summary>
        public bool OnTarget;

        /// <summary>effectID (the caster's effects).</summary>
        public string[] Caster = Array.Empty<string>();

        /// <summary>toTargetEffectID.</summary>
        public string[] ToTarget = Array.Empty<string>();

        /// <summary>groundEffectID.</summary>
        public string[] Ground = Array.Empty<string>();

        /// <summary>beginEffectID.</summary>
        public string[] Begin = Array.Empty<string>();

        /// <summary>LaunchZC_USE_SKILL = true.</summary>
        public bool LaunchZcUseSkill;
    }
}
