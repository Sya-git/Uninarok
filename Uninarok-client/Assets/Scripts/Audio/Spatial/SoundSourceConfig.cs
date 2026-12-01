using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-7, plan 4.8. The engine's own 3D sound settings of one source, from built curves.
    // Called once when the pool creates a source and once per source when the settings change; never per play.
    // Spread is never set (no effect on a mono clip, D9).
    public static class SoundSourceConfig
    {
        public static void Apply(AudioSource source, SoundSpatialCurves c)
        {
            source.minDistance = c.MinDistance;
            source.maxDistance = c.MaxDistance;
            source.rolloffMode = AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, c.Rolloff);
            source.SetCustomCurve(AudioSourceCurveType.SpatialBlend, c.Blend);
        }
    }
}
