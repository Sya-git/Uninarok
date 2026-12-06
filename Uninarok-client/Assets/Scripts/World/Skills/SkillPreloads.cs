using System;
using Uninarok.Audio;
using Uninarok.SkillData;

namespace Uninarok.World
{
    // stub de T4.1, substituído em T4.2 (PLAN-0015 4.7). Tudo lança NotImplementedException.
    public sealed class SkillPreloads
    {
        public SkillPreloads(ISoundCentre centre, int capacity = 512) => throw new NotImplementedException();

        public void UseData(SkillDatabase db) => throw new NotImplementedException();
        public void OnMapBegun(OwnSkills own) => throw new NotImplementedException();
        public void OnSkillsChanged(OwnSkills own) => throw new NotImplementedException();
        public void OnCastStart(int skillId) => throw new NotImplementedException();
        public void OnMapEnded() => throw new NotImplementedException();
    }
}
