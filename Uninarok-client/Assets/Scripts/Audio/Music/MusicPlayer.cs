using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace Uninarok.Audio
{
    // SPEC-0016 FR-1, FR-2, FR-3, FR-4, FR-6, plano 4.3, D1. Uma única AudioSource em loop: duas faixas nunca soam
    // juntas. O volume do jogador fica no mixer (categoria música); o da fonte é o da faixa, atenuado pelo fade.
    // Só na thread principal; o tick não aloca.
    public sealed class MusicPlayer : IMusicPlayer, IDisposable
    {
        const int None = -1;
        const float MaxStep = 0.1f;   // limite do dt, para o carregamento não pular o fade

        readonly MusicTable _table;
        readonly SoundCategory _category;
        readonly SoundCentre _centre;
        readonly IMusicClipLoader _loader;
        readonly ISoundClock _clock;
        readonly Func<bool> _isFocused;
        readonly float _fadeSeconds;
        readonly AudioSource _source;

        string _map;
        int _wanted = None;      // faixa desejada
        int _playing = None;     // faixa na fonte
        int _requested = None;   // faixa pedida ao loader que ainda não está na fonte
        bool _hold;              // carregando um mapa
        bool _dip;               // completa o fade out de uma troca de mapa
        bool _stopped;
        bool _enabled = true;
        float _gain;
        double _lastTick;
        bool _ticked;
        bool _disposed;

        public MusicPlayer(MusicTable table, SoundCategory category, AudioSource sourcePrefab, SoundCentre centre,
            IMusicClipLoader loader, ISoundClock clock, Transform root, float fadeSeconds = 0.5f,
            bool muteWhenUnfocused = false, Func<bool> isFocused = null)
        {
            _table = table != null ? table : throw new ArgumentNullException(nameof(table));
            _category = category != null ? category : throw new ArgumentNullException(nameof(category));
            if (sourcePrefab == null) throw new ArgumentNullException(nameof(sourcePrefab));
            _centre = centre ?? throw new ArgumentNullException(nameof(centre));
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _fadeSeconds = fadeSeconds;
            _isFocused = isFocused ?? ApplicationFocused;
            MuteWhenUnfocused = muteWhenUnfocused;

            _source = Object.Instantiate(sourcePrefab, root);
            _source.name = "Music";
            _source.playOnAwake = false;
            _source.loop = true;
            _source.priority = 0;
            _source.volume = 0f;
            _source.outputAudioMixerGroup = category.Output;
        }

        internal AudioSource Source => _source;
        internal MusicTable Table => _table;
        internal int StartCount { get; private set; }   // quantas vezes a fonte começou uma faixa do início

        public string CurrentTrack => _playing != None ? _table.Tracks[_playing].File : null;

        public float Volume
        {
            get => _centre.VolumeOf(_category);
            set => _centre.SetCategoryVolume(_category, value);
        }

        public bool MuteWhenUnfocused { get; set; }

        // SPEC-0022 FR-19, plano 4.9: desligar para na hora. Os pedidos (mapa, login) seguem anotados em _wanted e
        // nada carrega nem toca até ligar de novo.
        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                SyncRequest();
                if (!value) DropPlaying();
            }
        }

        // A faixa que deve soar agora.
        int Target => _enabled ? _wanted : None;

        public bool PlayTrack(string nameOrNumber)
        {
            if (!_table.TryResolve(nameOrNumber, out int track)) return false;
            _stopped = false;
            _hold = false;
            Want(track);
            return true;
        }

        public void Play()
        {
            _stopped = false;
            if (_map == null) return;
            Rewind();
            Want(MapTrack());
        }

        public void Stop()
        {
            _stopped = true;
            _dip = false;
            Want(None);
            DropPlaying();
        }

        public void EnterMap(string mapName)
        {
            _hold = false;
            if (string.Equals(_map, mapName, StringComparison.OrdinalIgnoreCase)) return;
            _map = mapName;
            _dip = true;   // mesmo com a mesma faixa há fade out e fade in (FR-3)
            if (!_stopped) Want(MapTrack());
        }

        public void LeaveMap()
        {
            _hold = true;
        }

        public void CloseSession()
        {
            if (_map == null && !_hold) return;
            _map = null;
            _hold = false;
            Want(None);   // fade out; para e libera no ganho 0
        }

        public void Tick()
        {
            if (_disposed) return;
            double now = _clock.NowSeconds;
            float dt = _ticked ? Mathf.Clamp((float)(now - _lastTick), 0f, MaxStep) : 0f;
            _lastTick = now;
            _ticked = true;

            DropFailedLoad();

            float target = _hold || _dip || Target != _playing ? 0f : 1f;
            _gain = _fadeSeconds > 0f ? Mathf.MoveTowards(_gain, target, dt / _fadeSeconds) : target;
            if (_playing == None) _gain = 0f;
            if (_gain <= 0f)
            {
                _dip = false;
                if (Target != _playing) TrySwap();
            }

            bool muted = MuteWhenUnfocused && !_isFocused();
            _source.volume = _playing == None || muted ? 0f : _table.Tracks[_playing].Volume * _gain;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _wanted = None;
            SyncRequest();
            DropPlaying();
            _disposed = true;
            if (_source == null) return;   // a raiz já foi destruída
            if (Application.isPlaying) Object.Destroy(_source.gameObject);
            else Object.DestroyImmediate(_source.gameObject);
        }

        static bool ApplicationFocused() => Application.isFocused;

        AssetReferenceT<AudioClip> Reference(int track) => _table.Tracks[track].Clip;

        // Faixa do mapa atual; um aviso por pedido quando o mapa não tem faixa (FR-1).
        int MapTrack()
        {
            if (_table.TryForMap(_map, out int track)) return track;
            Debug.LogWarning("[Audio] map '" + _map + "' has no music track");
            return None;
        }

        void Want(int track)
        {
            _wanted = track;
            SyncRequest();
        }

        // Pede a faixa desejada e libera a carga que deixou de ser desejada.
        void SyncRequest()
        {
            if (_disposed) return;
            int needed = Target != _playing ? Target : None;
            if (needed == _requested) return;
            if (_requested != None) _loader.Release(Reference(_requested));
            _requested = needed;
            if (needed != None) _loader.Load(Reference(needed));
        }

        // Carga falha: um aviso e silêncio.
        void DropFailedLoad()
        {
            if (_requested == None || _loader.State(Reference(_requested)) != SoundLoadState.Failed) return;
            Debug.LogWarning("[Audio] music track '" + _table.Tracks[_requested].File + "' failed to load");
            Want(None);
        }

        // Só no ganho 0: troca quando o clipe estiver pronto; até lá a faixa anterior segue muda.
        void TrySwap()
        {
            int next = Target;
            if (next != None && _loader.State(Reference(next)) != SoundLoadState.Ready) return;
            DropPlaying();
            if (next == None) return;
            _playing = next;
            _requested = None;   // a carga agora pertence à fonte
            _source.clip = _loader.Clip(Reference(_playing));
            _source.volume = 0f;
            _source.Play();
            StartCount++;
        }

        void DropPlaying()
        {
            if (_playing == None) return;
            EmptySource();
            _loader.Release(Reference(_playing));
            _playing = None;
        }

        // Para a fonte sem soltar o clipe, para que ele possa voltar do início.
        void Rewind()
        {
            if (_playing == None) return;
            EmptySource();
            if (_requested != None) _loader.Release(Reference(_requested));
            _requested = _playing;
            _playing = None;
        }

        void EmptySource()
        {
            _gain = 0f;
            if (_source == null) return;
            _source.Stop();
            _source.clip = null;
            _source.volume = 0f;
        }
    }
}
