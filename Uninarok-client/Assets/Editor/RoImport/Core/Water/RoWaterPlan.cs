using System;
using Uninarok.Map;

namespace Uninarok.RoImport.Core.Water
{
    /// <summary>
    /// A fonte da água do mapa depois das regras (PLAN-0006 4.11, D26): a grade de divisão e os planos em unidades Unity.
    /// RSW anterior à 2.6: um plano do RSW (divisão 1 por 1). Sem água: <see cref="Zones"/> vazio.
    /// </summary>
    public sealed class RoWaterPlan
    {
        public int SplitWidth = 1, SplitHeight = 1;
        public MapWaterZone[] Zones = Array.Empty<MapWaterZone>();

        public bool IsEmpty => Zones.Length == 0;
    }
}
