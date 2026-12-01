using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-5, FR-10, plan 4.6, D15, D18. The contract consumers use to play and preload sound.
    public interface ISoundCentre : ISoundLookup
    {
        // Fire and forget (FR-5): one-shots, no handle; merged per frame and limited by the cue's copies (FR-6 (b), (c)).
        void PlayAt(SoundCue cue, Vector3 position, SoundCategory category = null, float volume = 1f);
        void PlayOn(SoundCue cue, Transform unit, SoundCategory category = null, float volume = 1f);
        void PlayUi(SoundCue cue, SoundCategory category = null, float volume = 1f);

        // Handle-bearing (FR-5): loops or sounds the caller must stop; never merged, not counted in the cue's copies.
        SoundHandle StartAt(SoundCue cue, Vector3 position, bool loop, SoundCategory category = null, float volume = 1f);
        SoundHandle StartOn(SoundCue cue, Transform unit, bool loop, SoundCategory category = null, float volume = 1f);
        SoundHandle StartUi(SoundCue cue, bool loop, SoundCategory category = null, float volume = 1f);
        void Stop(SoundHandle handle);
        bool IsPlaying(SoundHandle handle);

        PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = PreloadScope.Map);
        bool IsDone(PreloadHandle handle);
        Awaitable WaitAsync(PreloadHandle handle);
        void Release(PreloadHandle handle);
    }
}
