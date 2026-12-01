using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-7, FR-12, plan 4.8. Builds the engine's 3D settings from SoundSpatialData.
    public static class SoundSpatial
    {
        // r < p <= s, all positive, CellSize > 0 (written so that NaN fails).
        public static bool Validate(in SoundSpatialData d, out string reason)
        {
            if (!(d.CellSize > 0f))
            {
                reason = "cell size must be greater than 0 (is " + d.CellSize + ")";
                return false;
            }

            if (!(d.BothEarsRadiusCells > 0f) || !(d.FullPanCells > 0f) || !(d.SilentCells > 0f))
            {
                reason = "radius, full pan and silent distances must all be greater than 0";
                return false;
            }

            if (!(d.BothEarsRadiusCells < d.FullPanCells))
            {
                reason = "both-ears radius (" + d.BothEarsRadiusCells + ") must be less than full pan (" + d.FullPanCells + ")";
                return false;
            }

            if (!(d.FullPanCells <= d.SilentCells))
            {
                reason = "full pan (" + d.FullPanCells + ") must not exceed silent distance (" + d.SilentCells + ")";
                return false;
            }

            reason = null;
            return true;
        }

        // Invalid data: one warning, the defaults are used.
        public static SoundSpatialData OrDefaults(in SoundSpatialData d)
        {
            if (Validate(d, out string reason))
            {
                return d;
            }

            Debug.LogWarning("[Audio] invalid spatial settings (" + reason + "); using the defaults");
            return SoundSpatialData.Default;
        }

        // Allocates; called only on load or change.
        public static SoundSpatialCurves Build(in SoundSpatialData d)
        {
            float s = d.SilentCells;
            float r = d.BothEarsRadiusCells;
            float p = d.FullPanCells;
            float rn = r / s;
            float pn = p / s;

            var c = new SoundSpatialCurves
            {
                MinDistance = r * d.CellSize,
                MaxDistance = s * d.CellSize,
            };

            // Blend: shape keys [0, 1] -> [r/s, p/s], tangents x s / (p - r); (0,0) flat start, (1,1) flat end.
            AnimationCurve shape = UsableShape(d.BlendShape, 0f, 1f);
            var blend = new List<Keyframe>(shape.length + 2) { new Keyframe(0f, 0f, 0f, 0f) };
            float blendScale = s / (p - r);
            for (int i = 0; i < shape.length; i++)
            {
                Keyframe k = shape[i];
                float t = rn + k.time * (pn - rn);
                float v = k.value;
                if (i == 0)
                {
                    t = rn;
                    v = 0f;
                }
                else if (i == shape.length - 1)
                {
                    t = pn;
                    v = 1f;
                }

                blend.Add(new Keyframe(t, v, k.inTangent * blendScale, k.outTangent * blendScale));
            }

            Keyframe firstB = blend[1];
            firstB.inTangent = 0f;
            blend[1] = firstB;
            blend.Add(new Keyframe(1f, 1f, 0f, 0f));
            c.Blend = new AnimationCurve(blend.ToArray());

            // Rolloff: (0,1) flat to r/s, fall-off keys [0, 1] -> [r/s, 1], tangents x 1 / (1 - r/s), last forced to (1, 0).
            AnimationCurve fall = UsableShape(d.FallOff, 1f, 0f);
            var roll = new List<Keyframe>(fall.length + 1) { new Keyframe(0f, 1f, 0f, 0f) };
            float rollScale = 1f / (1f - rn);
            for (int i = 0; i < fall.length; i++)
            {
                Keyframe k = fall[i];
                float t = rn + k.time * (1f - rn);
                float v = k.value;
                float inT = k.inTangent * rollScale;
                if (i == 0)
                {
                    t = rn;
                    v = 1f;
                    inT = 0f;
                }
                else if (i == fall.length - 1)
                {
                    t = 1f;
                    v = 0f;
                }

                roll.Add(new Keyframe(t, v, inT, k.outTangent * rollScale));
            }

            Keyframe lastR = roll[roll.Count - 1];
            lastR.outTangent = 0f;
            roll[roll.Count - 1] = lastR;
            c.Rolloff = new AnimationCurve(roll.ToArray());
            return c;
        }

        public static float VolumeAt(SoundSpatialCurves c, float distanceUnits)
        {
            return c.Rolloff.Evaluate(distanceUnits / c.MaxDistance);
        }

        public static float BlendAt(SoundSpatialCurves c, float distanceUnits)
        {
            return c.Blend.Evaluate(distanceUnits / c.MaxDistance);
        }

        // A curve with fewer than two keys cannot be remapped: use a straight line from..to.
        static AnimationCurve UsableShape(AnimationCurve shape, float from, float to)
        {
            if (shape == null || shape.length < 2)
            {
                return AnimationCurve.Linear(0f, from, 1f, to);
            }

            return shape;
        }
    }
}
