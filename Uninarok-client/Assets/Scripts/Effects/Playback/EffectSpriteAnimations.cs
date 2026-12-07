using System;
using System.Collections.Generic;
using Uninarok.Catalog;
using Uninarok.Sprites;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.Effects
{
    /// <summary>
    /// Finds the <see cref="SpriteAnimation"/> of a Sprite entry by its SPEC-0008 effect name (SPEC-0012 FR-4; plan 4.5 "Parts"):
    /// <see cref="SpriteCatalog.TryGetEffect"/> gives the reference, Addressables loads it, and the animation is kept for the
    /// runtime's life so every later play of the same name is a dictionary read (no allocation). A catalog may be absent (a world
    /// without sprites, a preview before it is set): then nothing is found and the part cannot draw. <see cref="Resolver"/>
    /// (tests, the editor preview) takes precedence over the catalog. Main thread only.
    /// <para>Um sprite parado do catálogo (ACT estático, só <see cref="SpriteRef.Still"/>; plano D54) vira uma animação em
    /// memória de uma ação de um quadro, com o pivô do próprio sprite, e o resto do player não distingue os dois.</para>
    /// </summary>
    internal sealed class EffectSpriteAnimations
    {
        // O sprite parado não guarda o tempo de quadro do ACT: vale a velocidade 6 (150 ms), a dos `particleN`.
        const float StillFrameMs = 6f * SpriteAnimation.FrameUnitMs;

        readonly Dictionary<string, SpriteAnimation> found = new Dictionary<string, SpriteAnimation>(StringComparer.Ordinal);
        readonly List<AsyncOperationHandle> handles = new List<AsyncOperationHandle>();
        readonly List<SpriteAnimation> stills = new List<SpriteAnimation>();   // montadas aqui, destruídas no Clear
        SpriteCatalog catalog;
        readonly Dictionary<SpriteAnimation, EffectSpriteQuads> quads = new Dictionary<SpriteAnimation, EffectSpriteQuads>();

        /// <summary>A tabela de quads da animação, montada no primeiro pedido e mantida.</summary>
        public EffectSpriteQuads QuadsOf(SpriteAnimation animation)
        {
            if (!quads.TryGetValue(animation, out var found)) quads[animation] = found = new EffectSpriteQuads(animation);
            return found;
        }

        public SpriteCatalog Catalog
        {
            get => catalog;
            set
            {
                if (ReferenceEquals(catalog, value)) return;
                Clear();
                catalog = value;
            }
        }

        /// <summary>Optional lookup that wins over the catalog; null keeps the catalog path.</summary>
        public Func<string, SpriteAnimation> Resolver;

        /// <summary>Consultado quando o <see cref="Resolver"/> não acha uma animação: o sprite parado de mesmo nome.</summary>
        public Func<string, Sprite> StillResolver;

        public bool TryGet(string name, out SpriteAnimation animation, out string problem)
        {
            problem = null;
            animation = null;
            if (string.IsNullOrEmpty(name)) { problem = "names no sprite"; return false; }
            if (found.TryGetValue(name, out animation) && animation != null) return true;

            if (Resolver != null)
            {
                animation = Resolver(name);
                if (animation == null)
                {
                    var sprite = StillResolver?.Invoke(name);
                    if (sprite != null) animation = FromStill(sprite);
                }
                if (animation != null) { found[name] = animation; return true; }
                problem = "sprite '" + name + "' is not found by the resolver";
                return false;
            }
            if (catalog == null) { problem = "has no sprite catalog (sprite '" + name + "')"; return false; }
            if (!catalog.TryGetEffect(name, out var reference) || reference.IsEmpty)
            {
                problem = "sprite '" + name + "' is not in the sprite catalog";
                return false;
            }

            if (reference.HasAnimation)
            {
                animation = Load(reference.LoadAnimation());
            }
            else
            {
                var still = Load(reference.LoadStill());
                if (still != null) animation = FromStill(still);
            }
            if (animation == null)
            {
                problem = "sprite '" + name + "' could not be loaded";
                return false;
            }
            found[name] = animation;
            return true;
        }

        // Uma vez por nome na vida do runtime; os plays seguintes são uma leitura de dicionário.
        T Load<T>(AsyncOperationHandle<T> handle) where T : UnityEngine.Object
        {
            handle.WaitForCompletion();
            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
            {
                if (handle.IsValid()) Addressables.Release(handle);
                return null;
            }
            handles.Add(handle);
            return handle.Result;
        }

        // Camada neutra: os ACTs estáticos de efeito não têm escala, espelho, giro nem tint, e o deslocamento já é o pivô.
        SpriteAnimation FromStill(Sprite sprite)
        {
            var animation = ScriptableObject.CreateInstance<SpriteAnimation>();
            animation.name = sprite.name;
            animation.hideFlags = HideFlags.HideAndDontSave;
            animation.Sprites = new[] { sprite };
            animation.PixelsPerUnit = sprite.pixelsPerUnit;
            animation.FileActionCount = 1;
            animation.ActionMap = new short[] { 0 };
            animation.Actions = new[] { new SpriteAnimation.ActionData { FrameCount = 1, FrameMs = StillFrameMs } };
            animation.Frames = new[] { new SpriteAnimation.FrameData { LayerCount = 1, EventId = -1 } };
            animation.Layers = new[] { new SpriteAnimation.LayerData { ScaleX = 1f, ScaleY = 1f, Tint = new Color32(255, 255, 255, 255) } };
            animation.MaxLayers = 1;
            stills.Add(animation);
            return animation;
        }

        /// <summary>Forgets what was found and releases what this loaded.</summary>
        public void Clear()
        {
            found.Clear();
            quads.Clear();
            for (int i = 0; i < handles.Count; i++)
                if (handles[i].IsValid()) Addressables.Release(handles[i]);
            handles.Clear();
            for (int i = 0; i < stills.Count; i++)
            {
                if (stills[i] == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(stills[i]);
                else UnityEngine.Object.DestroyImmediate(stills[i]);
            }
            stills.Clear();
        }
    }
}
