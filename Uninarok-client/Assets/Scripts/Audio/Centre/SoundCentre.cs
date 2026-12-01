using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-5, FR-6, FR-11, FR-12, plan 4.6. Signatures only (T5.3); the bodies come with T5.4 to T5.6.
    public sealed class SoundCentre : ISoundCentre, IDisposable
    {
        public SoundCentre(SoundSettings settings, ISoundClipLoader loader, ISoundMixerLevels mixers, ISoundClock clock, Transform root, int randomSeed = 0)
        {
            throw new NotImplementedException();
        }

        public ISoundListenerSource Listener { get; set; }   // null: listener at the origin, yaw 0

        public float MasterVolume => throw new NotImplementedException();
        public void SetMasterVolume(float v) => throw new NotImplementedException();
        public float VolumeOf(SoundCategory c) => throw new NotImplementedException();
        public void SetCategoryVolume(SoundCategory c, float v) => throw new NotImplementedException();
        public AudioMixerGroup MasterGroup => throw new NotImplementedException();
        public event Action VolumesChanged { add => throw new NotImplementedException(); remove => throw new NotImplementedException(); }

        public void EndMapScope() => throw new NotImplementedException();
        public void Tick() => throw new NotImplementedException();
        public SoundCounters Counters => throw new NotImplementedException();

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

        public void Dispose() => throw new NotImplementedException();
    }
}
