using System;
using UnityEngine;
using Uninarok.Sprites;

namespace Uninarok.World.View
{
    /// <summary>The mouse cursors the game shows; the value is the action in <c>cursors.act</c>.</summary>
    public enum MouseCursorKind : byte
    {
        Default = 0,
        /// <summary>Um NPC está sob o mouse (SPEC-0021 FR-1).</summary>
        Talk = 1,
        /// <summary>O botão está apertado (SPEC-0021 FR-2).</summary>
        Click = 2,
        /// <summary>A câmera está girando (SPEC-0021 FR-2).</summary>
        Rotate = 4,
        /// <summary>A monster is under the mouse (SPEC-0011 FR-2).</summary>
        Attack = 5,
        /// <summary>Um portal está sob o mouse (SPEC-0021 FR-1).</summary>
        Door = 7,
        /// <summary>
        /// Um item no chão está sob o mouse (SPEC-0021 FR-1): como <see cref="MouseCursor.Kind"/> fica parado no quadro 0; a
        /// animação só toca por <c>PlayOnce</c>, ao pegar.
        /// </summary>
        Pick = 9,
        /// <summary>The ground under the mouse is not walkable.</summary>
        NoWalk = 13,
    }

    /// <summary>
    /// The client's animated mouse cursor (SPEC-0010 FR-11; PLAN-0010 4.11, D29): the frames of <c>sprite/cursors</c> become
    /// cursor textures once, the first time a kind is shown; the mouse gets another only when the frame changes. Layers keep
    /// their offset, mirror and tint; the cursors shown have no scale or rotation. Unity stretches any hardware cursor to the
    /// system's size, so a cursor that fits is drawn on a square of that size, and a larger one is a software cursor (D34).
    /// <para>Precedência (SPEC-0021 FR-2; PLAN-0021 4.5): <see cref="MouseCursorKind.Rotate"/>; sobre a interface
    /// (<see cref="OverUi"/>) o normal; a ação de <see cref="ShowAction"/>; a animação de <c>PlayOnce</c>; o
    /// <see cref="Kind"/>. Só o <see cref="OwnInput"/> escreve <see cref="Kind"/>, <see cref="OverUi"/> e <c>PlayOnce</c>.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MouseCursor : MonoBehaviour
    {
        sealed class Frames
        {
            public Texture2D[] Textures;
            public Vector2 Hotspot;
            public float FrameMs;
            public CursorMode Mode;
        }

        /// <summary>The size Windows gives a hardware cursor.</summary>
        const int HardwareSize = 32;

        /// <summary>The converted <c>sprite/cursors.act</c>; null keeps the system's cursor.</summary>
        public SpriteAnimation Animation;

        Frames[] _frames = new Frames[(int)MouseCursorKind.NoWalk + 1];
        MouseCursorKind _kind;
        // Uma ação qualquer de cursors.act pedida por ShowAction (SPEC-0015 FR-2); -1: vale o Kind.
        int _shownAction = -1;
        // A ação pedida por PlayOnce que ainda não terminou; -1: nenhuma.
        int _onceAction = -1;
        // A ação em animação e quando ela começou (-1: começa no próximo Step).
        int _playing;
        double _startedAt = -1.0, _onceStartedAt = -1.0;
        Texture2D _shown;
        // The sheet's pixels, read once from the GPU: the importer keeps no CPU copy.
        Color32[] _sheet;
        int _sheetWidth;

        internal Action<Texture2D, Vector2, CursorMode> Apply { get; set; } = Cursor.SetCursor;

        public MouseCursorKind Kind
        {
            get => _kind;
            set => _kind = value;
        }

        /// <summary>O ponteiro está sobre a interface ou fora da janela: vale o cursor normal, mesmo com skill armada.</summary>
        public bool OverUi { get; set; }

        /// <summary>A ação de <c>cursors.act</c> que está valendo, pela precedência da classe.</summary>
        internal int ActiveAction
        {
            get
            {
                if (_kind == MouseCursorKind.Rotate) return (int)_kind;
                if (OverUi) return (int)MouseCursorKind.Default;
                if (_shownAction >= 0) return _shownAction;
                return _onceAction >= 0 ? _onceAction : (int)_kind;
            }
        }

        /// <summary>Toca a animação de <paramref name="kind"/> uma vez, desde o primeiro quadro, e volta ao que valia.</summary>
        internal void PlayOnce(MouseCursorKind kind)
        {
            _onceAction = (int)kind;
            _onceStartedAt = -1.0;
        }

        /// <summary>
        /// Mostra qualquer ação de <c>cursors.act</c> (a de alvo das skills, SPEC-0015 FR-2) no lugar do <see cref="Kind"/>;
        /// <c>-1</c> restaura o <see cref="Kind"/>. O Kind segue sendo escrito por quem o decide.
        /// </summary>
        public void ShowAction(int action)
        {
            if (action < 0) action = -1;
            _shownAction = action;
        }

        void Update() => Step(Time.unscaledTimeAsDouble);

        internal void Step(double now)
        {
            if (Animation == null) return;
            // O PlayOnce conta o tempo mesmo coberto pela interface ou pela skill.
            if (_onceAction >= 0)
            {
                var once = FramesOf(_onceAction);
                if (_onceStartedAt < 0.0) _onceStartedAt = now;
                if ((now - _onceStartedAt) * 1000.0 >= once.Textures.Length * once.FrameMs) _onceAction = -1;
            }
            int action = ActiveAction;
            if (action != _playing)
            {
                _playing = action;
                _startedAt = -1.0; // a animação recomeça
            }
            var frames = FramesOf(action);
            if (frames.Textures.Length == 0) return;
            if (_startedAt < 0.0) _startedAt = now;
            bool isOnce = action == _onceAction;
            // O Pick sobre um item fica no primeiro quadro (PLAN-0021 4.5).
            bool still = !isOnce && action == (int)MouseCursorKind.Pick && action != _shownAction;
            double elapsed = now - (isOnce ? _onceStartedAt : _startedAt);
            int frame = !still && frames.FrameMs > 0f ? (int)(elapsed * 1000.0 / frames.FrameMs) % frames.Textures.Length : 0;
            var texture = frames.Textures[frame];
            if (ReferenceEquals(texture, _shown)) return;
            _shown = texture;
            Apply(texture, frames.Hotspot, frames.Mode);
        }

        void OnDisable()
        {
            if (_shown == null) return;
            _shown = null;
            Apply(null, Vector2.zero, CursorMode.Auto);
        }

        void OnDestroy()
        {
            foreach (var frames in _frames)
                if (frames != null)
                    foreach (var texture in frames.Textures)
                        if (Application.isPlaying) Destroy(texture);
                        else DestroyImmediate(texture);
        }

        Frames FramesOf(int action)
        {
            if (action >= _frames.Length) Array.Resize(ref _frames, action + 1);
            return _frames[action] ??= Build(action);
        }

        Frames Build(int action)
        {
            var built = new Frames { Textures = Array.Empty<Texture2D>() };
            if (!Animation.TryGetAction(action, 0, SpriteMissingAction.DrawNothing, out int unique)) return built;
            var data = Animation.Actions[unique];

            // One size and hotspot (the ACT's origin) for every frame, so the cursor does not jump.
            RectInt bounds = default;
            bool any = false;
            for (int f = 0; f < data.FrameCount; f++)
            {
                var frame = Animation.Frames[data.FirstFrame + f];
                for (int l = 0; l < frame.LayerCount; l++)
                {
                    if (!TryLayer(frame.FirstLayer + l, out _, out var at)) continue;
                    if (!any) bounds = at;
                    else bounds.SetMinMax(Vector2Int.Min(bounds.min, at.min), Vector2Int.Max(bounds.max, at.max));
                    any = true;
                }
            }
            if (!any) return built;

            built.Textures = new Texture2D[data.FrameCount];
            built.Hotspot = new Vector2(Mathf.Clamp(-bounds.xMin, 0, bounds.width - 1), Mathf.Clamp(-bounds.yMin, 0, bounds.height - 1));
            built.FrameMs = data.FrameMs * DelayFactor(action);
            bool fits = bounds.width <= HardwareSize && bounds.height <= HardwareSize;
            built.Mode = fits ? CursorMode.Auto : CursorMode.ForceSoftware;
            bounds.width = bounds.height = fits ? HardwareSize : Mathf.Max(bounds.width, bounds.height);
            for (int f = 0; f < data.FrameCount; f++)
            {
                var pixels = new Color32[bounds.width * bounds.height];
                var frame = Animation.Frames[data.FirstFrame + f];
                for (int l = 0; l < frame.LayerCount; l++)
                    if (TryLayer(frame.FirstLayer + l, out var layer, out var at)) Draw(layer, at, bounds, pixels);
                var texture = new Texture2D(bounds.width, bounds.height, TextureFormat.RGBA32, false) { name = $"cursor {action} {f}", hideFlags = HideFlags.DontSave };
                texture.SetPixels32(pixels);
                texture.Apply(false);
                built.Textures[f] = texture;
            }
            return built;
        }

        // The client plays its default cursor at half the ACT's speed (roBrowserLegacy CursorManager, delayMult).
        static float DelayFactor(int action) => action == (int)MouseCursorKind.Default ? 2f : 1f;

        // Where a layer lies, in pixels from the ACT's origin, y down.
        bool TryLayer(int index, out SpriteAnimation.LayerData layer, out RectInt at)
        {
            layer = Animation.Layers[index];
            at = default;
            if (layer.Slot < 0 || layer.Slot >= Animation.Sprites.Length || Animation.Sprites[layer.Slot] == null) return false;
            var size = Animation.Sprites[layer.Slot].rect.size;
            int w = (int)size.x, h = (int)size.y;
            at = new RectInt(layer.OffsetX - w / 2, layer.OffsetY - h / 2, w, h);
            return true;
        }

        void Draw(in SpriteAnimation.LayerData layer, RectInt at, RectInt bounds, Color32[] into)
        {
            var sprite = Animation.Sprites[layer.Slot];
            if (_sheet == null) ReadSheet(sprite.texture);
            var rect = sprite.rect;
            for (int y = 0; y < at.height; y++)
            {
                // Textures have row 0 at the bottom.
                int row = bounds.height - 1 - (at.yMin - bounds.yMin + y);
                for (int x = 0; x < at.width; x++)
                {
                    int from = layer.Mirror ? at.width - 1 - x : x;
                    var c = _sheet[((int)rect.y + at.height - 1 - y) * _sheetWidth + (int)rect.x + from];
                    c.a = (byte)(c.a * layer.Tint.a / 255);
                    if (c.a == 0) continue;
                    c.r = (byte)(c.r * layer.Tint.r / 255);
                    c.g = (byte)(c.g * layer.Tint.g / 255);
                    c.b = (byte)(c.b * layer.Tint.b / 255);
                    into[row * bounds.width + at.xMin - bounds.xMin + x] = c;
                }
            }
        }

        void ReadSheet(Texture2D sheet)
        {
            var target = RenderTexture.GetTemporary(sheet.width, sheet.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var active = RenderTexture.active;
            Graphics.Blit(sheet, target);
            RenderTexture.active = target;
            var copy = new Texture2D(sheet.width, sheet.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, sheet.width, sheet.height), 0, 0, false);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            _sheet = copy.GetPixels32();
            _sheetWidth = sheet.width;
            if (Application.isPlaying) Destroy(copy);
            else DestroyImmediate(copy);
        }
    }
}
