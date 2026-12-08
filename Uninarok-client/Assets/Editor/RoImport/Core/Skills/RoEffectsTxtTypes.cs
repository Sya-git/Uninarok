namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>Papel de uma linha de relação skill → efeito do effects.txt (SPEC-0014 FR-5, PLAN-0014 4.8).</summary>
    public enum RoEffectsTxtRole : byte
    {
        Hit,
        Caster,
        Cast,
        StruckCaster,
        StruckTarget,
        UsedCaster,
        UsedTarget,
        GroundCell,
        GroundCaster,
        Skill,
    }

    /// <summary>Uma linha <c>str</c>.</summary>
    public sealed class RoEffectsTxtStr
    {
        public int EffectId, Line;
        /// <summary><see cref="TextureFolder"/> fica vazio quando a linha traz <c>-</c>.</summary>
        public string File, TextureFolder;
        public bool Attached, Once, Hold;
        /// <summary><see cref="RandomTo"/> 0 = sem sorteio.</summary>
        public int RandomFrom, RandomTo;
    }

    /// <summary>Uma linha <c>wav</c>.</summary>
    public sealed class RoEffectsTxtWav
    {
        public int EffectId, Line, DelayMs;
        public string File;
        /// <summary>A coluna <c>listener</c>, não suportada: só a listagem a usa.</summary>
        internal bool Listener;
        /// <summary><see cref="RandomTo"/> 0 = sem sorteio.</summary>
        public int RandomFrom, RandomTo;
    }

    /// <summary>Uma relação skill → efeito.</summary>
    public sealed class RoEffectsTxtRelation
    {
        public RoEffectsTxtRole Role;
        /// <summary><see cref="EffectId"/> -1 = nenhum.</summary>
        public int SkillId, EffectId, Line;
        /// <summary>Só no papel <see cref="RoEffectsTxtRole.Skill"/>.</summary>
        public string SkillWhen;
    }

    /// <summary>Uma linha <c>unit</c>: tipo de unidade de chão → efeito.</summary>
    public sealed class RoEffectsTxtUnit
    {
        public int UnitType, EffectId, Line;
        public bool Once;
    }
}
