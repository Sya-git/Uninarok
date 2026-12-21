using System;
using UnityEngine;

namespace Uninarok.Map
{
    /// <summary>Uma camada de nuvens do <c>mapskydata</c> (PLAN-0006 4.15; SPEC-0006 FR-30). Esqueleto da T15.2; a T15.5 fecha os campos.</summary>
    [Serializable]
    public struct MapCloudLayer
    {
        public int num;
        public float cullDist, size, sizeExtra, expandRate;
        public float alphaIncTime, alphaIncTimeExtra, alphaIncSpeed, alphaDecTime, alphaDecTimeExtra, alphaDecSpeed;
        public float height, heightExtra;
        public Color color;
    }

    /// <summary>O céu de um mapa (estrelas, neblina de fundo e nuvens), do <c>mapskydata</c> (SPEC-0006 FR-30). Esqueleto da T15.2.</summary>
    [Serializable]
    public sealed class MapSkyData
    {
        public bool starEffect, backgroundFog;
        public MapCloudLayer[] clouds = new MapCloudLayer[0];
    }
}
