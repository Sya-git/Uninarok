using Uninarok.SkillData;

namespace Uninarok.World
{
    // stub de T4.1, substituído em T4.4 (PLAN-0015 4.4). Só os tipos, para os testes compilarem.

    /// <summary>O que aconteceu, para os ganchos de evento (SPEC-0015 FR-13).</summary>
    public enum SkillEventKind : byte { CastStart, CastEnd, CastCancel, Used, Hit, GroundUsed, UnitAppeared, UnitRemoved, Refused }

    /// <summary>Um evento de skill, com os ids do servidor (SPEC-0015 FR-13).</summary>
    public readonly struct SkillEvent
    {
        public readonly SkillEventKind Kind;
        public readonly uint At, CasterId, TargetId, UnitId;
        public readonly int SkillId, Level, CastMs, Element, MotionMs, Damage, UnitType, EffectRowSkill;
        public readonly short X, Y, Hits, HitIndex;
        public readonly byte Cause;
        public readonly SkillAction MotionUsed;
    }

    public delegate void SkillEventHandler(in SkillEvent e);
}
