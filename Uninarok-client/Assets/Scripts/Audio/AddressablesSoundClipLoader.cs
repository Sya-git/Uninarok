using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-11, plan 4.5. One Addressables handle per clip of a cue, owned here;
    // the centre table owns the reference count and calls Load/Unload once per cue.
    public sealed class AddressablesSoundClipLoader : ISoundClipLoader
    {
        sealed class Held
        {
            public AsyncOperationHandle<AudioClip>[] Handles;
            public bool SafetyNetCalled;   // LoadAudioData() at most once per load
        }

        readonly Dictionary<SoundCue, Held> _held = new Dictionary<SoundCue, Held>();
        readonly HashSet<SoundCue> _warned = new HashSet<SoundCue>();

        public void Load(SoundCue cue)
        {
            if (cue == null || cue.Clips == null || _held.ContainsKey(cue)) return;
            var handles = new AsyncOperationHandle<AudioClip>[cue.Clips.Length];
            for (int i = 0; i < handles.Length; i++)
                handles[i] = Addressables.LoadAssetAsync<AudioClip>(cue.Clips[i].RuntimeKey);
            _held[cue] = new Held { Handles = handles };
        }

        public SoundLoadState State(SoundCue cue)
        {
            if (cue == null || !_held.TryGetValue(cue, out var held)) return SoundLoadState.Unloaded;
            var handles = held.Handles;
            bool loading = false;
            for (int i = 0; i < handles.Length; i++)
            {
                var handle = handles[i];
                if (!handle.IsValid()) return SoundLoadState.Unloaded;
                if (!handle.IsDone) { loading = true; continue; }
                if (handle.Status != AsyncOperationStatus.Succeeded) return Fail(cue, "load failed");
                var clip = handle.Result;
                if (clip == null) return SoundLoadState.Unloaded;   // destroyed (bundle unloaded)
                switch (clip.loadState)
                {
                    case AudioDataLoadState.Loaded:
                        break;
                    case AudioDataLoadState.Loading:
                        loading = true;
                        break;
                    case AudioDataLoadState.Failed:
                        return Fail(cue, "clip data failed to load");
                    default:   // Unloaded: safety net, once per load
                        if (!held.SafetyNetCalled)
                        {
                            held.SafetyNetCalled = true;
                            clip.LoadAudioData();
                        }
                        loading = true;
                        break;
                }
            }
            return loading ? SoundLoadState.Loading : SoundLoadState.Ready;
        }

        public AudioClip Clip(SoundCue cue, int index)
        {
            if (cue == null || !_held.TryGetValue(cue, out var held)) return null;
            if (index < 0 || index >= held.Handles.Length) return null;
            var handle = held.Handles[index];
            if (!handle.IsValid() || !handle.IsDone || handle.Status != AsyncOperationStatus.Succeeded) return null;
            return handle.Result;
        }

        public void Unload(SoundCue cue)
        {
            if (cue == null || !_held.TryGetValue(cue, out var held)) return;
            for (int i = 0; i < held.Handles.Length; i++)
            {
                if (held.Handles[i].IsValid()) Addressables.Release(held.Handles[i]);
                held.Handles[i] = default;
            }
            _held.Remove(cue);
        }

        SoundLoadState Fail(SoundCue cue, string reason)
        {
            if (_warned.Add(cue)) Debug.LogWarning("[Audio] cue '" + cue.name + "': " + reason);
            return SoundLoadState.Failed;
        }
    }
}
