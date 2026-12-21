using UnityEngine;
using Uninarok.Map;
using Uninarok.Sprites;
using Uninarok.Units;

namespace Uninarok.World.View
{
    /// <summary>
    /// O nível da água na célula de uma unidade (SPEC-0006 FR-15, PLAN-0006 4.13): a parte submersa do sprite é tingida pelo
    /// <c>RoSprite.shader</c> abaixo de <c>_WaterLevel</c>. A linha da água é o nível do plano da célula, sem a onda (D28).
    /// O <c>SpriteActor</c> guarda o nível e o escreve por um <c>MaterialPropertyBlock</c> reutilizado, só quando ele muda.
    /// </summary>
    public static class UnitWaterTint
    {
        /// <summary>
        /// Chamado quando a unidade muda de célula: escreve o <c>_WaterLevel</c> dos renderers de <paramref name="actor"/>
        /// com o plano de <paramref name="map"/> no cubo (<paramref name="col"/>, <paramref name="row"/>), ou o padrão (sem água)
        /// quando a célula não tem plano. Sem alocação.
        /// </summary>
        public static void Update(SpriteActor actor, MapSettings map, int col, int row)
        {
            if (actor == null) return;
            if (map != null && map.TryGetWater(col, row, out var zone))
                actor.SetWater(zone.Level, SpriteWater.UnitTint, SpriteWater.UnitTintStrength);
            else
                actor.ClearWater();
        }

        /// <summary>
        /// O mesmo para todas as partes de uma unidade, a partir da célula do mapa (GAT): a água é por cubo do GND, e o
        /// cubo tem duas células por lado. Fora do mapa ou sem dados do RSW: sem água.
        /// </summary>
        public static void Update(UnitView view, MapData map, int cellX, int cellZ)
        {
            if (view == null) return;
            if (map != null && map.HasSettings && map.InBounds(cellX, cellZ))
            {
                var settings = map.Settings;
                int col = cellX * settings.WidthCubes / map.CellsX;
                int row = cellZ * settings.HeightCubes / map.CellsZ;
                if (settings.TryGetWater(col, row, out var zone))
                {
                    view.SetWater(zone.Level, SpriteWater.UnitTint, SpriteWater.UnitTintStrength);
                    return;
                }
            }
            view.ClearWater();
        }
    }
}
