using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using Uninarok.CameraRig;
using Uninarok.Catalog;
using Uninarok.Map;
using Uninarok.MapLife;
using Uninarok.Networking.Client;
using Uninarok.Networking.Flow;
using Uninarok.Units;
using Uninarok.Audio;
using Uninarok.Effects;
using Uninarok.SkillData;
using UnityEngine.Rendering;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.World.View
{
    /// <summary>
    /// Joins the network flow, the world and what is drawn (SPEC-0010 FR-1, FR-12, FR-15; PLAN-0010 4.7): it loads the map the
    /// flow asks for, begins the world on it, tells the flow, and runs the world each frame before the camera moves (§5). In
    /// Bootstrap, next to the network client; it owns everything of the world.
    /// </summary>
    [DefaultExecutionOrder(10)]
    [DisallowMultipleComponent]
    public sealed class WorldBootstrap : MonoBehaviour
    {
        public RoCamera CameraRig;
        public WorldSettings Settings;
        /// <summary><c>Settings/World/CombatSettings.asset</c> (SPEC-0011); without it the own combat uses its defaults and no blow is shown.</summary>
        public CombatSettings Combat;
        /// <summary><c>Settings/World/SkillSettings.asset</c> (SPEC-0015); without it no skill is known or shown.</summary>
        public SkillSettings Skills;
        /// <summary><c>sprite_unit.mat</c>.</summary>
        public Material UnitMaterial;
        /// <summary>As opções de jogo e de áudio (SPEC-0024 FR-13); existem antes de qualquer <c>Awake</c>.</summary>
        public readonly GameOptions Options = new GameOptions();

        /// <summary>
        /// As teclas de atalho do jogador (SPEC-0024 FR-15 a FR-17; plano §4.8): uma instância só, posta pelo
        /// <c>GameOptionsBinder</c> no Awake (com as prefs reais); nula antes disso e em cenas sem ele.
        /// </summary>
        public KeyBindings Keys { get; set; }
        [Tooltip("Configurações dos efeitos (SPEC-0012); sem elas nenhum efeito é desenhado.")]
        public EffectSettings Effects;
        [Tooltip("Valores do clima do mapa (SPEC-0006 FR-19 a FR-22; Assets/Data/Map/MapWeatherSettings.asset); sem eles o clima não aparece.")]
        public MapWeatherSettings MapWeather;
        [Tooltip("Perfil de pós-processamento da noite (SPEC-0006 FR-23; Assets/Data/Map/NightProfile.asset); sem ele a noite não escurece.")]
        public VolumeProfile NightProfile;

        /// <summary>The skills' part of a frame: own use, timeline, effects and markers (SPEC-0015 FR-15).</summary>
        internal static readonly ProfilerMarker SkillsMarker = new ProfilerMarker("World.Skills");

        /// <summary>The whole world update of a frame: own character, model and views (FR-17).</summary>
        internal static readonly ProfilerMarker UpdateMarker = new ProfilerMarker("World.Update");

        NetworkFlow _flow;
        MapSceneLoader _scenes;
        AddressablesUnitAssetSource _assets;
        WorldPresenter _presenter;
        PresenterEffectEntities _effectEntities;
        CombatOverlay _overlay;
        SkillDatabase _skillDb;
        AsyncOperationHandle<SkillDatabase> _skillLoad;
        AsyncOperationHandle<EffectCatalog> _effectLoad;
        AsyncOperationHandle<SpriteCatalog> _effectSpriteLoad;
        EffectCatalog _effectCatalog;
        EffectMaterials _mapLifeMaterials;   // materiais dos emissores, do clima e das nuvens (SPEC-0006), com o shader no build
        SkillEffectPlayer _skillEffects;
        SkillUnitMarkers _skillMarkers;
        CastBarOverlay _castBars;
        Material _markerMaterial;
        bool _skillsUsed;
        MapData _map;
        IReadOnlyList<MapEffectMarker> _effectMarkers;
        bool _mapReady;        // a model runs, with or without a map to show it on
        int _loads;
        bool _ownsAssets;

        public ServerClock Clock { get; private set; }
        public WorldSession Session { get; private set; }
        public WorldPresenter Presenter => _presenter;
        /// <summary>O catálogo de skills carregado; nulo até carregar (ferramentas de dev). Só leitura (SPEC-0019 FR-1).</summary>
        public SkillDatabase SkillDb => _skillDb;
        /// <summary>The map shown; null while none is.</summary>
        public MapData Map => _map;
        public string MapName { get; internal set; }
        /// <summary>Verdadeiro depois do carregamento do mapa, com ou sem cena (SPEC-0016 plano 4.5).</summary>
        public bool MapReady => _mapReady;
        /// <summary>Progresso (0..1) do carregamento do mapa; 1 com <see cref="MapReady"/>, com ou sem cena (SPEC-0023 FR-17).</summary>
        public float MapLoadProgress => _mapReady ? 1f : _scenes?.Progress ?? 0f;

        /// <summary>The map is loaded and the world begins, or ends (null data: no map, or one that can not be shown).</summary>
        public event Action<MapData> MapChanged;

        /// <summary>O fluxo saiu do mundo: fim da sessão no mapa, não uma troca de mapa (SPEC-0016 FR-2, plano 4.5).</summary>
        public event Action WorldLeft;

        void Start()
        {
            Options.Changed += ApplyViewOptions;
            ApplyViewOptions();
            if (Session != null) return; // a test brought its own connection
            var client = NetworkClient.Instance != null ? NetworkClient.Instance : FindAnyObjectByType<NetworkClient>();
            if (client == null || client.Flow == null)
            {
                Debug.LogWarning("[World] no NetworkClient in the scene; there is no world");
                enabled = false;
                return;
            }
            Connect(client, client.Flow, new UnityClock());
            LoadAssets();
            LoadSkills();
            LoadEffects();
        }

        // SPEC-0024 FR-8 (plano 4.9): tremor da tela e barra de HP dos monstros, no Start e a cada mudança das opções.
        void ApplyViewOptions()
        {
            EffectSystem.ShakeEnabled = Options.Get(GameOption.Shake);
            if (_overlay != null) _overlay.ShowMonsterHp = Options.Get(GameOption.MonsterHp);
        }

        // O EffectSystem só toca depois de receber catálogo e configurações; os efeitos de skill pedidos antes são descartados.
        internal void LoadEffects()
        {
            if (Effects == null)
            {
                Debug.LogWarning("[World] no effect settings: effects are not drawn");
                return;
            }
            EffectSystem.Settings = Effects;
            EffectSystem.SpriteMaterial = UnitMaterial;
            _effectSpriteLoad = SpriteCatalog.LoadAsync(SpriteCatalogCategory.Effects);
            _effectSpriteLoad.Completed += handle =>
            {
                if (this == null) return;
                if (handle.Status == AsyncOperationStatus.Succeeded) EffectSystem.SpriteCatalog = handle.Result;
                else Debug.LogWarning("[World] no effect sprite catalog: sprite effects are not drawn");
            };
            _effectLoad = EffectCatalog.LoadAsync();
            _effectLoad.Completed += handle =>
            {
                var catalog = handle.Status == AsyncOperationStatus.Succeeded ? handle.Result : null;
                if (this == null)
                {
                    catalog?.Release();
                    return;
                }
                if (catalog == null)
                {
                    Debug.LogError("[World] no effect catalog, effects are not drawn: " + handle.OperationException?.Message);
                    return;
                }
                _effectCatalog = catalog;
                EffectSystem.Catalog = catalog;
                ConfigureMapLife(catalog);
            };
        }

        // SPEC-0006 (T15.8, T17.10): os emissores, o clima e as nuvens usam os materiais e as texturas do catálogo de efeitos; a
        // Configure é o que põe o shader no build. Antes do catálogo eles usam materiais próprios e o disco macio.
        void ConfigureMapLife(EffectCatalog catalog)
        {
            _mapLifeMaterials?.Dispose();
            _mapLifeMaterials = new EffectMaterials(Effects);
            var textures = MapEmitters.CatalogTextures(catalog);
            MapEmitters.Configure(_mapLifeMaterials, textures);
            MapWeatherVolume.Configure(_mapLifeMaterials, textures);
            MapCloudField.ConfigureRuntime(_mapLifeMaterials, textures);
        }

        void OnMapEffectRequested(uint unitId, int effectId) => _presenter?.Life?.OnMapEffect(unitId, effectId);

        void OnNightChanged(bool night) => _presenter?.Life?.OnNightChanged(night);

        internal void Connect(INetworkClient client, NetworkFlow flow, IClock clock)
        {
            _flow = flow;
            _scenes = new MapSceneLoader();
            Clock = new ServerClock(clock);
            // Before this component listens: the session ends the old world first.
            Session = new WorldSession(client, flow, Clock, Settings);
            Session.UseOptions(Options);
            Session.MapEffectRequested += OnMapEffectRequested;
            Session.NightChanged += OnNightChanged;
            if (Combat != null)
            {
                Session.UseCombat(Combat);
                Session.Timeline.HitShown += OnHitShown;
            }
            else Debug.LogWarning("[World] no combat settings: blows are not shown");
            _flow.MapLoadRequested += OnMapLoadRequested;
            _flow.StateChanged += OnStateChanged;
        }

        // SPEC-0017 FR-5: o presenter só vem com o catálogo, por isso é lido na hora do número.
        void OnHitShown(uint target, int hit) => _presenter?.Sounds?.PlayHit(_presenter.ViewOf(target), hit);

        // The session does not wait for the catalog (D12): the model runs, and is shown when both are there.
        void LoadAssets() => AddressablesUnitAssetSource.LoadAsync((source, reason) =>
        {
            if (this == null)
            {
                source?.Dispose();
                return;
            }
            if (source == null)
            {
                Debug.LogError("[World] no sprite catalog, nothing is drawn: " + reason);
                return;
            }
            _ownsAssets = true;
            UseAssets(source);
        }, SpriteCatalogCategory.GroundItems);

        // SPEC-0015 FR-1, FR-13 (PLAN-0015 4.9): the data comes by Addressables; without it the model still runs.
        internal void LoadSkills()
        {
            if (Skills == null)
            {
                Debug.LogWarning("[World] no skill settings: skills are not shown");
                return;
            }
            _skillLoad = SkillDatabase.LoadAsync();
            _skillLoad.Completed += handle =>
            {
                var db = handle.Status == AsyncOperationStatus.Succeeded ? handle.Result : null;
                if (this == null)
                {
                    db?.Release();
                    return;
                }
                if (db == null)
                {
                    Debug.LogError("[World] no skill data, skills are not shown: " + handle.OperationException?.Message);
                    return;
                }
                _skillDb = db;
                UseSkillData(db, SoundSystem.Centre);
            };
        }

        /// <summary>The skill catalog is there: the session learns it and the view is wired when the presenter is too.</summary>
        internal void UseSkillData(SkillDatabase db, ISoundCentre sounds)
        {
            if (Session == null || Skills == null) return;
            Session.UseSkills(Skills, db, sounds);
            _skillsUsed = true;
            WireSkillView();
        }

        // Needs the skills in the session and the presenter, in either order (D12): effects, markers, bars, cursor.
        void WireSkillView()
        {
            if (!_skillsUsed || _presenter == null || Session?.SkillTimeline == null) return;
            var stage = new PresenterSkillStage(_presenter);
            _skillEffects?.Dispose();
            _skillEffects = new SkillEffectPlayer(transform, stage);
            Session.UseSkillView(_skillEffects, stage);
            // SPEC-0006 FR-16 (portais), FR-18 a FR-24 (clima, noite, fogos): fogo só toca se o id está na tabela de efeitos.
            var db = _skillDb;
            _presenter.Life = new MapLifeBinder(Session.SkillTimeline.Moments, () => Clock.Now, db != null ? id => db.TryGetEffect(id, out _) : null,
                effectDurationMs: db != null ? id => EffectDurationMs(db, id) : null);
            _presenter.Life.UseWeather(MapWeather, NightProfile, transform, () => UnitSystem.Camera);
            if (_map != null) _presenter.Life.OnMapLoaded(_map, _effectMarkers); // o mapa chegou antes das skills: o céu e os efeitos nascem agora
            var shader = Combat != null ? Combat.OverlayShader : null;
            _skillMarkers?.Dispose();
            _skillMarkers = null;
            if (shader != null)
            {
                if (_markerMaterial == null)
                    _markerMaterial = new Material(shader) { name = "Skill Unit Markers", mainTexture = Texture2D.whiteTexture, hideFlags = HideFlags.DontSave };
                _skillMarkers = new SkillUnitMarkers(transform, _markerMaterial, Skills, stage);
                _skillMarkers.Use(Session.SkillUnits, _skillDb);
            }
            if (_castBars == null) _castBars = gameObject.AddComponent<CastBarOverlay>();
            _castBars.Use(Session, _skillDb, HeadOf, shader, Skills.CastBars);
            var input = FindAnyObjectByType<OwnInput>();
            if (input != null && _skillDb != null)
            {
                int action = _skillDb != null ? (int)_skillDb.Constant(SkillConstantKey.TargetCursorAction).Number : -1;
                input.SkillCursor = new SkillCursor(input.Mouse, input.Cursor, Session.SkillTimeline.Moments, () => Clock.Now, action, Settings.AimGroundMarker ? _skillDb.CellMarkerEffect : -1);
            }
        }

        bool HeadOf(uint id, Camera camera, out Vector3 head) => UnitHeads.Of(_presenter, id, camera, out head);

        internal void UseAssets(AddressablesUnitAssetSource source)
        {
            _assets = source;
            var timeline = Session?.Timeline;
            if (timeline != null)
            {
                var types = new CatalogWeaponTypes(source);
                timeline.Weapons = types;
                timeline.Jobs = types;
            }
            UsePresenter(new WorldPresenter(new UnitLoader(source), UnitMaterial, transform, Settings) { Timeline = timeline });
        }

        internal void UsePresenter(WorldPresenter presenter)
        {
            _presenter = presenter;
            _effectEntities = presenter != null ? new PresenterEffectEntities(presenter) : null;
            if (presenter != null && presenter.Timeline == null) presenter.Timeline = Session?.Timeline;
            if (presenter != null) presenter.Sounds = new UnitSounds(SoundSystem.Centre, SoundSystem.UnitsCategory, SoundSystem.WeaponHits);
            if (presenter != null && Combat != null && Session != null)
            {
                if (_overlay == null) _overlay = gameObject.AddComponent<CombatOverlay>();
                _overlay.SpriteMaterial = UnitMaterial;
                _overlay.ShowMonsterHp = Options.Get(GameOption.MonsterHp);
                _overlay.Use(Session, presenter, Combat);
            }
            WireSkillView();
            if (_map != null) ShowMap();
        }

        // ---- map entry ----

        void OnMapLoadRequested()
        {
            LeaveMap();
            int load = ++_loads;
            MapName = MapSceneKeys.MapName(_flow.Context.Map.MapName.ToString());
            _scenes.Load(MapName, (result, root) =>
            {
                if (this == null || load != _loads || _flow.State != FlowState.LoadingMap) return;
                if (result == MapSceneLoader.Result.MissingScene) Debug.LogWarning($"[World] map '{MapName}' has no converted scene, or it is not registered (Tools/Ragnarok/Register Map Scenes): it is tracked but not shown");
                else if (result == MapSceneLoader.Result.Failed) Debug.LogWarning($"[World] the scene of map '{MapName}' could not be loaded: it is tracked but not shown");

                bool loaded = result == MapSceneLoader.Result.Loaded;
                CompleteMap(loaded ? root.Data : null, loaded ? root.GetComponentsInChildren<MapEffectMarker>(true) : null);
                _flow.MapLoaded();
            });
        }

        // Duração do efeito em ms quando todas as partes acabam sozinhas; 0 se alguma parte (fora o som) só acaba com o grupo (PLAN-0006 D41).
        static int EffectDurationMs(SkillDatabase db, int id)
        {
            if (!db.TryGetEffect(id, out var entry)) return 0;
            var parts = db.Parts(entry);
            int end = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts.Array[parts.Offset + i];
                if (part.Kind == EffectPartKind.Sound) continue;
                if (part.DurationMs <= 0) return 0;
                int copies = Mathf.Max(1, (int)part.Duplicates);
                end = Mathf.Max(end, part.DelayMs + (copies - 1) * Mathf.Max(0, part.DuplicateIntervalMs) + part.DurationMs);
            }
            return end;
        }

        // Fim do carregamento; mapa nulo: sem cena para mostrar.
        internal void CompleteMap(MapData map, IReadOnlyList<MapEffectMarker> effectMarkers = null)
        {
            _map = map;
            _effectMarkers = effectMarkers;
            if (_map != null) MapBackdrop.Apply(UnitSystem.Camera, _map.Settings); // fundo preto ou BG_Color (FR-34)
            if (_map != null) MapEmitters.Build(_map, transform); // emissores do effecttool (FR-29); o clima só nasce com pedido
            Session?.BeginMap(_map);
            // Depois do BeginMap: ele limpa os grupos de efeito do SkillTimeline, e o grupo dos efeitos do RSW nasce aqui (FR-17).
            if (_map != null) _presenter?.Life?.OnMapLoaded(_map, _effectMarkers); // céu do mapskydata (FR-30) e efeitos do RSW (FR-17)
            _mapReady = true;
            if (_map != null && _presenter != null) ShowMap();
            MapChanged?.Invoke(_map);
        }

        // The own character is on the screen before the first frame of the map (FR-12).
        void ShowMap()
        {
            _presenter.Map = _map;
            EffectSystem.Entities = _effectEntities; // pontas de entidade dos efeitos (SPEC-0012 FR-13)
            _presenter.Sync(Session.Model);
            FollowOwn();
            if (CameraRig != null) CameraRig.SnapToTarget();
        }

        void FollowOwn()
        {
            if (CameraRig == null || Session.Model == null) return;
            var own = _presenter.ViewOf(Session.Model.OwnId);
            CameraRig.Follow = own != null ? own.transform : null;
        }

        void LeaveMap()
        {
            if (CameraRig != null) CameraRig.Follow = null;
            _presenter?.ReleaseAll();
            _presenter?.Life?.Leave(); // SPEC-0006 FR-16, FR-18 a FR-24: portais, clima, noite e emissores acabam com o mapa
            MapEmitters.Clear();       // sem binder (skills ainda não carregadas) os emissores também saem
            if (_presenter != null) _presenter.Map = null;
            if (_overlay != null) _overlay.Clear();
            if (_castBars != null) _castBars.Clear();
            MapBackdrop.Reset(UnitSystem.Camera);
            _map = null;
            _effectMarkers = null;
            if (!_mapReady) return;
            _mapReady = false;
            MapChanged?.Invoke(null);
        }

        internal void OnStateChanged(FlowState state)
        {
            if (state == FlowState.LoadingMap || state == FlowState.InGame) return;
            LeaveMap();
            if (state != FlowState.ConnectingToMap) _presenter?.ForgetOwn();
            _loads++;
            // Between two map servers the scene stays: the new one may ask for the same.
            if (state == FlowState.ConnectingToMap) return;
            _scenes?.Unload();
            WorldLeft?.Invoke();
        }

        // ---- the frame ----

        void LateUpdate()
        {
            EffectSystem.Camera = UnitSystem.Camera; // os efeitos desenham com a câmera das unidades (SPEC-0012 FR-13)
            var model = Session?.Model;
            if (model == null)
            {
                Session?.Restart.Update(Clock.Now); // out of a map: closed
                return;
            }
            using var marker = UpdateMarker.Auto();
            uint now = Clock.Now;
            model.Advance(now);
            Session.Combat.Tick(now);         // SPEC-0011, PLAN-0011 §2
            using (SkillsMarker.Auto())
            {
                if (_skillsUsed)
                {
                    Session.SkillUse.Tick(now);
                    Session.SkillTimeline?.Advance(now); // before the combat one: the movement shows in the same frame
                }
            }
            Session.Timeline?.Advance(now);
            Session.Restart.Update(now);
            if (_presenter != null && _map != null)
            {
                _presenter.Sync(model);
                if (CameraRig != null && CameraRig.Follow == null) FollowOwn();
            }
            if (_skillsUsed)
            {
                using (SkillsMarker.Auto())
                {
                    _skillEffects?.Advance(now);
                    if (_map != null) _skillMarkers?.Refresh();
                }
            }
            if (_map != null) _presenter?.Life?.Tick(Time.deltaTime, UnitSystem.Camera, CameraRig != null ? CameraRig.Target : Vector3.zero, _map.CellSize);
        }

        void OnDestroy()
        {
            Options.Changed -= ApplyViewOptions;
            if (Session != null)
            {
                Session.MapEffectRequested -= OnMapEffectRequested;
                Session.NightChanged -= OnNightChanged;
            }
            _presenter?.Life?.Leave();
            MapEmitters.Configure(null, null);
            MapWeatherVolume.Configure(null, null);
            MapCloudField.ConfigureRuntime(null, null);
            _mapLifeMaterials?.Dispose();
            // O EffectSystem é dono do catálogo que recebe: tirar o nosso o libera (outro que o tenha trocado já o liberou).
            if (_effectCatalog != null && ReferenceEquals(EffectSystem.Catalog, _effectCatalog)) EffectSystem.Catalog = null;
            if (_effectEntities != null && ReferenceEquals(EffectSystem.Entities, _effectEntities)) EffectSystem.Entities = null;
            if (_flow != null)
            {
                _flow.MapLoadRequested -= OnMapLoadRequested;
                _flow.StateChanged -= OnStateChanged;
            }
            if (CameraRig != null) CameraRig.Follow = null;
            Session?.Dispose();
            _presenter?.Dispose();
            _scenes?.Dispose();
            _skillEffects?.Dispose();
            _skillMarkers?.Dispose();
            if (_markerMaterial != null) Destroy(_markerMaterial);
            _skillDb?.Release();
            if (_ownsAssets) _assets?.Dispose();
        }
    }
}
