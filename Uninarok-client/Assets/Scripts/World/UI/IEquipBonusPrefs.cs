namespace Uninarok.World.UI
{
    // SPEC-0027 FR-13; PLAN-0027 4.7. Tamanho lembrado da janela Bônus de Equip. 0: sem valor lembrado (vale o tamanho do fundo).
    public interface IEquipBonusPrefs
    {
        int Width { get; set; }
        int Height { get; set; }
    }
}
