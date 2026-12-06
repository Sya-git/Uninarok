using System;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.SkillData;

namespace Uninarok.World
{
    // stub de T4.1, substituído em T4.3/T4.4 (PLAN-0015 4.4). Tudo lança NotImplementedException.

    /// <summary>Um rótulo sobre uma unidade (PLAN-0015 4.4); stub sem campos, T4.3 os define.</summary>
    public readonly struct OverheadLabel { }

    public sealed class SkillTimeline
    {
        public SkillTimeline(SkillSettings settings, int slots, int pending = 2048) => throw new NotImplementedException();

        public void Use(WorldModel model, SkillUnits units, SkillCasts casts, CombatTimeline combat) => throw new NotImplementedException();
        public void UseData(SkillDatabase db, IJobRows jobs) => throw new NotImplementedException();

        public SkillMoments Moments => throw new NotImplementedException();

        public event SkillEventHandler Event
        {
            add => throw new NotImplementedException();
            remove => throw new NotImplementedException();
        }

        public ReadOnlySpan<OverheadLabel> Labels => throw new NotImplementedException();

        internal void OnCast(in SKILL_CAST p, uint now) => throw new NotImplementedException();
        internal void OnCancel(uint id, uint now) => throw new NotImplementedException();
        internal void OnDamage(in SKILL_DAMAGE p, uint now) => throw new NotImplementedException();
        internal void OnNoDamage(in SKILL_NO_DAMAGE p, uint now) => throw new NotImplementedException();
        internal void OnGround(in SKILL_GROUND p, uint now) => throw new NotImplementedException();
        internal void OnUnit(int index, bool appeared, in SkillUnit u, uint now) => throw new NotImplementedException();
        internal void OnRefused(in SKILL_REFUSED p, uint now) => throw new NotImplementedException();
        internal bool OnPositionJump(uint id, int x, int y, uint now) => throw new NotImplementedException();

        public void Advance(uint now) => throw new NotImplementedException();
        public void Clear() => throw new NotImplementedException();
    }
}
