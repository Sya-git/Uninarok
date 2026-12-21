using System;
using UnityEngine;
using UnityEngine.Rendering;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.Sprites;

namespace Uninarok.Units
{
    /// <summary>
    /// One unit in the scene (PLAN-0009 4.6; SPEC-0009 FR-5 to FR-11): its look, its facing and its animation, shown by one
    /// driven <see cref="SpriteActor"/> per part under a pivot that faces the camera fully. It has no <c>Update</c>:
    /// <see cref="UnitSystem"/> steps every enabled view in one loop (tools step one alone). Parts are composed and written
    /// only when something they depend on changed; nothing is allocated per frame.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class UnitView : MonoBehaviour
    {
        /// <summary>Sorting orders per part: room for its layers.</summary>
        const int OrdersPerPart = 64;
        /// <summary>Step toward the camera between parts, so the order also holds where sorting orders do not decide.</summary>
        const float PartDepthStep = 0.002f;

        /// <summary>The material of every part (<c>sprite_unit.mat</c>, depth bias); null keeps Unity's default.</summary>
        public Material Material;

        UnitLoader _loader;
        Transform _pivot;
        UnitShadow _shadow;
        readonly SpriteActor[] _actors = new SpriteActor[UnitParts.SlotCount];
        readonly Transform[] _actorTransforms = new Transform[UnitParts.SlotCount];
        readonly Vector3[] _actorPositions = new Vector3[UnitParts.SlotCount];
        readonly Texture2D[] _palettes = new Texture2D[UnitParts.SlotCount];
        readonly UnitParts _parts = new UnitParts();
        readonly PartPlacement[] _placements = new PartPlacement[UnitComposer.MaxParts];
        readonly int[] _partFrames = new int[UnitParts.SlotCount];
        int _placementCount;
        UnitLook _look;
        bool _hasLook;
        LoadReport _report;

        UnitClock _clock;
        // What was asked for, in the family it was asked in; the number played is mapped to the look's family.
        bool _askedPlayer = true;
        int _asked;

        // What the renderers show.
        int _shownVersion = -1, _shownAnimation = -1, _shownDirection = -1, _shownFrame = -1, _shownTicks = -1;
        HeadFacing _shownHead;
        bool _animatedIdle;
        bool _turnPending = true;
        int _hiddenSlots, _shownHidden;

        internal int SystemIndex = -1;
        /// <summary>How many times the parts were composed (tests).</summary>
        internal int ComposeCount { get; private set; }

        /// <summary>
        /// The rectangle of the body's layers of the frame shown, in the pivot's plane (Unity units, from the pivot, at the display
        /// scale); empty when nothing is shown. Updated in <c>Compose</c> only (SPEC-0011 FR-2, FR-10; PLAN-0011 4.9).
        /// </summary>
        public Rect PickRect { get; private set; }

        /// <summary>
        /// The top of the body's standing sprite (frame 0 of the idle action in the direction shown), in the pivot's plane, in the same
        /// units as <see cref="PickRect"/>; 0 when nothing is shown. It does not follow the frame being played (SPEC-0011 FR-16).
        /// </summary>
        public float StandingTop { get; private set; }

        /// <summary>
        /// Quanto a cabeça e os chapéus passam do topo do corpo, nas unidades de <see cref="PickRect"/>; 0 quando o desenho é
        /// só o corpo (monstros). Medido junto com o <see cref="StandingTop"/> (SPEC-0022 FR-9).
        /// </summary>
        public float HeadProtrusion { get; private set; }

        int _standingVersion = -1, _standingDirection = -1;
        internal int PickRectCount { get; private set; }
        internal UnitParts Parts => _parts;
        internal Transform Pivot => _pivot;
        internal UnitShadow Shadow => _shadow;

        public UnitLook Look => _look;
        /// <summary>World facing (network direction); it can change every frame.</summary>
        public UninarokDirection Facing { get; set; } = UninarokDirection.South;
        /// <summary>The head relative to the body; shown while idle or sitting (FR-8).</summary>
        public HeadFacing HeadFacing { get; set; }
        /// <summary>Multiplies the body's frame time (walk and attack speed, later specs).</summary>
        public float Speed
        {
            get => _clock.Speed > 0f ? _clock.Speed : 1f;
            set => _clock.Speed = value;
        }
        /// <summary>Show the unit's shadow when it has one.</summary>
        public bool ShadowEnabled { get; set; } = true;
        /// <summary>Apply the riding edits of the composition tables (PLAN-0009 D17).</summary>
        public bool RidingEdits
        {
            get => _ridingEdits;
            set
            {
                if (value == _ridingEdits) return;
                _ridingEdits = value;
                _shownVersion = -1; // composed again on the next step
            }
        }
        bool _ridingEdits;

        /// <summary>The animation number played, in the look's family.</summary>
        public int AnimationNumber => _clock.Animation;
        public PlayMode PlayMode => _clock.Mode;
        /// <summary>The body's frame shown, −1 when nothing is.</summary>
        public int Frame => _shownFrame;
        /// <summary>Uma animação tocada uma vez chegou ao último frame.</summary>
        public bool AnimationFinished => _clock.Finished;
        /// <summary>The action direction shown, −1 when nothing is.</summary>
        public int ShownDirection => _shownDirection;
        /// <summary>True when the asked look is loaded and shown.</summary>
        public bool Loaded => _hasLook && _shownVersion == _parts.Version && _parts.Version > 0 && _parts.Look == _look;
        /// <summary>How the parts of the last applied look were found; null before.</summary>
        public LoadReport Report => _report;

        /// <summary>A <see cref="PlayMode.OnceEnd"/> animation showed its last frame for its full time.</summary>
        public event Action<UnitView> AnimationEnded;
        /// <summary>
        /// Uma parte desenhada entrou num quadro com evento: <c>atk</c> ou o nome de um som. Sai pelo tempo da animação
        /// (PLAN-0017 4.2; SPEC-0017 FR-1, FR-2): virar, mover a câmera ou trocar o visual não emite.
        /// </summary>
        public event Action<UnitView, string> FrameEvent;
        /// <summary>As partes do visual pedido foram aplicadas (SPEC-0017 FR-3).</summary>
        public event Action<UnitView> PartsLoaded;

        /// <summary>A animação carregada de uma parte; null quando a unidade não tem a parte.</summary>
        public SpriteAnimation AnimationOf(PartSlot slot) => _parts[slot];

        /// <summary>A new unit under <paramref name="parent"/>; it shows nothing until <see cref="SetLook"/>.</summary>
        public static UnitView Create(UnitLoader loader, Material material, Transform parent = null, string name = "Unit")
        {
            var go = new GameObject(name);
            go.SetActive(false);
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<UnitView>();
            view.Material = material;
            view._loader = loader;
            view.EnsureRoot();
            go.SetActive(true);
            return view;
        }

        /// <summary>The loader of this unit; set before the first <see cref="SetLook"/> when the unit was not made by <see cref="Create"/>.</summary>
        public UnitLoader Loader
        {
            get => _loader;
            set => _loader = value;
        }

        void OnEnable() => UnitSystem.Register(this);

        void OnDisable() => UnitSystem.Unregister(this);

        void OnDestroy()
        {
            _loader?.Release(_parts);
            AnimationEnded = null;
            FrameEvent = null;
            PartsLoaded = null;
        }

        // ---- look ----

        /// <summary>
        /// Changes the look (FR-9): only the assets change. The animation, its frame, the facing and the position stay. Until the
        /// new parts are loaded the unit keeps the old ones. A missing part is one warning.
        /// </summary>
        public void SetLook(in UnitLook look)
        {
            if (_loader == null) throw new InvalidOperationException("the unit has no loader");
            if (_hasLook && look == _look) return;
            _look = look;
            _hasLook = true;
            _loader.Load(look, _parts, OnLoaded);
        }

        /// <summary>
        /// Forgets the look and shows nothing (PLAN-0010 D13): its assets are released and the next <see cref="SetLook"/> never
        /// shows this one in between. Facing, animation and speed go back to their defaults.
        /// </summary>
        public void Clear()
        {
            _loader?.Release(_parts);
            PickRect = default;
            _hasLook = false;
            _look = default;
            _report = null;
            for (int i = 0; i < _actors.Length; i++)
            {
                if (_actors[i] == null) continue;
                _actors[i].Hide();
                _actors[i].Data = null;
                if (_palettes[i] == null) continue;
                _palettes[i] = null;
                SpritePalette.Clear(_actors[i]);
            }
            Facing = UninarokDirection.South;
            HeadFacing = HeadFacing.Straight;
            Speed = 1f;
            Play(PcAnimation.Idle);
            _hiddenSlots = 0;
            _animatedIdle = false;
            ShowNothing();
            if (_shadow != null) _shadow.Apply(_parts);
        }

        void OnLoaded(UnitParts parts, LoadReport report)
        {
            _report = report;
            if (Application.isPlaying)
                foreach (var line in report.Lines)
                    if (!line.Found) Debug.LogWarning($"[Units] {name}: {line.Slot} left out: {line.Text}", this);
            EnsureRoot();
            for (int i = 0; i < UnitParts.SlotCount; i++)
            {
                var animation = parts.Animations[i];
                if (animation == null)
                {
                    if (_actors[i] != null)
                    {
                        _actors[i].Hide();
                        _actors[i].Data = null;
                    }
                    continue;
                }
                var actor = EnsureActor((PartSlot)i);
                actor.Data = animation;
                actor.Missing = i == (int)PartSlot.Body ? SpriteMissingAction.Fallback : SpriteMissingAction.DrawNothing;
                if (_palettes[i] == parts.Palettes[i] && actor.LayerRenderers.Count > 0) continue;
                _palettes[i] = parts.Palettes[i];
                SpritePalette.Apply(actor, parts.Palettes[i]);
            }
            _pivot.localScale = new Vector3(parts.Scale, parts.Scale, parts.Scale);
            _shadow.Apply(parts);
            // The same animation in the new look's family, without restarting.
            _clock.Animation = Mapped();
            _animatedIdle = false;
            PartsLoaded?.Invoke(this);
        }

        // ---- animation ----

        public void Play(PcAnimation animation, PlayMode mode = PlayMode.Loop) => Play(true, (int)animation, mode);

        public void Play(MonsterAnimation animation, PlayMode mode = PlayMode.Loop) => Play(false, (int)animation, mode);

        /// <summary>
        /// Plays an animation so that it lasts exactly <paramref name="durationMs"/> (an attack lasts its <c>attackMT</c>, a hurt its
        /// <c>attackedMT</c>; SPEC-0011 FR-4, PLAN-0011 4.9); a unit that is not a player plays the mapped animation. 0 or less: at
        /// its own speed.
        /// </summary>
        public void PlayFor(PcAnimation animation, int durationMs, PlayMode mode) => PlayFor(animation, durationMs, mode, 0, 0);

        /// <summary>
        /// <see cref="PlayFor(PcAnimation, int, PlayMode)"/> with only a slice of the action: <paramref name="sliceCount"/> frames from
        /// <paramref name="sliceFirst"/> (0: the whole action; SPEC-0015 FR-4), the slice lasting <paramref name="durationMs"/>.
        /// </summary>
        public void PlayFor(PcAnimation animation, int durationMs, PlayMode mode, byte sliceFirst, byte sliceCount)
        {
            Play(true, (int)animation, mode);
            _clock.FitMs = durationMs > 0 ? durationMs : 0;
            _clock.SliceFirst = sliceFirst;
            _clock.SliceCount = sliceCount;
        }

        /// <summary>
        /// Shows one frame of an action and holds it, whatever the time (SPEC-0015 FR-4: the cast pose is frame 0 for the whole cast).
        /// </summary>
        public void PlayFrozen(PcAnimation animation, int frame)
        {
            Play(true, (int)animation, PlayMode.OnceHold);
            _clock.Freeze(frame);
        }

        void Play(bool player, int animation, PlayMode mode)
        {
            _askedPlayer = player;
            _asked = animation;
            _clock.Play(Mapped(), mode);
        }

        bool IsPlayer => _hasLook && _look.Kind == UnitKind.Player;

        int Mapped()
        {
            bool player = _parts.Version > 0 ? _parts.Look.Kind == UnitKind.Player : IsPlayer;
            if (player == _askedPlayer) return _asked;
            return player ? (int)UnitAnimations.ToPlayer((MonsterAnimation)_asked) : (int)UnitAnimations.ToUnit((PcAnimation)_asked);
        }

        /// <summary>Moves the animation to a frame (tools: step and scrub).</summary>
        public void SetFrame(int frame) => _clock.SetFrame(frame);

        // ---- placement ----

        /// <summary>Puts the unit's feet on the ground at a position (FR-10); outside the map the position's own height is kept.</summary>
        public void PlaceOn(MapData map, Vector3 position)
        {
            if (map != null && map.TryGetHeight(position, out float y)) position.y = y;
            transform.position = position;
        }

        // ---- the step ----

        /// <summary>
        /// One step of this unit (PLAN-0009 4.6): <paramref name="rotationChanged"/> is true when the camera's rotation is not the one
        /// of the last step. The sector is the caller's, the same for every unit of a frame (FR-6).
        /// </summary>
        internal void Step(float deltaMs, int cameraSector, in Quaternion cameraRotation, float cameraYaw, bool rotationChanged)
        {
            if (rotationChanged || _turnPending)
            {
                _turnPending = false;
                if (_pivot != null)
                {
                    _pivot.rotation = cameraRotation;
                    _shadow.Turn(cameraYaw);
                }
            }

            var body = _parts.Animations[(int)PartSlot.Body];
            int direction = UnitFacing.Shown(Facing, cameraSector);
            if (ReferenceEquals(body, null) || !body.TryGetAction(_clock.Animation, direction, SpriteMissingAction.Fallback, out int unique))
            {
                if (_shownVersion != _parts.Version) ShowNothing();
                return;
            }

            var action = body.Actions[unique];
            bool headFrames = _parts.Look.Kind == UnitKind.Player && UnitAnimations.IsHeadFrame(_clock.Animation);
            int head = headFrames ? (int)HeadFacing : -1;
            int frame = _clock.Advance(deltaMs, action, head, out bool ended);

            if (_shownVersion != _parts.Version || frame != _shownFrame || direction != _shownDirection || _clock.Animation != _shownAnimation
                || HeadFacing != _shownHead || _hiddenSlots != _shownHidden || (_animatedIdle && headFrames && _clock.Ticks != _shownTicks))
                Compose(direction, frame, head);

            bool shadow = ShadowEnabled && _shadow.Scale > 0f && !HidesShadow();
            if (_shadow.Visible != shadow) _shadow.Visible = shadow;

            RaiseFrameEvents(direction, head);

            if (ended) AnimationEnded?.Invoke(this);
        }

        // Cada parte desenhada emite os eventos das posições que o relógio atravessou, da mais antiga à atual (PLAN-0017 4.2).
        // Com quadros de cabeça (parado, sentado) só o headgear animado muda com o tempo: as outras partes emitem na entrada.
        void RaiseFrameEvents(int direction, int head)
        {
            if (FrameEvent == null) return;
            for (int k = _clock.Entered - 1; k >= 0; k--)
            {
                int bodyFrame = _clock.EnteredFrame(k);
                int ticks = _clock.Ticks - k;
                if (ticks < 0) ticks += UnitClock.TickWrap;
                for (int i = 0; i < _placementCount; i++)
                {
                    var slot = _placements[i].Slot;
                    if (IsPartHidden(slot)) continue;
                    bool isBody = slot == PartSlot.Body;
                    var data = _parts[slot];
                    var policy = isBody ? SpriteMissingAction.Fallback : SpriteMissingAction.DrawNothing;
                    if (ReferenceEquals(data, null) || !data.TryGetAction(_clock.Animation, direction, policy, out int unique)) continue;
                    var action = data.Actions[unique];
                    int count = action.FrameCount;
                    if (count <= 0) continue;
                    int partHead = isBody ? -1 : head;
                    bool animated = partHead >= 0 && count > 3 && count % 3 == 0;
                    if (head >= 0 && !animated && !(_clock.Started && k == 0)) continue;
                    int id = data.Frames[action.FirstFrame + UnitClock.PartFrame(bodyFrame, count, partHead, ticks)].EventId;
                    if (id >= 0 && id < data.Events.Length) FrameEvent?.Invoke(this, data.Events[id]);
                }
            }
        }

        // Sitting and dead players show no shadow (composition-reference.md 2.9).
        bool HidesShadow() => _parts.Look.Kind == UnitKind.Player
            ? _clock.Animation == (int)PcAnimation.Sit || _clock.Animation == (int)PcAnimation.Dead
            : _clock.Animation == (int)MonsterAnimation.Die;

        void Compose(int direction, int frame, int head)
        {
            UnitSystem.ComposeMarker.Begin();
            ComposeCount++;
            int animation = _clock.Animation;
            var input = new ComposeInput
            {
                Player = _parts.Look.Kind == UnitKind.Player,
                Job = _parts.Look.JobId,
                Sex = _parts.Look.Sex,
                Race = _parts.Race,
                Riding = _parts.Riding,
                RidingEdits = RidingEdits,
                Animation = animation,
                Direction = direction,
                Frame = frame,
                Body = true,
                Garment = _parts.Has(PartSlot.Garment),
                GarmentId = _parts.Look.Garment,
                Weapon = _parts.Has(PartSlot.Weapon),
                WeaponTrail = _parts.Has(PartSlot.WeaponTrail),
                Shield = _parts.Has(PartSlot.Shield),
            };
            input.HasBodyAnchor = TryAnchor(PartSlot.Body, animation, direction, frame, out input.BodyAnchor);
            _partFrames[(int)PartSlot.Body] = frame;
            _animatedIdle = false;
            if (input.Player)
            {
                Attached(PartSlot.Head, 0, ref input.Head, animation, direction, frame, head);
                Attached(PartSlot.HeadBottom, _parts.Look.HeadBottom, ref input.HeadBottom, animation, direction, frame, head);
                Attached(PartSlot.HeadMid, _parts.Look.HeadMid, ref input.HeadMid, animation, direction, frame, head);
                Attached(PartSlot.HeadTop, _parts.Look.HeadTop, ref input.HeadTop, animation, direction, frame, head);
                PartFrame(PartSlot.Garment, animation, direction, frame, head);
                PartFrame(PartSlot.Weapon, animation, direction, frame, head);
                PartFrame(PartSlot.WeaponTrail, animation, direction, frame, head);
                PartFrame(PartSlot.Shield, animation, direction, frame, head);
            }

            _placementCount = UnitComposer.Compose(input, _loader?.Source.Tables, _placements);
            Write(animation, direction);

            _shownVersion = _parts.Version;
            _shownAnimation = animation;
            _shownDirection = direction;
            _shownFrame = frame;
            _shownHead = HeadFacing;
            _shownTicks = _clock.Ticks;
            _shownHidden = _hiddenSlots;
            UnitSystem.ComposeMarker.End();
        }

        // Every part is written in the same step: parts never switch direction or frame one before the others (FR-5, FR-6).
        void Write(int animation, int direction)
        {
            float ppu = _parts.Animations[(int)PartSlot.Body].PixelsPerUnit;
            int shown = 0;
            var pick = default(Rect);
            for (int i = 0; i < _placementCount; i++)
            {
                ref var p = ref _placements[i];
                int slot = (int)p.Slot;
                var actor = _actors[slot];
                if (ReferenceEquals(actor, null)) continue;
                shown |= 1 << slot;
                if ((_hiddenSlots & (1 << slot)) != 0)
                {
                    actor.Hide();
                    continue;
                }
                var position = new Vector3(p.OffsetPx.x / ppu, -p.OffsetPx.y / ppu, -p.Order * PartDepthStep);
                if (p.Slot == PartSlot.Body) pick = BodyRect(animation, direction, position);
                if (!position.Equals(_actorPositions[slot])) _actorTransforms[slot].localPosition = _actorPositions[slot] = position;
                actor.SortingBase = p.Order * OrdersPerPart;
                actor.Tint = p.Tint;
                actor.SetGround(position.y * _parts.Scale, _parts.Scale);
                actor.ShowFrame(animation, direction, _partFrames[slot]);
            }
            for (int i = 0; i < _actors.Length; i++)
                if ((shown & (1 << i)) == 0 && !ReferenceEquals(_actors[i], null)) _actors[i].Hide();
            PickRect = pick;
            PickRectCount++;
            if (_standingVersion != _parts.Version || _standingDirection != direction)
            {
                _standingVersion = _parts.Version;
                _standingDirection = direction;
                var standing = BodyRectAt(0, direction, 0, Vector3.zero);
                StandingTop = standing.height > 0f ? standing.yMax : pick.yMax;
                HeadProtrusion = Mathf.Max(0f, HeadTop(animation, direction) - pick.yMax);
            }
        }

        // O topo da cabeça e dos chapéus no quadro mostrado; 0 sem eles.
        float HeadTop(int animation, int direction)
        {
            float top = 0f;
            for (int i = 0; i < _placementCount; i++)
            {
                var slot = _placements[i].Slot;
                if (slot != PartSlot.Head && slot != PartSlot.HeadTop && slot != PartSlot.HeadMid && slot != PartSlot.HeadBottom) continue;
                if (ReferenceEquals(_actors[(int)slot], null)) continue;
                var rect = PartRect(slot, animation, direction, _partFrames[(int)slot], _actorPositions[(int)slot]);
                if (rect.height > 0f) top = Mathf.Max(top, rect.yMax);
            }
            return top;
        }

        Rect BodyRect(int animation, int direction, Vector3 position) => BodyRectAt(animation, direction, _partFrames[(int)PartSlot.Body], position);

        Rect BodyRectAt(int animation, int direction, int bodyFrame, Vector3 position) =>
            PartRect(PartSlot.Body, animation, direction, bodyFrame, position);

        Rect PartRect(PartSlot slot, int animation, int direction, int frame, Vector3 position)
        {
            var data = _parts.Animations[(int)slot];
            if (ReferenceEquals(data, null) || !data.TryGetAction(animation, direction, SpriteMissingAction.Fallback, out int unique)) return default;
            var action = data.Actions[unique];
            if (action.FrameCount <= 0 || !data.TryGetFrameRect(action.FirstFrame + frame % action.FrameCount, out var r)) return default;
            float scale = _parts.Scale;
            return new Rect((r.x + position.x) * scale, (r.y + position.y) * scale, r.width * scale, r.height * scale);
        }

        void Attached(PartSlot slot, int viewId, ref AttachedPart part, int animation, int direction, int frame, int head)
        {
            part.Present = _parts.Has(slot);
            if (!part.Present) return;
            part.ViewId = viewId;
            part.HasAnchor = TryAnchor(slot, animation, direction, PartFrame(slot, animation, direction, frame, head), out part.Anchor);
        }

        int PartFrame(PartSlot slot, int animation, int direction, int frame, int head)
        {
            var data = _parts.Animations[(int)slot];
            int shown = frame;
            if (!ReferenceEquals(data, null) && data.TryGetAction(animation, direction, SpriteMissingAction.DrawNothing, out int unique))
            {
                int count = data.Actions[unique].FrameCount;
                shown = UnitClock.PartFrame(frame, count, head, _clock.Ticks);
                if (head >= 0 && count > 3) _animatedIdle = true;
            }
            _partFrames[(int)slot] = shown;
            return shown;
        }

        bool TryAnchor(PartSlot slot, int animation, int direction, int frame, out Vector2Int anchor)
        {
            anchor = default;
            var data = _parts.Animations[(int)slot];
            var policy = slot == PartSlot.Body ? SpriteMissingAction.Fallback : SpriteMissingAction.DrawNothing;
            if (ReferenceEquals(data, null) || !data.TryGetAction(animation, direction, policy, out int unique)) return false;
            var action = data.Actions[unique];
            if (action.FrameCount <= 0) return false;
            var f = data.Frames[action.FirstFrame + frame % action.FrameCount];
            if (f.AnchorCount <= 0) return false;
            anchor = data.Anchors[f.FirstAnchor];
            return true;
        }

        void ShowNothing()
        {
            _shownVersion = _parts.Version;
            _shownFrame = _shownDirection = _shownAnimation = -1;
            _placementCount = 0;
            PickRect = default;
            StandingTop = 0f;
            HeadProtrusion = 0f;
            _standingVersion = -1;
            for (int i = 0; i < _actors.Length; i++)
                if (_actors[i] != null) _actors[i].Hide();
            if (_shadow != null) _shadow.Visible = false;
        }

        // ---- tools ----

        /// <summary>The placements of the frame shown, back to front (the composer window).</summary>
        internal ReadOnlySpan<PartPlacement> Placements => new ReadOnlySpan<PartPlacement>(_placements, 0, _placementCount);

        internal SpriteActor ActorOf(PartSlot slot) => _actors[(int)slot];

        /// <summary>Hides a part without changing the look (the composer window).</summary>
        internal void SetPartHidden(PartSlot slot, bool hidden)
        {
            if (hidden) _hiddenSlots |= 1 << (int)slot;
            else _hiddenSlots &= ~(1 << (int)slot);
        }

        internal bool IsPartHidden(PartSlot slot) => (_hiddenSlots & (1 << (int)slot)) != 0;

        internal UnitClock Clock => _clock;

        // ---- objects ----

        void EnsureRoot()
        {
            if (_pivot != null) return;
            var pivot = new GameObject("Pivot") { layer = gameObject.layer, hideFlags = gameObject.hideFlags };
            _pivot = pivot.transform;
            _pivot.SetParent(transform, false);
            // The unit sorts as a whole against other units; inside it the order is the composer's.
            pivot.AddComponent<SortingGroup>();
            _shadow = new UnitShadow(transform, Material);
            _turnPending = true;
        }

        // ---- água (SPEC-0006 FR-15) ----

        bool _waterOn;
        float _waterLevel, _waterStrength;
        Color _waterTint;

        /// <summary>Tinge a parte submersa de todas as partes (as que existem e as criadas depois) abaixo de <paramref name="level"/>.</summary>
        public void SetWater(float level, Color tint, float strength)
        {
            _waterOn = true;
            _waterLevel = level;
            _waterTint = tint;
            _waterStrength = strength;
            for (int i = 0; i < _actors.Length; i++)
                if (!ReferenceEquals(_actors[i], null)) _actors[i].SetWater(level, tint, strength);
        }

        /// <summary>Sem água em nenhuma parte.</summary>
        public void ClearWater()
        {
            if (!_waterOn) return;
            _waterOn = false;
            for (int i = 0; i < _actors.Length; i++)
                if (!ReferenceEquals(_actors[i], null)) _actors[i].ClearWater();
        }

        SpriteActor EnsureActor(PartSlot slot)
        {
            int i = (int)slot;
            if (_actors[i] != null) return _actors[i];
            var go = new GameObject(slot.ToString()) { layer = gameObject.layer, hideFlags = gameObject.hideFlags };
            go.SetActive(false);
            go.transform.SetParent(_pivot, false);
            var actor = go.AddComponent<SpriteActor>();
            actor.Driven = true;
            actor.Billboard = false;
            actor.Material = Material;
            go.SetActive(true);
            if (_waterOn) actor.SetWater(_waterLevel, _waterTint, _waterStrength);
            _actorTransforms[i] = go.transform;
            _actorPositions[i] = go.transform.localPosition;
            return _actors[i] = actor;
        }
    }
}
