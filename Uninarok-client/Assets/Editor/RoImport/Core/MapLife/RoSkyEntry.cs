using UnityEngine;

namespace Uninarok.RoImport.Core.MapLife
{
    /// <summary>Uma camada de <c>Cloud_Effect</c> do <c>mapskydata</c>, bruta (PLAN-0006 4.15; FR-30). Esqueleto da T15.2.</summary>
    public readonly struct RoSkyCloud
    {
        public RoSkyCloud(float num, float cullDist, float size, float sizeExtra, float expandRate, float alphaIncTime,
                          float alphaIncTimeExtra, float alphaIncSpeed, float alphaDecTime, float alphaDecTimeExtra,
                          float alphaDecSpeed, float height, float heightExtra, Vector3 color)
        {
            Num = num; CullDist = cullDist; Size = size; SizeExtra = sizeExtra; ExpandRate = expandRate;
            AlphaIncTime = alphaIncTime; AlphaIncTimeExtra = alphaIncTimeExtra; AlphaIncSpeed = alphaIncSpeed;
            AlphaDecTime = alphaDecTime; AlphaDecTimeExtra = alphaDecTimeExtra; AlphaDecSpeed = alphaDecSpeed;
            Height = height; HeightExtra = heightExtra; Color = color;
        }

        public float Num { get; }
        public float CullDist { get; }
        public float Size { get; }
        public float SizeExtra { get; }
        public float ExpandRate { get; }
        public float AlphaIncTime { get; }
        public float AlphaIncTimeExtra { get; }
        public float AlphaIncSpeed { get; }
        public float AlphaDecTime { get; }
        public float AlphaDecTimeExtra { get; }
        public float AlphaDecSpeed { get; }
        public float Height { get; }
        public float HeightExtra { get; }
        /// <summary>r, g, b de 0 a 255.</summary>
        public Vector3 Color { get; }
    }

    /// <summary>
    /// A entrada de um mapa no <c>MapSkyData</c> (PLAN-0006 4.15; FR-30, FR-34). Esqueleto da T15.2.
    /// <c>Old_Cloud_Effect</c> (54 das 80 entradas, nunca junto de <c>Cloud_Effect</c>) é ignorado de propósito: o plano não o usa.
    /// </summary>
    public sealed class RoSkyEntry
    {
        public RoSkyEntry(bool hasBackgroundColor, Vector3 backgroundColor, bool starEffect, bool backgroundFog, RoSkyCloud[] clouds)
        {
            HasBackgroundColor = hasBackgroundColor; BackgroundColor = backgroundColor; StarEffect = starEffect;
            BackgroundFog = backgroundFog; Clouds = clouds ?? new RoSkyCloud[0];
        }

        public bool HasBackgroundColor { get; }
        /// <summary><c>BG_Color</c>, r, g, b de 0 a 255 (só vale com <see cref="HasBackgroundColor"/>).</summary>
        public Vector3 BackgroundColor { get; }
        public bool StarEffect { get; }
        /// <summary><c>BG_Fog</c>.</summary>
        public bool BackgroundFog { get; }
        public RoSkyCloud[] Clouds { get; }
    }
}
