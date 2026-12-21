using System;
using UnityEngine;

namespace Uninarok.MapLife
{
    /// <summary>Volume de clima que segue o foco da câmera (plano §4.18, D31). Esqueleto da T17.2; a lógica vem nas T17.6 e T17.7.</summary>
    public static class MapWeatherVolume
    {
        /// <summary>Caixa sobre o chão (y = <paramref name="groundY"/>) que cobre o frustum da câmera.</summary>
        public static Bounds AreaFor(Camera camera, float groundY = 0f) => throw new NotImplementedException("T17.6");

        /// <summary>Taxa de emissão proporcional à área da caixa no chão (x vezes z).</summary>
        public static float RateFor(Bounds area, float ratePerSquareUnit) => throw new NotImplementedException("T17.6");

        /// <summary>Liga a neblina linear do <c>RenderSettings</c> com a cor e as distâncias da configuração; guarda a do mapa.</summary>
        public static void ApplyFog(MapWeatherSettings settings) => throw new NotImplementedException("T17.7");

        /// <summary>Restaura a neblina que o mapa tinha antes de <see cref="ApplyFog"/>.</summary>
        public static void RestoreFog() => throw new NotImplementedException("T17.7");
    }
}
