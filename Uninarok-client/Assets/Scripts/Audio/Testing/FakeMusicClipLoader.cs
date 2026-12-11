using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Uninarok.Audio.Testing
{
    // SPEC-0016 FR-1, plano 6. Não lê nada do disco: a faixa fica Loading até o atraso (padrão 0) passar no relógio.
    public sealed class FakeMusicClipLoader : IMusicClipLoader
    {
        sealed class Entry
        {
            public double StartedAt;
            public AudioClip Clip;
        }

        readonly ISoundClock _clock;
        readonly Dictionary<AssetReferenceT<AudioClip>, Entry> _held = new Dictionary<AssetReferenceT<AudioClip>, Entry>();
        readonly Dictionary<AssetReferenceT<AudioClip>, double> _delays = new Dictionary<AssetReferenceT<AudioClip>, double>();
        readonly HashSet<AssetReferenceT<AudioClip>> _failing = new HashSet<AssetReferenceT<AudioClip>>();
        readonly Dictionary<AssetReferenceT<AudioClip>, int> _loadCounts = new Dictionary<AssetReferenceT<AudioClip>, int>();
        readonly Dictionary<AssetReferenceT<AudioClip>, int> _releaseCounts = new Dictionary<AssetReferenceT<AudioClip>, int>();

        public FakeMusicClipLoader(ISoundClock clock)
        {
            _clock = clock;
        }

        public int HeldCount => _held.Count;
        public int TotalLoads { get; private set; }

        public void SetDelay(AssetReferenceT<AudioClip> track, double seconds) => _delays[track] = seconds;

        public void SetFails(AssetReferenceT<AudioClip> track) => _failing.Add(track);

        public int LoadCount(AssetReferenceT<AudioClip> track) => _loadCounts.TryGetValue(track, out var n) ? n : 0;

        public int ReleaseCount(AssetReferenceT<AudioClip> track) => _releaseCounts.TryGetValue(track, out var n) ? n : 0;

        public void Load(AssetReferenceT<AudioClip> track)
        {
            if (_held.ContainsKey(track)) return;
            _held[track] = new Entry
            {
                StartedAt = _clock.NowSeconds,
                Clip = AudioClip.Create("music#" + TotalLoads, 64, 1, 8000, false),
            };
            _loadCounts[track] = LoadCount(track) + 1;
            TotalLoads++;
        }

        public SoundLoadState State(AssetReferenceT<AudioClip> track)
        {
            if (!_held.TryGetValue(track, out var entry)) return SoundLoadState.Unloaded;
            _delays.TryGetValue(track, out var delay);
            if (_clock.NowSeconds - entry.StartedAt < delay) return SoundLoadState.Loading;
            return _failing.Contains(track) ? SoundLoadState.Failed : SoundLoadState.Ready;
        }

        public AudioClip Clip(AssetReferenceT<AudioClip> track)
        {
            return State(track) == SoundLoadState.Ready ? _held[track].Clip : null;
        }

        public void Release(AssetReferenceT<AudioClip> track)
        {
            if (!_held.TryGetValue(track, out var entry)) return;
            if (entry.Clip != null) Object.DestroyImmediate(entry.Clip);
            _held.Remove(track);
            _releaseCounts[track] = ReleaseCount(track) + 1;
        }
    }
}
