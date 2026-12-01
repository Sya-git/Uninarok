using UnityEngine;

namespace Uninarok.Audio
{
    public enum SoundLoadState : byte { Unloaded, Loading, Ready, Failed }

    // SPEC-0013 FR-4, plan 4.5. Loads the clips of a cue; the centre table owns the reference count.
    public interface ISoundClipLoader
    {
        void Load(SoundCue cue);                    // starts every clip of the cue; never blocks
        SoundLoadState State(SoundCue cue);         // polled; allocation-free; Ready only while every clip is still loaded
        AudioClip Clip(SoundCue cue, int index);    // valid when Ready
        void Unload(SoundCue cue);
    }
}
