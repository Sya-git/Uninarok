using System;
using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Onde um procedural declara, no bind, os lotes que vai desenhar (SPEC-0012 FR-13, plano 4.14). Um lote é uma submalha
    /// com um material (textura, blend, facing, ZTest, fila). Quem cria chama <see cref="EffectMeshWriter.BeginLayout"/>
    /// antes e <see cref="EffectMeshWriter.EndLayout"/> depois; lote inválido ou soma acima do limite faz este retornar false.
    /// </summary>
    public ref struct EffectLayoutBuilder
    {
        readonly EffectMeshWriter writer;
        readonly EffectMaterials materials;
        readonly EffectAsset asset;

        internal EffectLayoutBuilder(EffectMeshWriter writer, EffectMaterials materials, EffectAsset asset)
        {
            this.writer = writer;
            this.materials = materials;
            this.asset = asset;
            UnknownBlend = false;
        }

        /// <summary>Algum lote pediu um par de blend desconhecido (quem cria avisa uma vez por asset).</summary>
        internal bool UnknownBlend { get; private set; }

        /// <param name="texture">Índice em <c>asset.Textures</c>.</param>
        /// <returns>O índice do lote; -1 se inválido ou acima do limite de vértices.</returns>
        public int Batch(int texture, byte src, byte dst, EffectFacing facing, int quads, bool overlay = false, int zIndex = 0)
            => Batch(texture, src, dst, facing, quads, overlay, zIndex, false, false);

        /// <summary>Como a pública, com as opções que só as linhas por dados usam (FR-12): fila antes das unidades e textura
        /// repetida em u.</summary>
        internal int Batch(int texture, byte src, byte dst, EffectFacing facing, int quads, bool overlay, int zIndex,
            bool renderBeforeEntities, bool repeatWrap)
        {
            var textures = asset.Textures;
            Texture2D tex = textures != null && (uint)texture < (uint)textures.Length ? textures[texture] : null;
            float floor = asset.Authored != null ? asset.Authored.AlphaFloor : 0f;
            var material = materials.Get(tex, src, dst, facing, repeatWrap, floor, out bool known, overlay, zIndex, renderBeforeEntities);
            if (!known) UnknownBlend = true;
            return writer.AddQuads(quads, material);
        }

        /// <param name="frames">Quadros de sprite simultâneos; resolve o sprite e reserva camadas × páginas.</param>
        public int SpriteBatch(string spriteName, byte src, byte dst, int frames)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// O que um procedural escreve a cada tick (plano 4.14): posições em mundo, convertidas ao espaço do objeto da instância.
    /// Cada chamada ocupa o próximo quad do lote; o que passar da capacidade não é desenhado. Quem cria chama
    /// <see cref="End"/> depois (oculta os quads não escritos) e então <see cref="EffectMeshWriter.Upload"/>. Sem alocação.
    /// </summary>
    public ref struct EffectDrawSpan
    {
        readonly EffectMeshWriter writer;
        readonly Matrix4x4 worldToObject;

        internal EffectDrawSpan(EffectMeshWriter writer, in Matrix4x4 worldToObject)
        {
            this.writer = writer;
            this.worldToObject = worldToObject;
            writer.BeginBatches();
        }

        /// <summary>Quad voltado para a câmera em torno de <paramref name="pivot"/>; para lotes <see cref="EffectFacing.Camera"/>.</summary>
        /// <param name="size">Em unidades.</param>
        /// <param name="angleDegrees">Giro em torno do pivô, anti-horário na tela.</param>
        /// <param name="ray">O quad parte do pivô para cima.</param>
        public void Billboard(int batch, in Vector3 pivot, Vector2 size, float angleDegrees, in Color color, bool ray = false)
        {
            if (!writer.TryNextQuad(batch, out int quad)) return;
            float half = size.x * 0.5f;
            float bottom = ray ? 0f : -size.y * 0.5f, top = bottom + size.y;
            float rad = angleDegrees * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            writer.WriteQuad(batch, quad,
                Rotate(-half, top, cos, sin), Rotate(half, top, cos, sin), Rotate(half, bottom, cos, sin), Rotate(-half, bottom, cos, sin),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f), color,
                worldToObject.MultiplyPoint3x4(pivot));
        }

        /// <summary>Quatro cantos de mundo com uv e cor (faixas, anéis, flechas cruzadas), em ordem de perímetro; para lotes
        /// <see cref="EffectFacing.Ground"/> (desenhados no espaço do objeto).</summary>
        public void WorldQuad(int batch, in EffectWorldQuad quad)
        {
            if (!writer.TryNextQuad(batch, out int index)) return;
            writer.WriteQuad(batch, index,
                worldToObject.MultiplyPoint3x4(quad.P0), worldToObject.MultiplyPoint3x4(quad.P1),
                worldToObject.MultiplyPoint3x4(quad.P2), worldToObject.MultiplyPoint3x4(quad.P3),
                quad.Uv0, quad.Uv1, quad.Uv2, quad.Uv3, quad.Color);
        }

        public void Sprite(int batch, int action, int frame, in Vector3 pivot, float scale, float angleDegrees, in Color tint)
            => throw new NotImplementedException();

        /// <summary>Fecha o frame: oculta os quads que o procedural não escreveu.</summary>
        internal void End() => writer.HideUnwritten();

        static Vector3 Rotate(float x, float y, float cos, float sin) => new Vector3(x * cos - y * sin, x * sin + y * cos, 0f);
    }

    public struct EffectWorldQuad
    {
        public Vector3 P0, P1, P2, P3;
        public Vector2 Uv0, Uv1, Uv2, Uv3;
        public Color Color;
    }
}
