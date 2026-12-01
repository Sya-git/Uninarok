using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Audio.Testing
{
    // SPEC-0013 FR-4, FR-10, plan 4.11. Loads nothing from disk: a cue is Loading until its delay
    // (default 0) has passed on the clock, then Ready; clips come from AudioClip.Create.
    public sealed class FakeSoundClipLoader : ISoundClipLoader
    {
        sealed class Entry
        {
            public double StartedAt;
            public AudioClip[] Clips;
        }

        readonly ISoundClock _clock;
        readonly Dictionary<SoundCue, Entry> _loaded = new Dictionary<SoundCue, Entry>();
        readonly Dictionary<SoundCue, double> _delays = new Dictionary<SoundCue, double>();
        readonly Dictionary<SoundCue, int> _loadCounts = new Dictionary<SoundCue, int>();
        readonly Dictionary<SoundCue, int> _unloadCounts = new Dictionary<SoundCue, int>();

        public FakeSoundClipLoader(ISoundClock clock)
        {
            _clock = clock;
        }

        public void SetDelay(SoundCue cue, double seconds) => _delays[cue] = seconds;

        public int LoadCount(SoundCue cue) => _loadCounts.TryGetValue(cue, out var n) ? n : 0;

        public int UnloadCount(SoundCue cue) => _unloadCounts.TryGetValue(cue, out var n) ? n : 0;

        public void Load(SoundCue cue)
        {
            if (_loaded.ContainsKey(cue)) return;   // like the real loader: a held cue is not loaded twice
            int count = cue.Clips != null && cue.Clips.Length > 0 ? cue.Clips.Length : 1;
            var clips = new AudioClip[count];
            for (int i = 0; i < count; i++)
                clips[i] = AudioClip.Create(cue.name + "#" + i, 64, 1, 8000, false);
            _loaded[cue] = new Entry { StartedAt = _clock.NowSeconds, Clips = clips };
            _loadCounts[cue] = LoadCount(cue) + 1;
        }

        public SoundLoadState State(SoundCue cue)
        {
            if (!_loaded.TryGetValue(cue, out var entry)) return SoundLoadState.Unloaded;
            _delays.TryGetValue(cue, out var delay);
            return _clock.NowSeconds - entry.StartedAt >= delay ? SoundLoadState.Ready : SoundLoadState.Loading;
        }

        public AudioClip Clip(SoundCue cue, int index)
        {
            return _loaded.TryGetValue(cue, out var entry) && index >= 0 && index < entry.Clips.Length
                ? entry.Clips[index]
                : null;
        }

        public void Unload(SoundCue cue)
        {
            if (!_loaded.TryGetValue(cue, out var entry)) return;
            for (int i = 0; i < entry.Clips.Length; i++)
                if (entry.Clips[i] != null) Object.DestroyImmediate(entry.Clips[i]);
            _loaded.Remove(cue);
            _unloadCounts[cue] = UnloadCount(cue) + 1;
        }
    }
}
