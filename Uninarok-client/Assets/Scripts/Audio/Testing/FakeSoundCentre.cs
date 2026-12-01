using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Audio.Testing
{
    // SPEC-0013 FR-10, plan 4.11. Records every call in order; plays and loads nothing. Stub: implemented in T5.11.
    public sealed class FakeSoundCentre : ISoundCentre
    {
        public readonly List<SoundCall> Calls = new List<SoundCall>();
        public readonly Dictionary<string, SoundCue> Names = new Dictionary<string, SoundCue>(SoundKey.Comparer);
        public bool PreloadsDone = true;

        public void Clear() => throw new NotImplementedException();

        public bool TryResolve(string name, out SoundCue cue) => throw new NotImplementedException();

        public void PlayAt(SoundCue cue, Vector3 position, SoundCategory category = null, float volume = 1f) => throw new NotImplementedException();
        public void PlayOn(SoundCue cue, Transform unit, SoundCategory category = null, float volume = 1f) => throw new NotImplementedException();
        public void PlayUi(SoundCue cue, SoundCategory category = null, float volume = 1f) => throw new NotImplementedException();

        public SoundHandle StartAt(SoundCue cue, Vector3 position, bool loop, SoundCategory category = null, float volume = 1f) => throw new NotImplementedException();
        public SoundHandle StartOn(SoundCue cue, Transform unit, bool loop, SoundCategory category = null, float volume = 1f) => throw new NotImplementedException();
        public SoundHandle StartUi(SoundCue cue, bool loop, SoundCategory category = null, float volume = 1f) => throw new NotImplementedException();
        public void Stop(SoundHandle handle) => throw new NotImplementedException();
        public bool IsPlaying(SoundHandle handle) => throw new NotImplementedException();

        public PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = PreloadScope.Map) => throw new NotImplementedException();
        public bool IsDone(PreloadHandle handle) => throw new NotImplementedException();
        public Awaitable WaitAsync(PreloadHandle handle) => throw new NotImplementedException();
        public void Release(PreloadHandle handle) => throw new NotImplementedException();
    }
}
