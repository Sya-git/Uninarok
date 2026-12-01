using UnityEngine.Audio;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-5, FR-12, plan 4.7. Writes an exposed mixer parameter in dB.
    public interface ISoundMixerLevels
    {
        // false: the parameter is not exposed on the mixer.
        bool Set(AudioMixer mixer, string exposedParameter, float decibels);
    }
}
