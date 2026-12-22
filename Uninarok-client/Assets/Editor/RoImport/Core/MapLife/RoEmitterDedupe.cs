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
    /// <see cref="CellRadius"/> célula, um efeito do RSW com a mesma textura. Pura.
    /// </summary>
    public static class RoEmitterDedupe
    {
        /// <summary>Raio da proximidade, em células (o plano diz 1; ajustado na comparação em prontera).</summary>
        public const float CellRadius = 1f;

        /// <summary>Prefixo de pasta que o <c>effecttool</c> põe nas texturas e o RSW não.</summary>
        const string EffectFolderPrefix = @"effect\";

        /// <summary>Os emissores que ficam, na ordem de entrada. <paramref name="cellSize"/> é o tamanho da célula na mesma unidade das posições.</summary>
        public static List<RoEmitterInfo> Keep(IReadOnlyList<RoEmitterInfo> emitters, IReadOnlyList<RoEffectSite> sites, float cellSize)
        {
            var kept = new List<RoEmitterInfo>(emitters.Count);
            float radius = CellRadius * cellSize;
            for (int i = 0; i < emitters.Count; i++)
                if (!IsDuplicate(emitters[i], sites, radius)) kept.Add(emitters[i]);
            return kept;
        }

        static bool IsDuplicate(in RoEmitterInfo emitter, IReadOnlyList<RoEffectSite> sites, float radius)
        {
            string texture = Normalize(emitter.Texture);
            for (int i = 0; i < sites.Count; i++)
            {
                if (Vector3.Distance(emitter.Pos, sites[i].Position) > radius) continue;
                var textures = sites[i].Textures;
                for (int t = 0; textures != null && t < textures.Count; t++)
                    if (Normalize(textures[t]) == texture) return true;
            }
            return false;
        }

        static string Normalize(string texture)
        {
            string s = (texture ?? string.Empty).Replace('/', '\\').ToLowerInvariant();
            return s.StartsWith(EffectFolderPrefix, StringComparison.Ordinal) ? s.Substring(EffectFolderPrefix.Length) : s;
        }
    }
}
