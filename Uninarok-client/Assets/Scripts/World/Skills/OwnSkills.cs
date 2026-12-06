using System;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>
    /// stub de T2.1, substituído em T2.2. As skills do personagem próprio, da sessão, mantidas entre mapas (SPEC-0015 FR-1, FR-9;
    /// PLAN-0015 4.2). <paramref name="db"/> pode ser nulo: sem catálogo não há aviso por id nem Free Cast.
    /// </summary>
    public sealed class OwnSkills
    {
        internal OwnSkills(SkillDatabase db) { }

        public int Count => throw new NotImplementedException();
        public int Version => throw new NotImplementedException();
        public ref readonly OwnSkill this[int i] => throw new NotImplementedException();
        public bool TryGet(int skillId, out OwnSkill s) => throw new NotImplementedException();
        public uint DelayUntil => throw new NotImplementedException();
        public bool TryGetCooldown(int skillId, out uint until) => throw new NotImplementedException();
        public bool HasFreeCast => throw new NotImplementedException();

        internal void Replace(in SKILL_LIST p) => throw new NotImplementedException();
        internal void Upsert(in OwnSkill s) => throw new NotImplementedException();
        internal void SetLevel(in SKILL_LEVEL_UP p) => throw new NotImplementedException();
        internal void Remove(int skillId) => throw new NotImplementedException();
        internal void SetDelay(uint until) => throw new NotImplementedException();
        internal void SetCooldown(int skillId, uint until) => throw new NotImplementedException();
        internal void Reset() => throw new NotImplementedException();
    }
}
