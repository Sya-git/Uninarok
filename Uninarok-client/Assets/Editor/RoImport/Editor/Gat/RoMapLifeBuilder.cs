using System.Linq;
using UnityEngine;
using Uninarok.Map;
using Uninarok.RoImport.Core.Gnd;
using Uninarok.RoImport.Core.MapLife;
using Uninarok.RoImport.Core.Space;

namespace Uninarok.RoImport.Editor.Gat
{
    /// <summary>
    /// Emissores do <c>effecttool</c> e céu do <c>mapskydata</c> brutos (espaço Ragnarok) para os tipos de dados do mapa
    /// (PLAN-0006 4.15; FR-29, FR-30). Puro e em memória.
    /// Suposição (T15.1): o <c>pos</c> dos emissores está na mesma escala e centragem dos <c>Position</c> dos efeitos do RSW,
    /// então vai por <see cref="RoMapSpace.FromRswRo"/> e <see cref="RoSpace.Point"/>, como os marcadores. Comprimentos
    /// (<c>radius</c>, <c>gravity</c>, <c>size</c>, <c>speed</c>) usam a mesma escala de posição (<see cref="RoUnits.Scale"/>);
    /// direções e ângulos só trocam o sinal de Y; cores de 0 a 255 viram 0 a 1.
    /// </summary>
    static class RoMapLifeBuilder
    {
        public static MapEmitter[] Emitters(RoEmitterInfo[] infos, RoMapSpace space)
        {
            if (infos == null) return new MapEmitter[0];
            return infos.Select(e => new MapEmitter
            {
                position = RoSpace.Point(space.FromRswRo(e.Pos)),
                dir1 = RoSpace.Direction(e.Dir1),
                dir2 = RoSpace.Direction(e.Dir2),
                gravity = RoSpace.Point(e.Gravity),
                radius = Abs(RoSpace.Point(e.Radius)),
                rate = e.Rate,
                life = e.Life,
                size = e.Size * RoUnits.Scale,
                speed = e.Speed * RoUnits.Scale,
                color = Color255(e.Color.x, e.Color.y, e.Color.z, e.Color.w),
                texture = e.Texture,
                srcMode = e.SrcMode,
                destMode = e.DestMode,
                maxCount = e.MaxCount,
                zEnable = e.ZEnable,
                billboardOff = e.BillboardOff,
                eternity = e.Eternity,
                rotateAngle = RoSpace.Direction(e.RotateAngle),
                scale = e.Scale,
            }).ToArray();
        }

        public static MapSkyData Sky(RoSkyEntry entry)
        {
            if (entry == null) return null;
            return new MapSkyData
            {
                starEffect = entry.StarEffect,
                backgroundFog = entry.BackgroundFog,
                clouds = entry.Clouds.Select(c => new MapCloudLayer
                {
                    num = Mathf.RoundToInt(c.Num),
                    cullDist = c.CullDist, size = c.Size, sizeExtra = c.SizeExtra, expandRate = c.ExpandRate,
                    alphaIncTime = c.AlphaIncTime, alphaIncTimeExtra = c.AlphaIncTimeExtra, alphaIncSpeed = c.AlphaIncSpeed,
                    alphaDecTime = c.AlphaDecTime, alphaDecTimeExtra = c.AlphaDecTimeExtra, alphaDecSpeed = c.AlphaDecSpeed,
                    height = c.Height, heightExtra = c.HeightExtra,
                    color = Color255(c.Color.x, c.Color.y, c.Color.z, 255f),
                }).ToArray(),
            };
        }

        /// <summary>A <c>BG_Color</c> de 0 a 255 em cor opaca de 0 a 1.</summary>
        public static Color Background(RoSkyEntry entry) => Color255(entry.BackgroundColor.x, entry.BackgroundColor.y, entry.BackgroundColor.z, 255f);

        static Color Color255(float r, float g, float b, float a) => new Color(r / 255f, g / 255f, b / 255f, a / 255f);

        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
