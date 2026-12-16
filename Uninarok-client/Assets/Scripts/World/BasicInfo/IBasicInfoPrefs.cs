namespace Uninarok.World
{
    /// <summary>Escolhas lembradas da janela de informações básicas (SPEC-0025 FR-2, FR-7; PLAN-0025 4.1).</summary>
    public interface IBasicInfoPrefs
    {
        bool Compact { get; set; }
        bool MenuOpen { get; set; }
    }
}
