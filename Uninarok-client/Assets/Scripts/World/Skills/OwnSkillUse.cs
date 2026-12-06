using System;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.World
{
    public enum SkillUseState : byte { Idle, Armed, Approaching, Requested }
    public enum SkillUseResult : byte { Sent, Armed, Approaching, NotInGame, Dead, Sitting, Casting, Delay, NotLearned, LevelTooHigh, Passive, NotAllowedTarget, NoPath, NoData }

    /// <summary>stub de T2.1, substituído em T3.1. O uso de skills do personagem próprio (SPEC-0015 FR-2, FR-7, FR-9; PLAN-0015 4.3).</summary>
    public sealed class OwnSkillUse
    {
        public SkillUseState State => throw new NotImplementedException();
        public int ArmedSkill => throw new NotImplementedException();
        public int ArmedLevel => throw new NotImplementedException();
        public SkillTarget ArmedTarget => throw new NotImplementedException();

        /// <summary>Nível 0: o aprendido.</summary>
        public SkillUseResult Choose(int skillId, int level = 0) => throw new NotImplementedException();
        public SkillUseResult UseOnUnit(uint id, bool shift) => throw new NotImplementedException();
        public SkillUseResult UseOnCell(int x, int y) => throw new NotImplementedException();
        public void Cancel() => throw new NotImplementedException();
        public bool WalkLocked(uint now) => throw new NotImplementedException();
        public void Tick(uint now) => throw new NotImplementedException();

        internal void OnCast(in SKILL_CAST p, uint now) => throw new NotImplementedException();
        internal void OnUse(uint casterId, int skillId, uint now) => throw new NotImplementedException();
        internal void OnRefused(in SKILL_REFUSED p, uint now) => throw new NotImplementedException();
    }
}
