#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-8 (6), plan 4.6 and 4.10. One playing voice as the F8 list shows it. Dev only.
    public struct SoundDebugInfo
    {
        public string CueName;
        public string Category;            // the category's Id
        public string Place;               // "point", "unit" or "ui"
        public string UnitName;            // Place "unit": the followed transform's name, else null
        public float DistanceCells;        // ground distance from the listener, in cells (0 for ui)
        public float GivenVolume;
        public float VolumeAtDistance;     // SoundSpatial.VolumeAt on the curves in force (1 for ui)
        public float BlendAtDistance;      // SoundSpatial.BlendAt on the curves in force (0 for ui)
        public float SourceBlend;          // the source's own spatial blend read back at that distance
        public float MinDistance;          // the source's engine settings
        public float MaxDistance;
        public AudioRolloffMode Rolloff;
        public int Priority;
        public bool IsVirtual;
        public bool FireAndForget;         // false: handle-bearing
        public bool Loop;
        public float AgeSeconds;
    }
}
#endif
