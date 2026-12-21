using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.RoImport.Core.MapLife
{
    /// <summary>Um efeito do RSW visto pelo "sem duplicar": o ponto do marcador e as texturas das partes do efeito dele.</summary>
    public readonly struct RoEffectSite
    {
        public RoEffectSite(Vector3 position, IReadOnlyList<string> textures) { Position = position; Textures = textures; }
        public Vector3 Position { get; }
        public IReadOnlyList<string> Textures { get; }
    }

    /// <summary>
    /// A regra de "sem duplicar" (PLAN-0006 4.16; FR-29): descarta o emissor do <c>effecttool</c> que tem, a menos de
    /// <see cref="CellRadius"/> célula, um efeito do RSW com a mesma textura. Pura. Esqueleto da T15.2; a T15.7 implementa.
    /// </summary>
    public static class RoEmitterDedupe
    {
        /// <summary>Raio da proximidade, em células (o plano diz 1; ajustado na comparação em prontera).</summary>
        public const float CellRadius = 1f;

        /// <summary>Os emissores que ficam. <paramref name="cellSize"/> é o tamanho da célula na mesma unidade das posições.</summary>
        public static List<RoEmitterInfo> Keep(IReadOnlyList<RoEmitterInfo> emitters, IReadOnlyList<RoEffectSite> sites, float cellSize) =>
            throw new NotImplementedException();
    }
}
