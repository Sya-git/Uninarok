using System.Collections.Generic;
using Uninarok.Sprites;
using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Os quadros de um <see cref="SpriteAnimation"/> como quads da malha do efeito (SPEC-0012 FR-12, plano 4.13, D44), para
    /// que blend, alpha, tamanho e rotação valham como para as texturas. As regras das camadas são as do
    /// <see cref="SpriteActor"/>: deslocamento em pixels com y para baixo, espelho, escala antes da rotação, rotação horária e
    /// tint multiplicado; as camadas seguintes ficam por cima. Cada página de atlas é uma submalha, na ordem de
    /// <see cref="Pages"/>. Uma instância por animação, montada uma vez; <see cref="Write"/> não aloca.
    /// </summary>
    internal sealed class EffectSpriteQuads
    {
        /// <summary>Um slot da folha: a página (-1: não desenha), o retângulo em torno do pivô (unidades) e o uv.</summary>
        struct Image
        {
            public int Page;
            public Vector2 Min, Max, UvMin, UvMax;
        }

        readonly SpriteAnimation animation;
        readonly Image[] images;

        public readonly Texture2D[] Pages;
        /// <summary>Quads que um quadro pode precisar em cada página.</summary>
        public readonly int MaxLayers;
        /// <summary>Maior distância de um canto ao pivô no tamanho natural, para os bounds da malha.</summary>
        public readonly float Reach;

        public EffectSpriteQuads(SpriteAnimation animation)
        {
            this.animation = animation;
            var sprites = animation.Sprites;
            images = new Image[sprites.Length];
            var pages = new List<Texture2D>();
            for (int i = 0; i < sprites.Length; i++)
            {
                images[i].Page = -1;
                var sprite = sprites[i];
                var texture = sprite != null ? sprite.texture : null;
                if (texture == null) continue;
                int page = pages.IndexOf(texture);
                if (page < 0)
                {
                    page = pages.Count;
                    pages.Add(texture);
                }
                Rect rect = sprite.textureRect;
                Vector2 min = (sprite.textureRectOffset - sprite.pivot) / sprite.pixelsPerUnit;
                images[i] = new Image
                {
                    Page = page,
                    Min = min,
                    Max = min + rect.size / sprite.pixelsPerUnit,
                    UvMin = new Vector2(rect.xMin / texture.width, rect.yMin / texture.height),
                    UvMax = new Vector2(rect.xMax / texture.width, rect.yMax / texture.height),
                };
            }
            Pages = pages.ToArray();
            MaxLayers = Mathf.Max(1, animation.MaxLayers);
            for (int f = 0; f < animation.Frames.Length; f++)
                if (animation.TryGetFrameRect(f, out var r))
                    Reach = Mathf.Max(Reach, new Vector2(Mathf.Max(-r.xMin, r.xMax), Mathf.Max(-r.yMin, r.yMax)).magnitude);
        }

        /// <summary>A ação pelo número dela no ACT (`frame`, `sideAction`); false quando não existe ou não tem quadros.</summary>
        public bool TryGetAction(int fileAction, out SpriteAnimation.ActionData action)
        {
            action = default;
            if (fileAction < 0 || fileAction >= animation.FileActionCount || fileAction >= animation.ActionMap.Length) return false;
            int unique = animation.ActionMap[fileAction];
            if ((uint)unique >= (uint)animation.Actions.Length) return false;
            action = animation.Actions[unique];
            return action.FrameCount > 0;
        }

        /// <summary>
        /// Escreve as camadas de um quadro nos lotes <paramref name="batch"/> + página.
        /// </summary>
        /// <param name="pivot">No espaço do objeto da instância.</param>
        /// <param name="scale">Fator do tamanho natural.</param>
        /// <param name="angleDegrees">Giro em torno do pivô, anti-horário na tela.</param>
        public void Write(EffectMeshWriter writer, int batch, int fileAction, int frame, in Vector3 pivot, Vector2 scale,
            float angleDegrees, in Color tint)
        {
            if (!TryGetAction(fileAction, out var action)) return;
            frame %= action.FrameCount;
            if (frame < 0) frame += action.FrameCount;
            var data = animation.Frames[action.FirstFrame + frame];
            float ppu = animation.PixelsPerUnit > 0f ? animation.PixelsPerUnit : 1f;
            float turn = angleDegrees * Mathf.Deg2Rad, cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);

            for (int i = 0; i < data.LayerCount; i++)
            {
                var layer = animation.Layers[data.FirstLayer + i];
                if (layer.Slot < 0 || layer.Slot >= images.Length) continue;
                var image = images[layer.Slot];
                if (image.Page < 0 || !writer.TryNextQuad(batch + image.Page, out int quad)) continue;

                float layerTurn = -layer.Rotation * Mathf.Deg2Rad, layerCos = Mathf.Cos(layerTurn), layerSin = Mathf.Sin(layerTurn);
                float sx = layer.Mirror ? -layer.ScaleX : layer.ScaleX, sy = layer.ScaleY;
                var offset = new Vector2(layer.OffsetX / ppu, -layer.OffsetY / ppu);

                Vector3 Corner(float x, float y)
                {
                    x *= sx;
                    y *= sy;
                    float px = (offset.x + x * layerCos - y * layerSin) * scale.x;
                    float py = (offset.y + x * layerSin + y * layerCos) * scale.y;
                    return new Vector3(px * cos - py * sin, px * sin + py * cos, 0f);
                }

                writer.WriteQuad(batch + image.Page, quad,
                    Corner(image.Min.x, image.Max.y), Corner(image.Max.x, image.Max.y),
                    Corner(image.Max.x, image.Min.y), Corner(image.Min.x, image.Min.y),
                    new Vector2(image.UvMin.x, image.UvMax.y), image.UvMax,
                    new Vector2(image.UvMax.x, image.UvMin.y), image.UvMin,
                    tint * (Color)layer.Tint, pivot);
            }
        }
    }
}
