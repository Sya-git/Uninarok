using System;
using Uninarok.Map;
using Uninarok.Sprites;

namespace Uninarok.World.View
{
    /// <summary>
    /// Esqueleto da T13.2 (PLAN-0006 4.13, FR-15): o nível da água na célula de uma unidade (a sua parte submersa é tingida
    /// pelo <c>RoSprite.shader</c>). A lógica entra na T13.4.
    /// </summary>
    public static class UnitWaterTint
    {
        /// <summary>
        /// Chamado quando a unidade muda de célula: escreve o <c>_WaterLevel</c> dos renderers de <paramref name="actor"/>
        /// com o plano de <paramref name="map"/> em (<paramref name="col"/>, <paramref name="row"/>), ou o padrão (sem água)
        /// quando a célula não tem plano. Sem alocação (um <c>MaterialPropertyBlock</c> reutilizado).
        /// </summary>
        public static void Update(SpriteActor actor, MapSettings map, int col, int row) =>
            throw new NotImplementedException("T13.4");
    }
}
