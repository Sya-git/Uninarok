using UnityEngine;
using UnityEngine.Audio;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-5, plan 4.1.
    [CreateAssetMenu(menuName = "Uninarok/Audio/Sound Category")]
    public sealed class SoundCategory : ScriptableObject
    {
        public string Id;                 // "effects", "units", "ui"; /volume matches Id, case-insensitive
        public AudioMixerGroup Output;    // the category mixer's Master group; every source of the category routes here (FR-5)
        public string VolumeParameter;    // exposed parameter of Output.audioMixer: "EffectsVolume", "UnitsVolume", "UiVolume"
    }
}
