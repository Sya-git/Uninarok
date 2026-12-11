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
        readonly EffectSpriteAnimations sprites;

        internal EffectLayoutBuilder(EffectMeshWriter writer, EffectMaterials materials, EffectAsset asset,
            EffectSpriteAnimations sprites = null)
        {
            this.writer = writer;
            this.materials = materials;
            this.asset = asset;
            this.sprites = sprites;
            UnknownBlend = false;
        }

        /// <summary>Algum lote pediu um par de blend desconhecido (quem cria avisa uma vez por asset).</summary>
        internal bool UnknownBlend { get; private set; }

        /// <summary>Segundos de um tick dos procedurais, para o <c>Layout</c> dar a duração (D53).</summary>
        internal float ProcedureTickSeconds => materials.ProcedureTickSeconds;

        /// <summary>O sprite é encontrado e tem a ação de número <paramref name="action"/> no ACT, com quadros.</summary>
        internal bool HasSpriteAction(string spriteName, int action)
            => sprites != null && sprites.TryGet(spriteName, out var animation, out _)
               && sprites.QuadsOf(animation).TryGetAction(action, out _);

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
        /// <returns>O índice do lote (uma submalha por página de atlas, a partir dele); -1 se o sprite não é encontrado ou
        /// passa do limite de vértices.</returns>
        public int SpriteBatch(string spriteName, byte src, byte dst, int frames)
            => SpriteBatch(spriteName, src, dst, frames, false, 0, false);

        /// <summary>Como a pública, com o ZTest e a fila das linhas por dados (FR-12).</summary>
        internal int SpriteBatch(string spriteName, byte src, byte dst, int frames, bool overlay, int zIndex,
            bool renderBeforeEntities)
        {
            if (sprites == null || !sprites.TryGet(spriteName, out var animation, out _)) return writer.FailLayout();
            var quads = sprites.QuadsOf(animation);
            if (quads.Pages.Length == 0) return writer.FailLayout();

            int capacity = (int)Math.Min((long)frames * quads.MaxLayers, int.MaxValue);
            int first = -1;
            for (int page = 0; page < quads.Pages.Length; page++)
            {
                var material = materials.Get(quads.Pages[page], src, dst, EffectFacing.Camera, false, 0f, out bool known,
                    overlay, zIndex, renderBeforeEntities);
                if (!known) UnknownBlend = true;
                int batch = writer.AddQuads(capacity, material, quads);
                if (batch < 0) return -1;
                if (page == 0) first = batch;
            }
            return first;
        }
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
        Vector3 min, max;                   // do que foi escrito no frame, no espaço do objeto
        bool any;

        internal EffectDrawSpan(EffectMeshWriter writer, in Matrix4x4 worldToObject)
        {
            this.writer = writer;
            this.worldToObject = worldToObject;
            min = max = default;
            any = false;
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
            Vector3 center = worldToObject.MultiplyPoint3x4(pivot);
            writer.WriteQuad(batch, quad,
                Rotate(-half, top, cos, sin), Rotate(half, top, cos, sin), Rotate(half, bottom, cos, sin), Rotate(-half, bottom, cos, sin),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f), color,
                center);
            Encapsulate(center, Mathf.Abs(size.x) + Mathf.Abs(size.y));
        }

        /// <summary>Quatro cantos de mundo com uv e cor (faixas, anéis, flechas cruzadas), em ordem de perímetro; para lotes
        /// <see cref="EffectFacing.Ground"/> (desenhados no espaço do objeto).</summary>
        public void WorldQuad(int batch, in EffectWorldQuad quad)
        {
            if (!writer.TryNextQuad(batch, out int index)) return;
            Vector3 p0 = worldToObject.MultiplyPoint3x4(quad.P0), p1 = worldToObject.MultiplyPoint3x4(quad.P1);
            Vector3 p2 = worldToObject.MultiplyPoint3x4(quad.P2), p3 = worldToObject.MultiplyPoint3x4(quad.P3);
            writer.WriteQuad(batch, index, p0, p1, p2, p3, quad.Uv0, quad.Uv1, quad.Uv2, quad.Uv3, quad.Color);
            Encapsulate(p0, 0f);
            Encapsulate(p1, 0f);
            Encapsulate(p2, 0f);
            Encapsulate(p3, 0f);
        }

        /// <summary>As camadas de um quadro de sprite como billboards em torno de <paramref name="pivot"/>; para lotes de
        /// <see cref="EffectLayoutBuilder.SpriteBatch(string, byte, byte, int)"/>.</summary>
        /// <param name="action">Número da ação no ACT.</param>
        /// <param name="scale">Fator do tamanho natural.</param>
        /// <param name="angleDegrees">Giro em torno do pivô, anti-horário na tela.</param>
        public void Sprite(int batch, int action, int frame, in Vector3 pivot, float scale, float angleDegrees, in Color tint)
            => Sprite(batch, action, frame, pivot, new Vector2(scale, scale), angleDegrees, tint);

        /// <summary>Como a pública, com largura e altura independentes (FR-12).</summary>
        internal void Sprite(int batch, int action, int frame, in Vector3 pivot, Vector2 scale, float angleDegrees, in Color tint)
        {
            var quads = writer.SpriteOf(batch);
            if (quads == null) return;
            Vector3 center = worldToObject.MultiplyPoint3x4(pivot);
            quads.Write(writer, batch, action, frame, center, scale, angleDegrees, tint);
            Encapsulate(center, quads.Reach * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
        }

        /// <summary>Quantas submalhas (páginas de atlas) o lote de sprite <paramref name="batch"/> ocupa; o próximo lote vem
        /// logo depois delas.</summary>
        internal int SpritePages(int batch)
        {
            var quads = writer.SpriteOf(batch);
            return quads != null ? quads.Pages.Length : 1;
        }

        /// <summary>Bounds do que foi escrito no frame, no espaço do objeto; false quando nada foi escrito.</summary>
        internal bool TryGetBounds(out Bounds bounds)
        {
            bounds = new Bounds((min + max) * 0.5f, max - min);
            return any;
        }

        void Encapsulate(in Vector3 center, float reach)
        {
            var extent = new Vector3(reach, reach, reach);
            min = any ? Vector3.Min(min, center - extent) : center - extent;
            max = any ? Vector3.Max(max, center + extent) : center + extent;
            any = true;
        }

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
