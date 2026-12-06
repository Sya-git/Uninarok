using System;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.World
{
    /// <summary>stub de T2.1, substituído em T2.2. Unidades de skill de chão do mapa (SPEC-0015 FR-11; PLAN-0015 4.2).</summary>
    public sealed class SkillUnits
    {
        public int Count => throw new NotImplementedException();
        public ref readonly SkillUnit this[int i] => throw new NotImplementedException();
        public bool TryGet(uint id, out int index) => throw new NotImplementedException();
        internal int Upsert(in SKILL_UNIT_ENTRY p) => throw new NotImplementedException();
        internal bool Remove(uint id, out SkillUnit removed) => throw new NotImplementedException();
        internal void Clear() => throw new NotImplementedException();
    }
}
