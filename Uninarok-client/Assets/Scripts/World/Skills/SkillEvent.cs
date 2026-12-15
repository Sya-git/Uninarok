using Uninarok.SkillData;

namespace Uninarok.World
{
    // Os eventos da linha do tempo de skills (PLAN-0015 4.4). Só dados; o SkillTimeline os cria.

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
        /// <summary>Em <c>Refused</c>: o tipo que o servidor manda junto (na skill 1, qual recusa; SPEC-0022 FR-15).</summary>
        public readonly int BType;
        public readonly SkillAction MotionUsed;

        internal SkillEvent(SkillEventKind kind, uint at, uint casterId = 0, uint targetId = 0, uint unitId = 0, int skillId = 0, int level = 0,
                            int castMs = 0, int element = 0, int motionMs = 0, int damage = 0, int unitType = 0, int effectRowSkill = 0,
                            short x = 0, short y = 0, short hits = 0, short hitIndex = 0, byte cause = 0, SkillAction motionUsed = SkillAction.None,
                            int btype = 0)
        {
            Kind = kind; At = at; CasterId = casterId; TargetId = targetId; UnitId = unitId; SkillId = skillId; Level = level;
            CastMs = castMs; Element = element; MotionMs = motionMs; Damage = damage; UnitType = unitType; EffectRowSkill = effectRowSkill;
            X = x; Y = y; Hits = hits; HitIndex = hitIndex; Cause = cause; MotionUsed = motionUsed; BType = btype;
        }
    }

    public delegate void SkillEventHandler(in SkillEvent e);
}
