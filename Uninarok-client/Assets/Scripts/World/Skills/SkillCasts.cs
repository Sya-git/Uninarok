using System;

namespace Uninarok.World
{
    /// <summary>stub de T2.1, substituído em T2.2/T4.3. Os casts em andamento por slot do modelo (PLAN-0015 4.2).</summary>
    public sealed class SkillCasts
    {
        public ref readonly SkillCast Of(int slot) => throw new NotImplementedException();
        public bool OwnCasting(uint now) => throw new NotImplementedException();
        internal void Begin(int slot, in SkillCast c) => throw new NotImplementedException();
        internal void End(int slot) => throw new NotImplementedException();
        internal void Clear() => throw new NotImplementedException();
    }
}
