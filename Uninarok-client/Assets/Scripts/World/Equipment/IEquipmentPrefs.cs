namespace Uninarok.World
{
    /// <summary>O que a janela Equipamentos lembra neste computador (SPEC-0027 FR-11; PLAN-0027 4.4).</summary>
    public interface IEquipmentPrefs
    {
        int Tab { get; set; }
        bool Collapsed { get; set; }
    }
}
