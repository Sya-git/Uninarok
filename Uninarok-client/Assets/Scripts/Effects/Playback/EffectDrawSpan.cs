using System;
using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Onde um procedural declara, no bind, os lotes que vai desenhar (SPEC-0012 FR-13, plano 4.14). Um lote é uma submalha
    /// com um material (textura, blend, facing, ZTest, fila).
    /// </summary>
    public ref struct EffectLayoutBuilder
    {
        /// <param name="texture">Índice em <c>asset.Textures</c>.</param>
        public int Batch(int texture, byte src, byte dst, EffectFacing facing, int quads, bool overlay = false, int zIndex = 0)
            => throw new NotImplementedException();

        /// <param name="frames">Quadros de sprite simultâneos; resolve o sprite e reserva camadas × páginas.</param>
        public int SpriteBatch(string spriteName, byte src, byte dst, int frames)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// O que um procedural escreve a cada tick (plano 4.14): posições em mundo, convertidas ao espaço do objeto da instância.
    /// </summary>
    public ref struct EffectDrawSpan
    {
        /// <param name="size">Em unidades.</param>
        /// <param name="ray">O quad parte do pivô para cima.</param>
        public void Billboard(int batch, in Vector3 pivot, Vector2 size, float angleDegrees, in Color color, bool ray = false)
            => throw new NotImplementedException();

        /// <summary>Quatro cantos de mundo com uv e cor (faixas, anéis, flechas cruzadas).</summary>
        public void WorldQuad(int batch, in EffectWorldQuad quad)
            => throw new NotImplementedException();

        public void Sprite(int batch, int action, int frame, in Vector3 pivot, float scale, float angleDegrees, in Color tint)
            => throw new NotImplementedException();
    }

    public struct EffectWorldQuad
    {
        public Vector3 P0, P1, P2, P3;
        public Vector2 Uv0, Uv1, Uv2, Uv3;
        public Color Color;
    }
}
