using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-7, plan 4.8. The built spatial settings of one SoundSpatialData.
    public sealed class SoundSpatialCurves
    {
        public float MinDistance, MaxDistance;     // engine units
        public AnimationCurve Rolloff, Blend;      // x = distance / MaxDistance; Blend y 0 (2D) .. 1 (3D)
    }
}
