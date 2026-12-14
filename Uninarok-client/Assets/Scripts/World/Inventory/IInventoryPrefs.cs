namespace Uninarok.World
{
    /// <summary>O que a janela de inventário lembra neste computador (SPEC-0026 FR-12, FR-14; PLAN-0026 4.4).</summary>
    public interface IInventoryPrefs
    {
        int Tab { get; set; }
        int Columns { get; set; }
        int Rows { get; set; }
        bool Collapsed { get; set; }
        bool DropLocked { get; set; }
    }
}
