namespace Uninarok.World.UI
{
    /// <summary>
    /// O que uma célula ou linha da janela de skills leva no arrasto (SPEC-0020 FR-4, FR-5; PLAN-0020 4.5): um por célula,
    /// reaproveitado a cada arrasto.
    /// </summary>
    public sealed class SkillDragPayload
    {
        public int SkillId;
        public int Level;   // o escolhido, com níveis separados; senão o aprendido
    }

    /// <summary>O que um slot da barra leva no arrasto (PLAN-0020 4.5): um por slot, reaproveitado.</summary>
    public sealed class HotbarSlotPayload
    {
        public int Index;
    }
}
