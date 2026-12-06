using Uninarok.SkillData;

namespace Uninarok.World
{
    // Tipos do modelo de skills (PLAN-0015 4.2). Só dados; as regras vivem em SkillRules.

    /// <summary>O tipo de alvo de uma skill, derivado de <c>inf</c> (PLAN-0015 D10).</summary>
    public enum SkillTarget : byte { Passive, Self, Unit, Ground }

    /// <summary>Uma skill do personagem próprio, como o servidor a deu (SPEC-0015 FR-1).</summary>
    public readonly struct OwnSkill
    {
        public readonly int Id, Level, Sp, Range, Inf;
        public readonly bool Upgradable;

        internal OwnSkill(int id, int level, int sp, int range, int inf, bool upgradable)
        {
            Id = id; Level = level; Sp = sp; Range = range; Inf = inf; Upgradable = upgradable;
        }

        public SkillTarget Target => SkillRules.TargetOf(Inf);
        public bool IsSupport => SkillRules.IsSupport(Inf);
    }

    /// <summary>Um cast em andamento (PLAN-0015 4.2).</summary>
    public struct SkillCast
    {
        public uint CasterId, TargetId;
        public int SkillId, Level, Element, CastMs;
        public short X, Y;
        public uint Starts, Ends;
        public int Generation;
        public bool Active;
    }

    /// <summary>Uma unidade de skill de chão, entidade do modelo fora de <c>Entity</c> (PLAN-0015 D13).</summary>
    public struct SkillUnit
    {
        public uint Id, CreatorId;
        public int UnitType, Radius, Level;
        public short X, Y;
        public bool Visible;
        /// <summary>Cresce a cada atualização da unidade, para a vista saber que mudou.</summary>
        public int Version;
    }
}
