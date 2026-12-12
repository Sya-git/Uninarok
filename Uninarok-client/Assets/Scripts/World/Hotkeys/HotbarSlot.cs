namespace Uninarok.World
{
    /// <summary>O que um slot da barra mostra (PLAN-0020 4.4).</summary>
    public enum HotbarSlotLook : byte { Empty, Ready, NotLearned }

    /// <summary>O estado calculado de um slot da versão atual, para a vista (SPEC-0020 FR-3, FR-12; PLAN-0020 4.3, 4.4).</summary>
    public struct HotbarSlot
    {
        public int SkillId;
        public int Level;
        public HotbarSlotLook Look;
        public bool GlobalDelay;   // delay global corre (FR-3)
        public bool Cooldown;      // cooldown desta skill corre (FR-3)
        public int Sp;             // SP do nível do slot, para o tooltip (FR-12); -1 = desconhecido
    }
}
