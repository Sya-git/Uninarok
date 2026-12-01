using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Audio.Testing
{
    // SPEC-0013 FR-10, plan 4.11. Records every call in order; plays and loads nothing, needs no audio, scene or clip.
    public sealed class FakeSoundCentre : ISoundCentre
    {
        public readonly List<SoundCall> Calls = new List<SoundCall>();
        public readonly Dictionary<string, SoundCue> Names = new Dictionary<string, SoundCue>(SoundKey.Comparer);
        public bool PreloadsDone = true;

        readonly HashSet<SoundHandle> _playing = new HashSet<SoundHandle>();
        int _nextSound;
        int _nextPreload;

        public void Clear() => Calls.Clear();

        public bool TryResolve(string name, out SoundCue cue)
        {
            if (name != null && Names.TryGetValue(name, out cue)) return true;
            cue = null;
            return false;
        }

        static SoundCategory Resolve(SoundCue cue, SoundCategory category) => category != null ? category : (cue != null ? cue.Category : null);

        public void PlayAt(SoundCue cue, Vector3 position, SoundCategory category = null, float volume = 1f)
            => Calls.Add(new SoundCall(SoundCallKind.PlayAt, cue, Resolve(cue, category), position: position, volume: volume));

        public void PlayOn(SoundCue cue, Transform unit, SoundCategory category = null, float volume = 1f)
            => Calls.Add(new SoundCall(SoundCallKind.PlayOn, cue, Resolve(cue, category), unit: unit, volume: volume));

        public void PlayUi(SoundCue cue, SoundCategory category = null, float volume = 1f)
            => Calls.Add(new SoundCall(SoundCallKind.PlayUi, cue, Resolve(cue, category), volume: volume));

        public SoundHandle StartAt(SoundCue cue, Vector3 position, bool loop, SoundCategory category = null, float volume = 1f)
            => Start(new SoundCall(SoundCallKind.StartAt, cue, Resolve(cue, category), position: position, volume: volume, hasHandle: true, loop: loop, handle: NewHandle()));

        public SoundHandle StartOn(SoundCue cue, Transform unit, bool loop, SoundCategory category = null, float volume = 1f)
            => Start(new SoundCall(SoundCallKind.StartOn, cue, Resolve(cue, category), unit: unit, volume: volume, hasHandle: true, loop: loop, handle: NewHandle()));

        public SoundHandle StartUi(SoundCue cue, bool loop, SoundCategory category = null, float volume = 1f)
            => Start(new SoundCall(SoundCallKind.StartUi, cue, Resolve(cue, category), volume: volume, hasHandle: true, loop: loop, handle: NewHandle()));

        SoundHandle NewHandle() => new SoundHandle(_nextSound++, 1);

        SoundHandle Start(SoundCall call)
        {
            Calls.Add(call);
            _playing.Add(call.Handle);
            return call.Handle;
        }

        public void Stop(SoundHandle handle)
        {
            Calls.Add(new SoundCall(SoundCallKind.Stop, hasHandle: true, handle: handle));
            _playing.Remove(handle);
        }

        public bool IsPlaying(SoundHandle handle) => _playing.Contains(handle);

        public PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = PreloadScope.Map)
        {
            var copy = new SoundCue[cues != null ? cues.Count : 0];
            for (int i = 0; i < copy.Length; i++) copy[i] = cues[i];
            var handle = new PreloadHandle(_nextPreload++, 1);
            Calls.Add(new SoundCall(SoundCallKind.Preload, preload: handle, scope: scope, cues: copy));
            return handle;
        }

        public bool IsDone(PreloadHandle handle) => PreloadsDone;

        public Awaitable WaitAsync(PreloadHandle handle)
        {
            var source = new AwaitableCompletionSource();
            if (PreloadsDone) source.SetResult();
            return source.Awaitable;
        }

        public void Release(PreloadHandle handle)
            => Calls.Add(new SoundCall(SoundCallKind.Release, preload: handle));
    }
}
