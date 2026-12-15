namespace Uninarok.World
{
    /// <summary>O que a janela Atributos lembra neste computador (SPEC-0027 FR-11; PLAN-0027 4.9).</summary>
    public interface IStatusPrefs
    {
        bool Collapsed { get; set; }
        bool TalentsExpanded { get; set; }
    }
}
