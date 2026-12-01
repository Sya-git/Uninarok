using System;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-7, FR-12, plan 4.8. Stub until T3.2.
    public static class SoundSpatial
    {
        public static bool Validate(in SoundSpatialData d, out string reason)
        {
            throw new NotImplementedException();
        }

        public static SoundSpatialData OrDefaults(in SoundSpatialData d)
        {
            throw new NotImplementedException();
        }

        public static SoundSpatialCurves Build(in SoundSpatialData d)
        {
            throw new NotImplementedException();
        }

        public static float VolumeAt(SoundSpatialCurves c, float distanceUnits)
        {
            throw new NotImplementedException();
        }

        public static float BlendAt(SoundSpatialCurves c, float distanceUnits)
        {
            throw new NotImplementedException();
        }
    }
}
