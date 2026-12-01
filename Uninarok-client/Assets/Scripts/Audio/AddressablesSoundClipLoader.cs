using System;
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-11, plan 4.5. Stub until T4.7.
    public sealed class AddressablesSoundClipLoader : ISoundClipLoader
    {
        public void Load(SoundCue cue) => throw new NotImplementedException();

        public SoundLoadState State(SoundCue cue) => throw new NotImplementedException();

        public AudioClip Clip(SoundCue cue, int index) => throw new NotImplementedException();

        public void Unload(SoundCue cue) => throw new NotImplementedException();
    }
}
