using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-5, FR-12, plan 4.7. The game's ISoundMixerLevels: AudioMixer.SetFloat; one warning per
    // mixer and parameter when the parameter is not exposed. (SetFloat returns false in edit mode, so the
    // adapter itself is covered by an editor PlayMode test, not offline.)
    public sealed class AudioMixerLevels : ISoundMixerLevels
    {
        private readonly HashSet<(AudioMixer mixer, string parameter)> _warned = new HashSet<(AudioMixer, string)>();

        public bool Set(AudioMixer mixer, string exposedParameter, float decibels)
        {
            if (mixer == null || string.IsNullOrEmpty(exposedParameter)) return false;
            if (mixer.SetFloat(exposedParameter, decibels)) return true;
            if (_warned.Add((mixer, exposedParameter)))
                Debug.LogWarning("[Audio] mixer '" + mixer.name + "' has no exposed parameter '" + exposedParameter + "'");
            return false;
        }
    }
}
