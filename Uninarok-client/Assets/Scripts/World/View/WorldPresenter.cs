using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using Uninarok.Map;
using Uninarok.SkillData;
using Uninarok.Units;
using PlayMode = Uninarok.Units.PlayMode;

namespace Uninarok.World.View
{
    /// <summary>
    /// Shows the world model (SPEC-0010 FR-3 to FR-8, FR-16; PLAN-0010 4.9): one unit view per unit and one ground item view per
    /// item, taken from pools. It reads the model each frame by version numbers and never writes it. In steady state a sync
    /// allocates nothing.
    /// </summary>
    public sealed class WorldPresenter : IDisposable
    {
        const int PreWarm = 64;

        internal static readonly ProfilerMarker SyncMarker = new ProfilerMarker("WorldPresenter.Sync");

        readonly UnitLoader _loader;
        readonly Material _unitMaterial;
        readonly Transform _root;
        readonly WorldSettings _settings;
        readonly Stack<UnitView> _pool = new Stack<UnitView>(PreWarm);
        readonly Stack<GroundItemView> _itemPool = new Stack<GroundItemView>(PreWarm);
        readonly HashSet<int> _itemsWithoutSprite = new HashSet<int>();
        readonly GroundItemFacing _facing;
        Quaternion _cameraRotation;
        bool _turnItems;

        WorldModel _model;
        MapData _map;

        // By slot of the model.
        UnitView[] _views = Array.Empty<UnitView>();
        GroundItemView[] _items = Array.Empty<GroundItemView>();
        int[] _generations = Array.Empty<int>();
        int[] _versions = Array.Empty<int>();
        int[] _animations = Array.Empty<int>();
        EntityLook[] _looks = Array.Empty<EntityLook>();
        // SPEC-0011: the timeline's motion version last played, whether a motion plays, whether a death waits for its hit.
        int[] _motionVersions = Array.Empty<int>();
        bool[] _inMotion = Array.Empty<bool>();
        bool[] _deathHeld = Array.Empty<bool>();
        // SPEC-0028 FR-13: a unidade não é desenhada (sem sprite ou NPC camuflado).
        bool[] _hidden = Array.Empty<bool>();
        // SPEC-0006 FR-15: a célula (x | z << 16) em que a água de cada unidade foi calculada; -1 = ainda não.
        int[] _waterCells = Array.Empty<int>();
        // SPEC-0006 FR-16: o id de cada slot que a ligação da vida do mapa conhece (0 = nenhum), para avisá-la quando some.
        uint[] _lifeIds = Array.Empty<uint>();
        MapLifeBinder _life;
        int _limit;

        // The own character's view stays loaded between two maps, so the first frame of the new one shows it (FR-12, D24).
        UnitView _ownView, _keptOwn;

        // SPEC-0019 (FR-8): leitura do carregador de unidades, somente leitura.
        public UnitLoader Loader => _loader;

        public WorldPresenter(UnitLoader loader, Material unitMaterial, Transform root, WorldSettings settings)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _unitMaterial = unitMaterial;
            _root = root;
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            for (int i = 0; i < PreWarm; i++)
            {
                _pool.Push(NewView());
                _itemPool.Push(NewItem());
            }
            var facing = new GameObject("Ground Item Facing") { hideFlags = HideFlags.HideInHierarchy };
            if (root != null) facing.transform.SetParent(root, false);
            _facing = facing.AddComponent<GroundItemFacing>();
            _facing.Presenter = this;
        }

        /// <summary>The motions of the blows (SPEC-0011 FR-4, FR-9, FR-10); without one only the base animations play.</summary>
        public CombatTimeline Timeline { get; set; }

        /// <summary>Os sons das unidades (SPEC-0017; PLAN-0017 4.3); sem eles nada soa nem é pedido.</summary>
        public UnitSounds Sounds { get; set; }

        /// <summary>
        /// A ligação da vida do mapa (SPEC-0006 FR-16): avisada quando uma unidade aparece ou some. Ao ser trocada, a antiga
        /// é encerrada e a nova conhece as unidades já mostradas.
        /// </summary>
        public MapLifeBinder Life
        {
            get => _life;
            set
            {
                if (_life == value) return;
                _life?.Leave();
                for (int i = 0; i < _lifeIds.Length; i++) _lifeIds[i] = 0;
                _life = value;
                if (_life == null || _model == null) return;
                for (int slot = 0; slot < _limit && slot < _lifeIds.Length; slot++)
                    if (_generations[slot] != 0 && _generations[slot] == _model[slot].Generation && !_model[slot].IsItem) NotifyAppeared(slot, _model[slot]);
            }
        }

        void NotifyAppeared(int slot, in Entity e)
        {
            if (_life == null) return;
            _lifeIds[slot] = e.Id;
            _life.Appeared(e);
        }

        /// <summary>Units shown.</summary>
        public int ShownCount { get; private set; }

        /// <summary>Items shown.</summary>
        public int ItemCount { get; private set; }

        /// <summary>The map whose ground the views stand on; without one (null) nothing is drawn.</summary>
        public MapData Map
        {
            get => _map;
            set
            {
                if (_map == value) return;
                ReleaseAll();
                _map = value;
            }
        }

        /// <summary>Brings the views to the state of the model; call it each frame after <see cref="WorldModel.Advance"/>.</summary>
        public void Sync(WorldModel model)
        {
            if (model != _model) ReleaseAll();
            _model = model;
            if (model == null || _map == null) return;

            using var marker = SyncMarker.Auto();
            if (_views.Length < model.Capacity) Resize(model.Capacity);
            int limit = Math.Max(_limit, model.SlotLimit);
            for (int slot = 0; slot < limit; slot++)
            {
                bool used = slot < model.SlotLimit && model.IsUsed(slot);
                if (!used)
                {
                    if (_generations[slot] != 0) Release(slot);
                    continue;
                }
                ref readonly var e = ref model[slot];
                if (_generations[slot] != e.Generation)
                {
                    if (_generations[slot] != 0) Release(slot);
                    _generations[slot] = e.Generation;
                    if (e.IsItem) ShowItem(slot, e);
                    else Show(slot, e);
                }
                else if (e.IsItem) UpdateItem(slot, e);
                else if (!ReferenceEquals(_views[slot], null)) Update(slot, _views[slot], e);
            }
            _limit = model.SlotLimit;
        }

        /// <summary>The view of a unit; null when it is not shown.</summary>
        public UnitView ViewOf(uint id) =>
            _model != null && _model.TryGetSlot(id, out int slot) && slot < _views.Length && _generations[slot] == _model[slot].Generation ? _views[slot] : null;

        /// <summary>The view of an item on the ground; null when it is not shown.</summary>
        public GroundItemView ItemViewOf(uint id) =>
            _model != null && _model.TryGetSlot(id, out int slot) && slot < _items.Length && _generations[slot] == _model[slot].Generation ? _items[slot] : null;

        // SPEC-0011 FR-2: the views by slot, for the picker; null when the slot shows nothing.
        internal int SlotLimit => _model != null ? _limit : 0;

        internal UnitView UnitAt(int slot) =>
            _model != null && slot < _views.Length && slot < _model.SlotLimit && _generations[slot] == _model[slot].Generation ? _views[slot] : null;

        internal GroundItemView ItemAt(int slot) =>
            _model != null && slot < _items.Length && slot < _model.SlotLimit && _generations[slot] == _model[slot].Generation ? _items[slot] : null;

        /// <summary>Back to the pool with the own character's view too: the session is over.</summary>
        public void ForgetOwn()
        {
            ReleaseAll();
            var view = _keptOwn;
            _keptOwn = null;
            if (view == null) return;
            view.Clear();
            _pool.Push(view);
        }

        /// <summary>Back to the pool with every view but the own character's, which is hidden and kept (map change).</summary>
        public void ReleaseAll()
        {
            for (int i = 0; i < _views.Length; i++)
                if (_generations[i] != 0) Release(i);
            _limit = 0;
            _model = null;
            Sounds?.ForgetPreloads(); // SPEC-0017 FR-3: o escopo do mapa acaba, o próximo pede de novo
        }

        public void Dispose()
        {
            ForgetOwn();
            while (_pool.Count > 0)
            {
                var view = _pool.Pop();
                if (view != null) UnityEngine.Object.Destroy(view.gameObject);
            }
            while (_itemPool.Count > 0)
            {
                var item = _itemPool.Pop();
                if (item != null) UnityEngine.Object.Destroy(item.gameObject);
            }
            if (_facing != null) UnityEngine.Object.Destroy(_facing.gameObject);
        }

        // ---- one unit ----

        void Show(int slot, in Entity e)
        {
            bool own = e.Id == _model.OwnId;
            var view = own && _keptOwn != null ? _keptOwn : Take();
            if (own)
            {
                _ownView = view;
                _keptOwn = null;
            }
            _views[slot] = view;
            _looks[slot] = e.Look;
            _versions[slot] = e.Version;
            _animations[slot] = e.AnimationVersion;
            _motionVersions[slot] = 0;
            // PLAN-0017 4.3: num slot reaproveitado a timeline guarda o movimento terminado da unidade anterior; tocá-lo de novo
            // faria um morto cair outra vez, e soar.
            if (Timeline != null)
            {
                ref readonly var m = ref Timeline.MotionOf(slot);
                if (m.Kind == MotionKind.None) _motionVersions[slot] = m.Version;
            }
            _inMotion[slot] = false;
            _deathHeld[slot] = false;
            ShownCount++;
            view.Facing = e.Facing;
            view.HeadFacing = (HeadFacing)e.Head;
            Place(view, e);
            _waterCells[slot] = -1;
            Water(slot, view, e);
            view.gameObject.SetActive(true);
            _hidden[slot] = EntityLookMapping.IsHidden(e);
            if (!_hidden[slot]) view.SetLook(EntityLookMapping.ToUnitLook(e.Kind, e.Look));
            Sounds?.Preload(view); // SPEC-0017 FR-3: a view própria é mantida entre mapas e não recarrega
            Animate(view, e);
            // It died before it came into view: it lies, it does not fall.
            if (e.State == EntityState.Dead) view.SetFrame(int.MaxValue / 2);
            Motion(slot, view, e);
            NotifyAppeared(slot, e);
        }

        // SPEC-0006 FR-15: o nível da água só é refeito quando a unidade muda de célula.
        void Water(int slot, UnitView view, in Entity e)
        {
            int x = (int)Math.Floor(e.PosX + 0.5f), z = (int)Math.Floor(e.PosY + 0.5f);
            int cell = (x & 0xFFFF) | (z << 16);
            if (_waterCells[slot] == cell) return;
            _waterCells[slot] = cell;
            UnitWaterTint.Update(view, _map, x, z);
        }

        void Update(int slot, UnitView view, in Entity e)
        {
            Water(slot, view, e);
            if (_versions[slot] != e.Version)
            {
                _versions[slot] = e.Version;
                // SPEC-0028 FR-13: o visual é refeito quando muda ou quando a unidade some/volta (camuflagem); sem mudança, nada.
                bool hidden = EntityLookMapping.IsHidden(e);
                if (hidden != _hidden[slot] || !_looks[slot].Equals(e.Look))
                {
                    bool shown = _hidden[slot] && !hidden;
                    _looks[slot] = e.Look;
                    _hidden[slot] = hidden;
                    if (hidden) view.Clear();
                    else
                    {
                        view.SetLook(EntityLookMapping.ToUnitLook(e.Kind, e.Look));
                        if (shown && !_inMotion[slot]) Animate(view, e); // o Clear voltou a animação ao repouso
                    }
                }
                view.Facing = e.Facing;
                view.HeadFacing = (HeadFacing)e.Head;
                if (_animations[slot] != e.AnimationVersion)
                {
                    _animations[slot] = e.AnimationVersion;
                    // While a motion plays, or a death waits for its hit, the change is noted and played when it ends (PLAN-0011 4.9).
                    if (!_inMotion[slot] && !HoldsDeath(slot, e)) Animate(view, e);
                    else if (e.State == EntityState.Dead) _deathHeld[slot] = true;
                }
                else if (e.Walking && !_inMotion[slot]) view.Speed = WalkSpeed(e);
                Place(view, e);
            }
            else if (e.Walking)
            {
                view.Facing = e.Facing;
                Place(view, e);
            }
            else if (e.Gliding) Place(view, e); // SPEC-0015 FR-8: a fast move glides to its cell
            Motion(slot, view, e);
        }

        bool HoldsDeath(int slot, in Entity e) => e.State == EntityState.Dead && Timeline != null && Timeline.HoldsDeath(slot, Timeline.Now);

        // SPEC-0011 FR-4, FR-9, FR-10: the timeline's motion when it changes; the base animation when it ends.
        void Motion(int slot, UnitView view, in Entity e)
        {
            var timeline = Timeline;
            if (timeline == null) return;
            if (_deathHeld[slot] && !timeline.HoldsDeath(slot, timeline.Now))
            {
                _deathHeld[slot] = false;
                _inMotion[slot] = false;
                Animate(view, e); // the death, after its hurt
                return;
            }
            ref readonly var m = ref timeline.MotionOf(slot);
            if (m.Version == _motionVersions[slot])
            {
                // SPEC-0015 FR-4 (D33): no cast não congelado, a ação toca uma vez e o lançador fica de pé pelo resto do cast.
                // SPEC-0011 FR-10: o movimento de pegar não tem duração na linha do tempo; acaba com a animação.
                if ((m.Kind == MotionKind.PickUp || (m.Kind == MotionKind.Cast && !m.Frozen)) && view.AnimationFinished) view.Play(PcAnimation.Idle);
                return;
            }
            _motionVersions[slot] = m.Version;
            switch (m.Kind)
            {
                case MotionKind.Attack:
                    view.Speed = 1f;
                    view.PlayFor(m.AttackNumber == 3 ? PcAnimation.Attack3 : m.AttackNumber == 2 ? PcAnimation.Attack2 : PcAnimation.Attack1, m.DurationMs, PlayMode.OnceHold);
                    _inMotion[slot] = true;
                    if (m.BareSwing) Sounds?.PlayBareSwing(view); // SPEC-0017 FR-6: no início do movimento, acertando ou errando
                    break;
                case MotionKind.Hurt:
                    view.Speed = 1f;
                    view.PlayFor(PcAnimation.Hurt, m.DurationMs, PlayMode.OnceHold);
                    _inMotion[slot] = true;
                    break;
                case MotionKind.PickUp:
                    view.Speed = 1f;
                    view.Play(PcAnimation.PickUp, PlayMode.OnceHold);
                    _inMotion[slot] = true;
                    break;
                case MotionKind.Standby:
                    view.Speed = 1f;
                    view.Play(PcAnimation.Standby);
                    _inMotion[slot] = true;
                    break;
                case MotionKind.Cast:
                    // SPEC-0015 FR-4: the cast action stays at its frame 0 for the whole cast; a row that does not freeze it (D33)
                    // plays it once at its own speed and holds the last frame.
                    view.Speed = 1f;
                    if (m.Frozen) view.PlayFrozen(ActionOf(m.Action, m.AttackNumber, e.Kind == EntityKind.Player), 0);
                    else view.PlayFor(ActionOf(m.Action, m.AttackNumber, e.Kind == EntityKind.Player), 0, PlayMode.OnceHold);
                    _inMotion[slot] = true;
                    break;
                case MotionKind.SkillUse:
                    // SPEC-0015 FR-4: the use action plays once and holds until the motion ends; the timeline then stands a player by.
                    view.Speed = 1f;
                    view.PlayFor(ActionOf(m.Action, m.AttackNumber, e.Kind == EntityKind.Player), m.PlayMs, PlayMode.OnceHold, m.SliceFirst, m.SliceCount);
                    _inMotion[slot] = true;
                    break;
                default:
                    _inMotion[slot] = false;
                    if (e.State == EntityState.Dead && timeline.HoldsDeath(slot, timeline.Now)) _deathHeld[slot] = true;
                    else Animate(view, e);
                    break;
            }
        }

        // The animation of a skill action (SPEC-0015 FR-4, PLAN-0015 4.5): Skill is Cast; Attack is the attack of the motion.
        static PcAnimation ActionOf(SkillAction action, byte attackNumber, bool player)
        {
            switch (action)
            {
                case SkillAction.Skill: return PcAnimation.Cast;
                case SkillAction.PickUp: return PcAnimation.PickUp;
                case SkillAction.Idle: return PcAnimation.Idle;
                case SkillAction.Standby: return PcAnimation.Standby;
                case SkillAction.Attack1: return PcAnimation.Attack1;
                case SkillAction.Attack2: return PcAnimation.Attack2;
                case SkillAction.Attack3: return PcAnimation.Attack3;
                default: return attackNumber == 3 ? PcAnimation.Attack3 : attackNumber == 2 ? PcAnimation.Attack2 : PcAnimation.Attack1;
            }
        }

        // The animation plays at its own speed but the walk, which follows the walk speed (PLAN-0010 4.9).
        void Animate(UnitView view, in Entity e)
        {
            view.Speed = 1f;
            switch (e.State)
            {
                case EntityState.Dead:
                    view.Play(PcAnimation.Dead, PlayMode.OnceHold);
                    break;
                case EntityState.Sitting:
                    view.Play(PcAnimation.Sit);
                    break;
                default:
                    if (e.Walking)
                    {
                        view.Speed = WalkSpeed(e);
                        view.Play(PcAnimation.Walk);
                    }
                    else view.Play(PcAnimation.Idle);
                    break;
            }
        }

        float WalkSpeed(in Entity e) => Math.Max(1, (int)e.Speed) / (float)Math.Max(1, _settings.WalkAnimationSpeed);

        void Place(UnitView view, in Entity e) => view.PlaceOn(_map, Position(_map, e.PosX, e.PosY));

        /// <summary>A position in cells (whole numbers are centres) as a Unity position at height 0.</summary>
        public static Vector3 Position(MapData map, float x, float y)
        {
            var origin = map.Origin;
            return new Vector3(origin.x + (x + 0.5f) * map.CellSize, 0f, origin.y + (y + 0.5f) * map.CellSize * map.RowSign);
        }

        // ---- one item ----

        void ShowItem(int slot, in Entity e)
        {
            var view = TakeItem();
            _items[slot] = view;
            _versions[slot] = e.Version;
            ItemCount++;
            view.PlaceOn(_map, Position(_map, e.PosX, e.PosY));
            view.Face(_cameraRotation);
            _turnItems = true;
            view.ShadowScale = _settings.ItemShadowScale;
            view.gameObject.SetActive(true);
            if (!view.Show(e.ItemId, e.Identified) && _itemsWithoutSprite.Add(e.ItemId))
                Debug.LogWarning($"[World] item {e.ItemId} has no ground sprite in the catalog");
            view.Height = e.Height * _map.CellSize;
        }

        void UpdateItem(int slot, in Entity e)
        {
            var view = _items[slot];
            if (ReferenceEquals(view, null)) return;
            float height = e.Height * _map.CellSize;
            if (view.Height != height) view.Height = height;
            if (_versions[slot] == e.Version) return;
            _versions[slot] = e.Version;
            if (view.ItemId != e.ItemId) view.Show(e.ItemId, e.Identified);
            view.PlaceOn(_map, Position(_map, e.PosX, e.PosY));
        }

        /// <summary>Items face the camera fully, as units do; written only when it turned or an item is new.</summary>
        internal void FaceItems(in Quaternion camera)
        {
            if (!_turnItems && camera.Equals(_cameraRotation)) return;
            _turnItems = false;
            _cameraRotation = camera;
            if (ItemCount == 0) return;
            for (int i = 0; i < _limit; i++)
                if (!ReferenceEquals(_items[i], null)) _items[i].Face(camera);
        }

        // ---- pool ----

        UnitView NewView()
        {
            var view = UnitView.Create(_loader, _unitMaterial, _root);
            view.gameObject.SetActive(false);
            view.FrameEvent += OnFrameEvent;
            view.PartsLoaded += OnPartsLoaded;
            return view;
        }

        // SPEC-0017: Sounds é lido na chamada, porque as views pré-criadas nascem antes dele.
        void OnFrameEvent(UnitView view, string name) => Sounds?.OnFrameEvent(view, name);

        void OnPartsLoaded(UnitView view) => Sounds?.Preload(view);

        UnitView Take()
        {
            while (_pool.Count > 0)
            {
                var view = _pool.Pop();
                if (view != null) return view;
            }
            return NewView();
        }

        GroundItemView NewItem() => GroundItemView.Create(_loader.Source, _unitMaterial, _root);

        GroundItemView TakeItem()
        {
            while (_itemPool.Count > 0)
            {
                var view = _itemPool.Pop();
                if (view != null) return view;
            }
            return NewItem();
        }

        // A view that shows the last unit would show it again for a moment: cleared first (D13).
        void Release(int slot)
        {
            _generations[slot] = 0;
            _hidden[slot] = false;
            if (_lifeIds[slot] != 0)
            {
                _life?.Disappeared(_lifeIds[slot]);
                _lifeIds[slot] = 0;
            }
            var item = _items[slot];
            if (!ReferenceEquals(item, null))
            {
                _items[slot] = null;
                ItemCount--;
                if (item == null) return;
                item.Clear();
                item.gameObject.SetActive(false);
                _itemPool.Push(item);
                return;
            }
            var view = _views[slot];
            if (ReferenceEquals(view, null)) return;
            _views[slot] = null;
            ShownCount--;
            bool own = ReferenceEquals(view, _ownView);
            if (own) _ownView = null;
            if (view == null) return; // destroyed with its scene
            view.gameObject.SetActive(false);
            if (own)
            {
                _keptOwn = view;
                return;
            }
            view.ClearWater();
            view.Clear();
            _pool.Push(view);
        }

        void Resize(int capacity)
        {
            Array.Resize(ref _views, capacity);
            Array.Resize(ref _items, capacity);
            Array.Resize(ref _generations, capacity);
            Array.Resize(ref _versions, capacity);
            Array.Resize(ref _animations, capacity);
            Array.Resize(ref _looks, capacity);
            Array.Resize(ref _motionVersions, capacity);
            Array.Resize(ref _inMotion, capacity);
            Array.Resize(ref _deathHeld, capacity);
            Array.Resize(ref _hidden, capacity);
            Array.Resize(ref _waterCells, capacity);
            Array.Resize(ref _lifeIds, capacity);
        }
    }
}
