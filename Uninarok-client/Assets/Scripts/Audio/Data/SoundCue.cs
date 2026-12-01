using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-11, FR-12, plan 4.1.
    [CreateAssetMenu(menuName = "Uninarok/Audio/Sound Cue")]
    public sealed class SoundCue : ScriptableObject
    {
        public AssetReferenceT<AudioClip>[] Clips;   // lazy: loading the cue loads no clip (FR-11)
        [Range(0f, 1f)] public float BaseVolume = 1f;
        [Range(0f, 0.5f)] public float PitchVariation;   // +/- fraction; 0.05 -> pitch in [0.95, 1.05]
        public SoundCategory Category;                   // generated: by folder rule (FR-11, FR-12)
        [Range(0, 256)] public int Priority = 128;       // engine scale, 0 most important; 128 = engine default
        [Min(1)] public int MaxCopies = 4;
    }
}
