namespace Uninarok.World
{
    /// <summary>Por que as barras estão visíveis ou não: mostradas, escondidas pelo ciclo do F12 ou fechadas pelo X (PLAN-0020 4.3).</summary>
    public enum HotbarHidden : byte { Shown, CycledOff, ClosedByX }

    /// <summary>
    /// Onde a versão e a visibilidade das barras são lembradas (SPEC-0020 FR-7, FR-8, FR-9; PLAN-0020 4.3). O modelo não conhece
    /// <c>PlayerPrefs</c>: quem liga a barra entrega a implementação.
    /// </summary>
    public interface IHotbarPrefs
    {
        /// <summary>Versão: 0 ou 1; padrão 0.</summary>
        int Tab { get; set; }

        /// <summary>Barras visíveis quando mostradas: 1 a 4; padrão 1.</summary>
        int Rows { get; set; }

        HotbarHidden Hidden { get; set; }
    }
}
