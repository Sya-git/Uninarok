using UnityEngine;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-27; PLAN-0031 4.9. O cálculo puro do lugar de cada mini-janela de grupo.
    internal static class PartyMiniLayout
    {
        /// <summary>
        /// O canto superior esquerdo do lugar <paramref name="index"/>. <paramref name="top"/> é a base do bloco de
        /// informações básicas e menus quando ele está sobre a coluna, senão 0; <paramref name="panelHeight"/> é a
        /// altura do painel. Esqueleto: a implementação vem na T15.2.
        /// </summary>
        public static Vector2 Slot(int index, float top, float panelHeight)
        {
            return default;
        }
    }
}
