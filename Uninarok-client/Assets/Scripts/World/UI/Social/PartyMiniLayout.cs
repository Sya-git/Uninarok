using UnityEngine;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-27; PLAN-0031 4.9. O cálculo puro do lugar de cada mini-janela de grupo.
    internal static class PartyMiniLayout
    {
        const float Margin = 4f, Height = 37f, RowStep = 39f, ColumnStep = 153f;

        /// <summary>
        /// O canto superior esquerdo do lugar <paramref name="index"/>. <paramref name="top"/> é a base do bloco de
        /// informações básicas e menus quando ele está sobre a coluna, senão 0; <paramref name="panelHeight"/> é a
        /// altura do painel. Cada coluna leva as janelas que cabem na altura (ao menos uma); o resto vai para a coluna
        /// seguinte, 153 px à direita.
        /// </summary>
        public static Vector2 Slot(int index, float top, float panelHeight)
        {
            float firstY = top + Margin;
            int perColumn = Mathf.Max(1, Mathf.FloorToInt((panelHeight - firstY - Height) / RowStep) + 1);
            int column = index / perColumn;
            int row = index % perColumn;
            return new Vector2(Margin + column * ColumnStep, firstY + row * RowStep);
        }
    }
}
