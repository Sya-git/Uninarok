using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Uninarok.Audio
{
    // SPEC-0016 FR-7, FR-8, plano 4.4, D4, D5, D10. Uma AudioSource por fonte do mapa, repetida pelo relógio.
    // Rolloff, mistura espacial e prioridade vêm do prefab; o volume do jogador fica no mixer (categoria ambiente).
    // Só na thread principal; o tick não aloca.
    public sealed class AmbientPlayer : IAmbientPlayer, IDisposable
    {
        const int MaxPooled = 256;

        struct Emitter
        {
            public SoundCue Cue;
            public AudioSource Source;
            public float Interval;
            public double Next;      // próximo Play, válido só com Scheduled
            public bool Scheduled;   // o clipe já carregou e o atraso inicial foi sorteado
            public int Plays;
        }

        readonly SoundCategory _category;
        readonly SoundCentre _centre;
        readonly ISoundClock _clock;
        readonly System.Random _random;
        readonly float _startDelayMax;
        readonly ObjectPool<AudioSource> _pool;
        readonly List<Emitter> _emitters = new List<Emitter>();
        readonly List<SoundCue> _cues = new List<SoundCue>();
        PreloadHandle _preload;
        bool _disposed;

        public AmbientPlayer(SoundCategory category, AudioSource sourcePrefab, SoundCentre centre, ISoundClock clock,
            Transform root, System.Random random, float startDelayMax = 4f)
        {
            _category = category != null ? category : throw new ArgumentNullException(nameof(category));
            if (sourcePrefab == null) throw new ArgumentNullException(nameof(sourcePrefab));
            _centre = centre ?? throw new ArgumentNullException(nameof(centre));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _startDelayMax = Mathf.Max(0f, startDelayMax);

            _pool = new ObjectPool<AudioSource>(
                createFunc: () =>
                {
                    var s = Object.Instantiate(sourcePrefab, root);
                    s.name = "Ambient";
                    return s;
                },
                actionOnGet: s => s.gameObject.SetActive(true),
                actionOnRelease: s =>
                {
                    s.Stop();
                    s.clip = null;
                    s.gameObject.SetActive(false);
                },
                actionOnDestroy: s =>
                {
                    if (s == null) return;
                    if (Application.isPlaying) Object.Destroy(s.gameObject);
                    else Object.DestroyImmediate(s.gameObject);   // edit mode (testes)
                },
                collectionCheck: false,
                defaultCapacity: 16,
                maxSize: MaxPooled);
        }

        internal int SourceCount => _emitters.Count;
        internal AudioSource SourceAt(int index) => _emitters[index].Source;
        internal int PlayCount(int index) => _emitters[index].Plays;   // isPlaying não é testável sem dispositivo (D4)

        public float Volume
        {
            get => _centre.VolumeOf(_category);
            set => _centre.SetCategoryVolume(_category, value);
        }

        public void Begin(IReadOnlyList<AmbientSource> sources)
        {
            if (_disposed) return;
            End();
            int count = sources != null ? sources.Count : 0;
            for (int i = 0; i < count; i++)
            {
                var data = sources[i];
                if (!_centre.TryResolve(data.File, out var cue)) continue;   // o catálogo já avisou

                var source = _pool.Get();
                source.outputAudioMixerGroup = _category.Output;
                source.transform.position = new Vector3(data.Position.x, 0f, data.Position.z);
                source.maxDistance = data.Range;
                source.volume = Mathf.Clamp01(data.Volume * cue.BaseVolume);

                _emitters.Add(new Emitter { Cue = cue, Source = source, Interval = Mathf.Max(0f, data.Interval) });
                _cues.Add(cue);
            }
            if (_cues.Count > 0) _preload = _centre.Preload(_cues, PreloadScope.Session);
        }

        public void End()
        {
            for (int i = 0; i < _emitters.Count; i++)
                if (_emitters[i].Source != null) _pool.Release(_emitters[i].Source);
            _emitters.Clear();
            _cues.Clear();
            _centre.Release(_preload);
            _preload = default;
        }

        public void Tick()
        {
            if (_disposed) return;
            double now = _clock.NowSeconds;
            for (int i = 0; i < _emitters.Count; i++)
            {
                var e = _emitters[i];
                if (e.Source == null) continue;   // destruída com a raiz
                if (!e.Scheduled)
                {
                    if (!_centre.TryGetClip(e.Cue, out var clip)) continue;
                    e.Source.clip = clip;
                    e.Next = now + _random.NextDouble() * _startDelayMax;
                    e.Scheduled = true;
                }
                if (now >= e.Next)
                {
                    e.Source.Play();
                    e.Plays++;
                    e.Next = now + e.Source.clip.length + e.Interval;
                }
                _emitters[i] = e;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            End();
            _disposed = true;
            _pool.Clear();
        }
    }
}
