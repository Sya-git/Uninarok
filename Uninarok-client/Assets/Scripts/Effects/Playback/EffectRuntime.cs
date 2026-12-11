using System;
using System.Collections.Generic;
using Uninarok.Map;
using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// The effect player of one world (the game's through <c>EffectSystem</c>, or a preview's): pooled instance slots with
    /// generations, placement, the one player clock and lifetime (SPEC-0012 FR-4, FR-6, FR-9; plan 4.5, D14, D19, D29).
    /// <para>Clock: each <see cref="Tick"/>, <c>Age += Δt × TimeScale × Speed</c> for every kind. A one-shot ends on the tick
    /// its clock reaches its length; a loop wraps. <see cref="Stop"/> returns the instance to the pool in the same call.</para>
    /// <para>An instance whose asset is still loading is active, draws nothing and starts on the tick its asset is there
    /// (polled, no callback: D29). Main thread only. No managed allocation in <see cref="Tick"/>, nor in a play after the
    /// slot's first use.</para>
    /// </summary>
    public sealed class EffectRuntime : IDisposable
    {
        readonly EffectCatalog catalog;
        readonly EffectSettings settings;
        readonly Transform root;
        readonly EffectInstance[] slots;
        readonly int[] free;              // stack of free slot indices
        int freeCount;
        int activeCount;
        int tickNumber;
        long playSerial;
        float timeScale = 1f;
        bool disposed;
        readonly EffectMaterials materials;
        readonly HashSet<string> warnedKeys = new HashSet<string>(StringComparer.Ordinal);
        const string PoolKey = "<pool>";

        public EffectRuntime(EffectCatalog catalog, EffectSettings settings, Transform root, int capacity = 512)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            this.root = root != null ? root : throw new ArgumentNullException(nameof(root));
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity), "capacity must be at least 1");
            materials = new EffectMaterials(settings);

            slots = new EffectInstance[capacity];
            free = new int[capacity];
            for (int i = 0; i < capacity; i++)
            {
                slots[i] = new EffectInstance(i);
                free[i] = capacity - 1 - i;       // slot 0 on top
            }
            freeCount = capacity;
        }

        public EffectCatalog Catalog => catalog;
        public EffectSettings Settings => settings;
        public int Capacity => slots.Length;
        internal EffectMaterials Materials => materials;
        readonly EffectSpriteAnimations spriteAnimations = new EffectSpriteAnimations();
        internal EffectSpriteAnimations SpriteAnimations => spriteAnimations;

        /// <summary>
        /// The sprite catalog Sprite entries are found through (<c>TryGetEffect</c>, SPEC-0008); null when the world has none, and
        /// then a sprite entry cannot draw. Setting it forgets the animations found so far. The caller owns the catalog.
        /// </summary>
        public Uninarok.Catalog.SpriteCatalog SpriteCatalog
        {
            get => spriteAnimations.Catalog;
            set => spriteAnimations.Catalog = value;
        }

        /// <summary>Shared material of the sprite actors (<c>sprite_default.mat</c>); null keeps Unity's default sprite material.</summary>
        public Material SpriteMaterial { get; set; }

        /// <summary>
        /// Raised once per key per runtime with (key, message) the first time something cannot play as authored: an unknown
        /// path, a failed or missing asset, a part that cannot draw, an unknown blend code, a full pool (plan 4.4, FR-5). The key
        /// is the entry's canonical path (the pool's is <c>&lt;pool&gt;</c>). Every warning is also written to the log once:
        /// by this runtime, except an unknown path and a failed or missing asset, which <see cref="EffectCatalog"/> already
        /// logged once per key (the event still fires, the log is not repeated). Raised on the main thread inside a play or a tick.
        /// </summary>
        public event Action<string, string> Warned;

        /// <summary>True once <see cref="Warn"/> has been called for the key (callers skip building the message then: no allocation).</summary>
        internal bool HasWarned(string key) => warnedKeys.Contains(key ?? "<null>");

        /// <summary>The one-warning-per-key rule: the first call per key raises <see cref="Warned"/> and logs a warning
        /// (unless <paramref name="log"/> is false, the catalog having logged it); later calls do nothing.</summary>
        internal void Warn(string key, string message, bool log = true)
        {
            if (!warnedKeys.Add(key ?? "<null>")) return;
            if (log) Debug.LogWarning(message);
            Warned?.Invoke(key, message);
        }

        /// <summary>One warning per asset for an unknown blend code (plan 4.5 Blend).</summary>
        internal void WarnBlendOnce(EffectAsset asset)
        {
            if (asset == null || HasWarned(asset.Path)) return;
            Warn(asset.Path, $"[Effects] Effect '{asset.Path}': a key has an unknown blend code (outside 1..11); SrcAlpha / OneMinusSrcAlpha is used.");
        }

        /// <summary>Whole-runtime time scale (preview speed, pause at 0); default 1. Negative or non-finite → 0.</summary>
        public float TimeScale
        {
            get => timeScale;
            set => timeScale = Sanitize(value);
        }

        /// <summary>Active instances, waiting ones included.</summary>
        public int ActiveCount => activeCount;

        // ---- play ----

        /// <summary>Plays at a world point. <c>default</c> when the pool is full (one warning).</summary>
        public EffectHandle Play(EffectRef effect, Vector3 point, bool loop = false) =>
            Play(effect, new EffectContext(EffectEnd.At(point)), loop);

        /// <summary>Follows the unit's position (not its rotation). A unit destroyed later leaves the instance at its last
        /// position, ending normally (plan 5). A null unit plays nothing and returns <c>default</c>.</summary>
        public EffectHandle PlayOn(EffectRef effect, Transform unit, bool loop = false) =>
            unit != null ? Play(effect, new EffectContext(EffectEnd.Of(unit)), loop) : default;

        /// <summary>Plays at <see cref="MapData.CellCenter"/> of (x, y). A null map plays nothing and returns <c>default</c>.</summary>
        public EffectHandle PlayAtCell(EffectRef effect, MapData map, int x, int y, bool loop = false) =>
            map != null ? Play(effect, new EffectContext(EffectEnd.Cell(map, x, y)), loop) : default;

        /// <summary>De onde saem as posições das pontas <see cref="EffectEndKind.Entity"/>; null: elas contam como perdidas
        /// desde o início (SPEC-0012 FR-13, plano 4.12).</summary>
        public IEffectEntities Entities { get; set; }

        /// <summary>Eixos e giro da câmera que desenha este runtime (SPEC-0012 FR-13, plano 4.12), definidos a cada frame pelo
        /// driver ou pelo preview. Sem câmera: os eixos do mundo e giro 0.</summary>
        public EffectView View { get; set; } =
            new EffectView { Right = Vector3.right, Up = Vector3.up, Forward = Vector3.forward };

        /// <summary>Toca com âncora, outra ponta, golpes e semente (SPEC-0012 FR-13, plano 4.12). Sem nenhuma ponta com
        /// posição a instância não desenha e termina no tick seguinte (um aviso por key).</summary>
        public EffectHandle Play(EffectRef effect, in EffectContext context, bool loop = false)
        {
            var inst = Acquire(effect, context, loop);
            return inst != null ? inst.Handle : default;
        }

        // ---- play by path (EffectSystem, T5.9): an unknown path plays the placeholder ----

        /// <summary>Resolves <paramref name="path"/> through the catalog and plays it at a world point; an unknown path plays the
        /// placeholder (one <see cref="Warned"/> per key; the catalog logs it once).</summary>
        internal EffectHandle PlayPath(string path, Vector3 point, bool loop = false) =>
            PlayPath(path, new EffectContext(EffectEnd.At(point)), loop);

        /// <summary>Como <see cref="PlayPath(string, Vector3, bool)"/>, com um contexto de reprodução.</summary>
        internal EffectHandle PlayPath(string path, in EffectContext context, bool loop = false)
        {
            if (catalog.TryResolve(path, out var entry)) return Play(entry, context, loop);
            var inst = Acquire(default, context, loop, path);
            return inst != null ? inst.Handle : default;
        }

        /// <summary>As <see cref="PlayPath(string, Vector3, bool)"/>, following the unit's position (a null unit plays nothing).</summary>
        internal EffectHandle PlayOnPath(string path, Transform unit, bool loop = false) =>
            unit != null ? PlayPath(path, new EffectContext(EffectEnd.Of(unit)), loop) : default;

        /// <summary>As <see cref="PlayPath(string, Vector3, bool)"/>, at the centre of a map cell (a null map plays nothing).</summary>
        internal EffectHandle PlayAtCellPath(string path, MapData map, int x, int y, bool loop = false) =>
            map != null ? PlayPath(path, new EffectContext(EffectEnd.Cell(map, x, y)), loop) : default;

        /// <param name="unknownPath">Non-null: the path the catalog could not resolve; the instance plays the placeholder at once.</param>
        EffectInstance Acquire(EffectRef effect, in EffectContext context, bool loop, string unknownPath = null)
        {
            ThrowIfDisposed();
            if (freeCount == 0)
            {
                if (!HasWarned(PoolKey))
                    Warn(PoolKey, $"[Effects] Effect runtime: all {slots.Length} instance slots are in use; further plays are skipped.");
                return null;
            }

            var inst = slots[free[--freeCount]];
            activeCount++;
            inst.Entry = effect;
            inst.Asset = null;
            inst.Loop = loop;
            inst.Speed = 1f;
            inst.Age = 0f;
            inst.Cycle = 0;
            inst.Delta = 0f;
            inst.Seeked = false;
            inst.Length = 0f;
            inst.FrameRate = 0f;
            inst.Part = null;
            inst.UnknownKey = null;
            inst.BornTick = tickNumber;
            inst.Serial = ++playSerial;
            inst.Seed = context.HasSeed ? context.Seed : Seed(inst.Slot, inst.Generation, effect.Index);
            inst.State = EffectInstanceState.Waiting;

            // Normaliza de novo: um contexto `default` não passou pelo construtor (FR-13).
            inst.AnchorEnd = context.Anchor;
            inst.OtherEnd = context.Other.IsSet ? context.Other : context.Anchor;
            inst.Hits = context.Hits > 1 ? context.Hits : 1;
            inst.AnchorNow = inst.OtherNow = inst.AnchorBirth = inst.OtherBirth = Vector3.zero;
            inst.AnchorFacing = Vector2.zero;
            inst.AnchorLost = inst.OtherLost = false;
            inst.AnchorKnown = inst.OtherKnown = false;
            inst.Place = PlaceOf(inst.AnchorEnd.Kind);
            ResolveEnds(inst);
            inst.Position = inst.AnchorNow;

            if (inst.Object == null)
            {
                inst.Object = new GameObject("Effect");     // first use of the slot (warm-up)
                inst.Object.transform.SetParent(root, false);
            }
            var t = inst.Object.transform;
            t.SetPositionAndRotation(inst.Position, Quaternion.identity);
            inst.Object.SetActive(true);

            if (unknownPath != null)
                inst.UnknownKey = string.IsNullOrEmpty(unknownPath) ? "<empty>" : EffectPath.TryNormalize(unknownPath, out string normalized) ? normalized : unknownPath;

            // Sem posição nenhuma: não vincula (nada é desenhado) e o próximo tick encerra.
            if (!inst.AnchorKnown && !inst.OtherKnown) return inst;

            if (unknownPath != null)
            {
                string key = inst.UnknownKey;
                if (!HasWarned(key)) Warn(key, $"[Effects] Effect '{unknownPath}' is not in the catalog; the placeholder is shown.", log: false);   // the catalog logged it
                UsePlaceholder(inst);
                return inst;
            }

            catalog.RequestAsset(effect);                     // no callback: polled (D29); sync sources complete here
            TryBind(inst);
            return inst;
        }

        // ---- pontas (SPEC-0012 FR-13, plano 4.12) ----

        static EffectPlace PlaceOf(EffectEndKind kind)
        {
            switch (kind)
            {
                case EffectEndKind.Entity:
                case EffectEndKind.Transform: return EffectPlace.Unit;
                case EffectEndKind.Cell: return EffectPlace.Cell;
                default: return EffectPlace.Point;
            }
        }

        /// <summary>Atualiza <c>AnchorNow</c> e <c>OtherNow</c>; uma ponta que nunca teve posição usa a da outra. Sem alocação.</summary>
        void ResolveEnds(EffectInstance inst)
        {
            Resolve(inst.AnchorEnd, ref inst.AnchorNow, ref inst.AnchorLost, ref inst.AnchorKnown);
            Resolve(inst.OtherEnd, ref inst.OtherNow, ref inst.OtherLost, ref inst.OtherKnown);
            if (!inst.AnchorKnown) inst.AnchorNow = inst.OtherNow;
            else if (!inst.OtherKnown) inst.OtherNow = inst.AnchorNow;
        }

        /// <summary>Uma ponta perdida mantém a última posição e não volta a ser seguida.</summary>
        void Resolve(in EffectEnd end, ref Vector3 now, ref bool lost, ref bool known)
        {
            if (lost) return;
            switch (end.Kind)
            {
                case EffectEndKind.Entity:
                    var entities = Entities;
                    if (entities != null && entities.TryGetPosition(end.EntityId, out var feet)) { now = feet; known = true; }
                    else lost = true;
                    break;
                case EffectEndKind.Transform:
                    if (end.Transform != null) { now = end.Transform.position; known = true; }
                    else lost = true;
                    break;
                case EffectEndKind.Cell:
                case EffectEndKind.Point:
                    now = end.Point;
                    known = true;
                    break;
                default:
                    lost = true;
                    break;
            }
        }

        void CaptureBirth(EffectInstance inst)
        {
            inst.AnchorBirth = inst.AnchorNow;
            inst.OtherBirth = inst.OtherNow;
            inst.AnchorFacing = FacingOf(inst.AnchorEnd);
        }

        /// <summary>Para onde a âncora entidade está virada, unitária; zero sem <see cref="IEffectFacings"/> ou sem resposta
        /// (D63). Só no vínculo; a checagem de tipo não aloca.</summary>
        Vector2 FacingOf(in EffectEnd anchor)
        {
            if (anchor.Kind != EffectEndKind.Entity || !(Entities is IEffectFacings facings)) return Vector2.zero;
            if (!facings.TryGetFacing(anchor.EntityId, out var way) || way.sqrMagnitude < 1e-8f) return Vector2.zero;
            return way.normalized;
        }

        void EndWithoutPosition(EffectInstance inst)
        {
            string key = inst.UnknownKey ?? catalog.KeyOf(inst.Entry);
            if (!HasWarned(key)) Warn(key, $"[Effects] Effect '{key}': no end has a position; nothing is drawn.");
            Release(inst);
        }

        /// <summary>Binds when the asset is loaded or has failed (placeholder rule); stays waiting while loading.</summary>
        void TryBind(EffectInstance inst)
        {
            EffectAsset asset = null;
            if (!catalog.TryGetAsset(inst.Entry, out asset))
            {
                var state = catalog.GetState(inst.Entry);
                if (state == EffectAssetState.Loading) return;
                if (state == EffectAssetState.NotLoaded)
                {
                    catalog.RequestAsset(inst.Entry);         // released meanwhile: ask again
                    if (!catalog.TryGetAsset(inst.Entry, out asset) && catalog.GetState(inst.Entry) != EffectAssetState.Failed)
                        return;
                }
            }

            inst.Asset = asset;                               // null: failed, placeholder rule
            CaptureBirth(inst);
            var part = CreatePart(inst);
            if (part == null)
            {
                if (asset == null)
                {
                    string key = catalog.KeyOf(inst.Entry);
                    if (!HasWarned(key)) Warn(key, $"[Effects] Effect '{key}' could not be loaded; the placeholder is shown.", log: false);   // the catalog logged it
                }
                else if (!HasWarned(asset.Path))
                {
                    Warn(asset.Path, $"[Effects] Effect '{asset.Path}': kind {asset.Kind} has no player; the placeholder is shown.");
                }
                UsePlaceholder(inst);
                return;
            }

            float partLength = part.Bind(inst);
            if (!part.CanDraw)
            {
                if (!HasWarned(asset.Path)) Warn(asset.Path, $"[Effects] Effect '{asset.Path}' {part.Problem}; the placeholder is shown.");
                UsePlaceholder(inst);
                return;
            }

            inst.Part = part;
            inst.Length = LengthOf(asset, partLength, settings);
            inst.FrameRate = asset != null && asset.Kind == EffectKind.Str && asset.Fps > 0f && !float.IsInfinity(asset.Fps)
                ? asset.Fps * StrSpeedOf(settings)
                : settings.AuthoredFrameRate;
            inst.State = EffectInstanceState.Playing;
            Normalize(inst);
            if (asset.Kind == EffectKind.Spr && asset.Row.Restart) StopEarlierPlays(inst);
        }

        /// <summary>`restart` de uma linha `spr` (SPEC-0012 FR-12): um novo pedido do mesmo asset na mesma âncora recomeça a
        /// parte, encerrando as anteriores em vez de se somar a elas.</summary>
        void StopEarlierPlays(EffectInstance newest)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var other = slots[i];
                if (other.State != EffectInstanceState.Free && other.Serial < newest.Serial && other.UnknownKey == null
                    && other.Entry.Index == newest.Entry.Index && SameEnd(other.AnchorEnd, newest.AnchorEnd))
                    Release(other);
            }
        }

        static bool SameEnd(in EffectEnd a, in EffectEnd b) =>
            a.Kind == b.Kind && a.EntityId == b.EntityId && ReferenceEquals(a.Transform, b.Transform) && a.Point == b.Point;

        /// <summary>Switches the instance to the placeholder part: <c>PlaceholderSeconds</c> long, the authored frame rate for
        /// <see cref="FrameOf"/>; the asset (when there is one) stays on the instance.</summary>
        void UsePlaceholder(EffectInstance inst)
        {
            CaptureBirth(inst);
            var part = inst.PlaceholderPart ?? (inst.PlaceholderPart = new PlaceholderPart(this));
            inst.Part = part;
            inst.Length = LengthOf(null, part.Bind(inst), settings);
            inst.FrameRate = settings.AuthoredFrameRate;
            inst.State = EffectInstanceState.Playing;
            Normalize(inst);
        }

        /// <summary>The part that draws this instance's kind; null for a failed load or a kind with no part (the placeholder plays).</summary>
        IEffectPart CreatePart(EffectInstance inst)
        {
            var asset = inst.Asset;
            if (asset == null) return null;
            switch (asset.Kind)
            {
                case EffectKind.Str:
                    return inst.StrPart ?? (inst.StrPart = new StrPart(this));
                case EffectKind.Quad:
                case EffectKind.Cylinder:
                case EffectKind.Procedural:
                    return inst.AuthoredPart ?? (inst.AuthoredPart = new AuthoredPart(this));
                case EffectKind.Part:
                case EffectKind.Ring:
                case EffectKind.Spr:
                    return inst.RowPart ?? (inst.RowPart = new EffectRowPart(this));
                case EffectKind.Sprite:
                    return inst.SpritePart ?? (inst.SpritePart = new SpritePart(this));
                case EffectKind.Model:
                    return inst.ModelPart ?? (inst.ModelPart = new ModelPart());
                case EffectKind.Shake:
                    return inst.ShakePart ?? (inst.ShakePart = new ShakePart(this));
            }
            return null;
        }

        /// <summary>
        /// Length of one cycle (D29): the part's own when positive and finite; else STR FrameCount / Fps, Quad / Cylinder /
        /// Model <c>Length</c>; Sprite without a part, Procedural, a failed load or any invalid length → PlaceholderSeconds
        /// (itself → 1 s if invalid).
        /// </summary>
        /// <summary>O fator da taxa dos STRs (D66); um valor inválido vale 1.</summary>
        internal static float StrSpeedOf(EffectSettings settings) => settings != null && Positive(settings.StrSpeed) ? settings.StrSpeed : 1f;

        internal static float LengthOf(EffectAsset asset, float partLength, EffectSettings settings)
        {
            if (Positive(partLength)) return partLength;
            float length = 0f;
            if (asset != null)
            {
                switch (asset.Kind)
                {
                    case EffectKind.Str: length = EffectSampler.Length(asset) / StrSpeedOf(settings); break;
                    case EffectKind.Quad:
                    case EffectKind.Cylinder:
                    case EffectKind.Model: length = asset.Length; break;
                }
            }
            if (Positive(length)) return length;
            return Positive(settings.PlaceholderSeconds) ? settings.PlaceholderSeconds : 1f;
        }

        static bool Positive(float v) => v > 0f && !float.IsInfinity(v);

        // ---- stop and query ----

        /// <summary>Ends the instance at once: inactive in the same call, back in the pool, nothing of it drawn next frame.</summary>
        public void Stop(EffectHandle h)
        {
            if (TryGet(h, out var inst)) Release(inst);
        }

        public void StopAll()
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].State != EffectInstanceState.Free) Release(slots[i]);
        }

        public bool IsActive(EffectHandle h) => TryGet(h, out _);

        /// <summary>FR-4 play-speed multiplier of one instance, any kind; default 1; negative or non-finite → 0.</summary>
        public void SetSpeed(EffectHandle h, float speed)
        {
            if (TryGet(h, out var inst)) inst.Speed = Sanitize(speed);
        }

        /// <summary>The instance's speed; 0 when the handle is not active.</summary>
        public float SpeedOf(EffectHandle h) => TryGet(h, out var inst) ? inst.Speed : 0f;

        /// <summary>
        /// Sets <c>Age</c> directly (exact, no simulation; cursors reset): a one-shot is clamped to [0, length], a loop wraps
        /// with its cycle index. Before the asset is there the value is kept and applied at bind. NaN is ignored.
        /// </summary>
        public void Seek(EffectHandle h, float seconds)
        {
            if (!TryGet(h, out var inst) || float.IsNaN(seconds)) return;
            inst.Age = seconds < 0f ? 0f : seconds;
            inst.Cycle = 0;
            inst.Seeked = true;
            if (inst.State == EffectInstanceState.Playing) Normalize(inst);
        }

        /// <summary>The instance's fractional frame in its current cycle (<c>Age × fps</c>: STR fps, else the authored frame
        /// rate); -1 when the handle is not active.</summary>
        public float FrameOf(EffectHandle h)
        {
            if (!TryGet(h, out var inst)) return -1f;
            float rate = inst.State == EffectInstanceState.Playing ? inst.FrameRate : 0f;
            return inst.Age * rate;
        }

        /// <summary>Segundos de efeito, desde o início, em que o objeto do golpe <paramref name="hit"/> (base 0) chega
        /// (SPEC-0012 FR-13, plano 4.12). False quando o efeito não tem objeto por golpe, não tem esse golpe, toca o
        /// placeholder ou o asset ainda carrega.</summary>
        public bool TryGetHitTime(EffectHandle h, int hit, out float seconds)
        {
            seconds = 0f;
            if (!TryGet(h, out var inst) || !(inst.Part is AuthoredPart) || inst.Asset.Kind != EffectKind.Procedural) return false;
            if ((uint)hit >= (uint)inst.Hits || !EffectProcedures.TryGet(inst.Asset.Authored.Procedure, out var procedure)) return false;
            int tick = procedure.HitTick(inst.Asset, hit, inst.Seed);     // a mesma semente do desenho
            if (tick < 0) return false;
            seconds = tick * settings.ProcedureTickSeconds;
            return true;
        }

#if UNITY_EDITOR
        /// <summary>Alguma instância de tremor está dentro da janela atraso–duração, no relógio do efeito (o indicador do
        /// preview, SPEC-0012 FR-14).</summary>
        internal bool HasActiveShake
        {
            get
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    var inst = slots[i];
                    if (inst.State != EffectInstanceState.Playing || !(inst.Part is ShakePart)) continue;
                    var shake = inst.Asset.Shake;
                    float into = inst.Age - shake.DelayMs / 1000f;
                    if (into >= 0f && into < shake.DurationMs / 1000f) return true;
                }
                return false;
            }
        }
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Appends one <see cref="EffectDebugInfo"/> per active instance, in slot order (the F11 list; dev only). The caller clears the list.</summary>
        public void FillDebug(List<EffectDebugInfo> into)
        {
            if (into == null) throw new ArgumentNullException(nameof(into));
            for (int i = 0; i < slots.Length; i++)
            {
                var inst = slots[i];
                if (inst.State == EffectInstanceState.Free) continue;
                var asset = inst.Asset;
                int parts = inst.Part == null ? 0
                    : asset != null && asset.Kind == EffectKind.Str && !(inst.Part is PlaceholderPart) ? (asset.Layers != null ? asset.Layers.Length : 0)
                    : 1;
                into.Add(new EffectDebugInfo
                {
                    Key = inst.UnknownKey ?? (asset != null ? asset.Path : null) ?? catalog.KeyOf(inst.Entry) ?? "?",
                    Place = inst.Place,
                    Position = inst.Position,
                    CellX = inst.AnchorEnd.CellX,
                    CellY = inst.AnchorEnd.CellY,
                    UnitName = UnitNameOf(inst.AnchorEnd, inst.AnchorLost),
                    HasOther = !SameEnd(inst.AnchorEnd, inst.OtherEnd),
                    OtherPlace = PlaceOf(inst.OtherEnd.Kind),
                    OtherPosition = inst.OtherNow,
                    OtherCellX = inst.OtherEnd.CellX,
                    OtherCellY = inst.OtherEnd.CellY,
                    OtherUnitName = UnitNameOf(inst.OtherEnd, inst.OtherLost),
                    Hits = inst.Hits,
                    Parts = parts,
                    Age = inst.Age,
                    Loop = inst.Loop,
                    Waiting = inst.State == EffectInstanceState.Waiting,
                });
            }
        }

        static string UnitNameOf(in EffectEnd end, bool lost)
        {
            if (end.Kind == EffectEndKind.Transform) return end.Transform != null ? end.Transform.name : "(gone)";
            if (end.Kind == EffectEndKind.Entity) return lost ? "(gone)" : "#" + end.EntityId;
            return null;
        }
#endif

        /// <summary>The instance behind an active handle (tests, parts, dev tools); null otherwise.</summary>
        internal EffectInstance InstanceOf(EffectHandle h) => TryGet(h, out var inst) ? inst : null;

        bool TryGet(EffectHandle h, out EffectInstance inst)
        {
            inst = null;
            if (h.Generation == 0 || (uint)h.Slot >= (uint)slots.Length) return false;
            var s = slots[h.Slot];
            if (s.State == EffectInstanceState.Free || s.Generation != h.Generation) return false;
            inst = s;
            return true;
        }

        void Release(EffectInstance inst)
        {
            var part = inst.Part;
            inst.Part = null;
            inst.State = EffectInstanceState.Free;     // inactive before the part's callback can observe it
            part?.Release(inst);
            inst.HideMesh();                           // the slot's next play may be a kind that never writes the mesh (D40)
            if (inst.Object != null) inst.Object.SetActive(false);
            inst.Asset = null;
            inst.AnchorEnd = inst.OtherEnd = default;     // solta as referências de Transform
            inst.Generation = inst.Generation == int.MaxValue ? 1 : inst.Generation + 1;
            free[freeCount++] = inst.Slot;
            activeCount--;
        }

        // ---- clock ----

        /// <summary>Advances every active instance by <paramref name="deltaSeconds"/> (wall seconds); negative or non-finite → 0.</summary>
        public void Tick(float deltaSeconds)
        {
            ThrowIfDisposed();
            tickNumber++;
            float scaled = Sanitize(deltaSeconds) * timeScale;
            for (int i = 0; i < slots.Length; i++)
            {
                var inst = slots[i];
                if (inst.State == EffectInstanceState.Free || inst.BornTick == tickNumber) continue;

                if (!inst.AnchorKnown && !inst.OtherKnown) { EndWithoutPosition(inst); continue; }

                // Pontas resolvidas uma vez por tick, antes das partes (FR-13); o objeto fica na âncora atual.
                ResolveEnds(inst);
                var anchor = inst.AnchorNow;
                if (anchor != inst.Position)
                {
                    inst.Position = anchor;
                    if (inst.Object != null) inst.Object.transform.position = anchor;
                }

                if (inst.State == EffectInstanceState.Waiting)
                {
                    TryBind(inst);
                    if (inst.State != EffectInstanceState.Playing) continue;
                }

                float step = scaled * inst.Speed;
                if (!(step >= 0f) || float.IsInfinity(step)) step = 0f;
                inst.Delta = step;
                inst.Age += step;

                if (!inst.Loop)
                {
                    if (step > 0f && inst.Age >= inst.Length) { Release(inst); continue; }
                }
                else
                {
                    Normalize(inst);
                }

                if (inst.Part != null)
                {
                    inst.Part.Tick(inst);
                    if (inst.State == EffectInstanceState.Free) continue;   // stopped from inside the part
                }
                inst.Seeked = false;
            }
        }

        /// <summary>One-shot: Age in [0, Length]; loop: Age in [0, Length) with completed cycles counted (D29).</summary>
        static void Normalize(EffectInstance inst)
        {
            float len = inst.Length;
            if (!inst.Loop)
            {
                if (inst.Age > len) inst.Age = len;
                return;
            }
            if (inst.Age < len) return;
            double cycles = Math.Floor((double)inst.Age / len);
            inst.Age = (float)(inst.Age - cycles * len);
            if (!(inst.Age >= 0f) || inst.Age >= len) inst.Age = 0f;   // float edge at the boundary
            long c = inst.Cycle + (long)cycles;
            inst.Cycle = c > int.MaxValue ? int.MaxValue : (int)c;
        }

        static float Sanitize(float v) => v > 0f && !float.IsInfinity(v) ? v : 0f;

        /// <summary>D19 instance seed: slot, generation and entry index mixed (murmur3 finalizer); no string work per play.</summary>
        static uint Seed(int slot, int generation, int entry)
        {
            uint h = (uint)slot * 0x9E3779B1u ^ (uint)generation * 0x85EBCA77u ^ (uint)entry * 0xC2B2AE3Du;
            h ^= h >> 16; h *= 0x85EBCA6Bu;
            h ^= h >> 13; h *= 0xC2B2AE35u;
            h ^= h >> 16;
            return h;
        }

        void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(EffectRuntime));
        }

        /// <summary>Stops everything and destroys the pooled objects (preview close, domain reload, tests).</summary>
        public void Dispose()
        {
            if (disposed) return;
            StopAll();
            disposed = true;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].DisposeWriter();
                var o = slots[i].Object;
                slots[i].Object = null;
                if (o == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(o);
                else UnityEngine.Object.DestroyImmediate(o);
            }
            materials.Dispose();
            spriteAnimations.Clear();
        }
    }
}
