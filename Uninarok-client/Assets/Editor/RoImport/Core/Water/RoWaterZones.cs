using System;
using Uninarok.Map;

namespace Uninarok.RoImport.Core.Water
{
    /// <summary>
    /// Cubo para plano de água na importação (PLAN-0006 4.11, FR-33): o cubo pertence ao plano da célula da grade onde cai.
    /// Usa a mesma convenção de <see cref="MapWaterZones.IndexOf"/>, que o runtime usa em <c>MapSettings.TryGetWater</c>;
    /// as constantes abaixo são os dois pontos que a comparação em icecastle pode ajustar (quem as mudar muda o runtime junto).
    /// </summary>
    public static class RoWaterZones
    {
        /// <summary>
        /// Origem das linhas: falso = a linha 0 do GND é a linha 0 da grade (a convenção de <see cref="MapWaterZones.IndexOf"/>);
        /// verdadeiro = a grade conta as linhas ao contrário.
        /// </summary>
        public static readonly bool RowsFromOtherEnd = false;

        /// <summary>
        /// Arredondamento do tamanho da célula: falso = divisão inteira <c>col * split / largura</c> (a convenção de
        /// <see cref="MapWaterZones.IndexOf"/>, células que se repartem o resto); verdadeiro = célula de
        /// <c>ceil(largura / split)</c> cubos.
        /// </summary>
        public static readonly bool CellSizeRoundsUp = false;

        /// <summary>O índice do plano do cubo (<paramref name="col"/>, <paramref name="row"/>), <c>zy * splitW + zx</c>.</summary>
        public static int PlaneOf(int col, int row, int width, int height, int splitW, int splitH)
        {
            if (RowsFromOtherEnd) row = height - 1 - row;
            if (!CellSizeRoundsUp) return MapWaterZones.IndexOf(col, row, width, height, splitW, splitH);

            int cellW = (width + splitW - 1) / splitW, cellH = (height + splitH - 1) / splitH;
            int zx = Math.Min(splitW - 1, col / cellW);
            int zy = Math.Min(splitH - 1, row / cellH);
            return zy * splitW + zx;
        }
    }
}
