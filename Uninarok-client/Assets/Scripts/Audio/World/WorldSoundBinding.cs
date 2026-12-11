using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Uninarok.Map;
using Uninarok.World.View;

namespace Uninarok.Audio.World
{
    // SPEC-0013 FR-4, FR-5, FR-7, plan 4.9, D14. Glue between the world and the sound centre, attached to the
    // WorldBootstrap GameObject at AfterSceneLoad (no scene edit). It is the centre's listener source (own character,
    // camera focus, camera yaw), ends the Map preload scope when the map ends, and checks the map's cell size once.
    // SPEC-0016 FR-2, FR-3, FR-4, FR-7, plano 4.5: também conduz a música e o som ambiente do mapa.
    [DisallowMultipleComponent]
    public sealed class WorldSoundBinding : MonoBehaviour, ISoundListenerSource
    {
        WorldBootstrap _world;
        SoundCentre _centre;       // null in a test that binds callbacks only
        Action _endMapScope;
        float _centreCellSize;
        bool _warnedCellSize;
        IMusicPlayer _music;       // nulo: o do SoundSystem
        IAmbientPlayer _ambient;   // idem
        readonly List<AmbientSource> _sources = new List<AmbientSource>();

        Transform _own;
        int _ownFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var world = FindAnyObjectByType<WorldBootstrap>();
            if (world != null) Attach(world);
        }

        // Does nothing when the game has no real centre (settings missing: the empty centre).
        internal static WorldSoundBinding Attach(WorldBootstrap world)
        {
            if (!(SoundSystem.Centre is SoundCentre centre)) return null;
            var go = world.gameObject;
            if (!go.TryGetComponent<WorldSoundBinding>(out var binding)) binding = go.AddComponent<WorldSoundBinding>();
            binding.Use(world, centre);
            return binding;
        }

        internal void Use(WorldBootstrap world, SoundCentre centre)
        {
            Unsubscribe();
            ClearListener();
            _centre = centre;
            Bind(world, centre.EndMapScope, centre.SpatialInForce.CellSize);
            centre.Listener = this;
        }

        IMusicPlayer Music => _music ?? SoundSystem.Music;

        IAmbientPlayer Ambient => _ambient ?? SoundSystem.Ambient;

        // The map hook alone, without a centre (tests).
        internal void Bind(WorldBootstrap world, Action endMapScope, float centreCellSize,
            IMusicPlayer music = null, IAmbientPlayer ambient = null)
        {
            Unsubscribe();
            _world = world;
            _endMapScope = endMapScope;
            _centreCellSize = centreCellSize;
            _ownFrame = -1;
            _music = music;
            _ambient = ambient;
            if (_world == null) return;
            _world.MapChanged += OnMapChanged;
            _world.WorldLeft += OnWorldLeft;
        }

        internal void OnMapChanged(MapData map)
        {
            if (_world != null && _world.MapReady)
            {
                Music.EnterMap(_world.MapName);
                if (map != null) BeginAmbient();   // sem cena: só a música
            }
            else
            {
                Music.LeaveMap();
                Ambient.End();
            }

            if (map == null)
            {
                _endMapScope?.Invoke();
                return;
            }
            if (_warnedCellSize || Mathf.Approximately(map.CellSize, _centreCellSize)) return;
            _warnedCellSize = true;
            Debug.LogWarning($"[Audio] map '{map.MapName}' has cell size {map.CellSize} but the sound settings use {_centreCellSize}; the settings value stays in force");
        }

        void OnWorldLeft()
        {
            Music.CloseSession();
            Ambient.End();
        }

        // Os marcadores estão sob os objetos raiz da cena ativa, que é a do mapa.
        void BeginAmbient()
        {
            _sources.Clear();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var m in root.GetComponentsInChildren<MapSoundMarker>())
                    _sources.Add(new AmbientSource(m.file, m.transform.position, m.volume, m.range, m.interval));
            Ambient.Begin(_sources);
        }

        // ---- ISoundListenerSource ----

        public bool TryGetOwnGround(out Vector3 position)
        {
            var own = OwnCharacter;
            position = own != null ? own.position : default;
            return own != null;
        }

        public Vector3 CameraFocus => _world != null && _world.CameraRig != null ? _world.CameraRig.Target : Vector3.zero;

        public float CameraYaw => _world != null && _world.CameraRig != null ? _world.CameraRig.Yaw : 0f;

        // The own view, looked up once per frame.
        public Transform OwnCharacter
        {
            get
            {
                int frame = Time.frameCount;
                if (frame == _ownFrame) return _own;
                _ownFrame = frame;
                _own = null;
                var presenter = _world != null ? _world.Presenter : null;
                var model = _world != null && _world.Session != null ? _world.Session.Model : null;
                if (presenter != null && model != null)
                {
                    var view = presenter.ViewOf(model.OwnId);
                    if (view != null) _own = view.transform;
                }
                return _own;
            }
        }

        void Unsubscribe()
        {
            if (_world == null) return;
            _world.MapChanged -= OnMapChanged;
            _world.WorldLeft -= OnWorldLeft;
        }

        void ClearListener()
        {
            if (_centre != null && ReferenceEquals(_centre.Listener, this)) _centre.Listener = null;
        }

        void OnDestroy()
        {
            Unsubscribe();
            ClearListener();
        }
    }
}
