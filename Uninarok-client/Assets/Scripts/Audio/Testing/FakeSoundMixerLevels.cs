using System.Collections.Generic;
using UnityEngine.Audio;

namespace Uninarok.Audio.Testing
{
    // SPEC-0013 FR-5, FR-10, plan 4.11. Records every write, in order; answers true.
    public sealed class FakeSoundMixerLevels : ISoundMixerLevels
    {
        public readonly List<(AudioMixer mixer, string parameter, float decibels)> Sets =
            new List<(AudioMixer mixer, string parameter, float decibels)>();

        public bool Set(AudioMixer mixer, string exposedParameter, float decibels)
        {
            Sets.Add((mixer, exposedParameter, decibels));
            return true;
        }
    }
}
