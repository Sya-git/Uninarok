using System;
using System.Collections.Generic;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, plan 4.4. STUB of T7.6; T7.7 implements it.
    public readonly struct SoundCuePlanResult
    {
        public SoundCuePlanResult(IReadOnlyList<string> make, IReadOnlyList<string> keep, IReadOnlyList<string> orphans)
        {
            Make = make;
            Keep = keep;
            Orphans = orphans;
        }

        // Wav paths to make a cue for; cues kept; cues whose wav is gone.
        public IReadOnlyList<string> Make { get; }
        public IReadOnlyList<string> Keep { get; }
        public IReadOnlyList<string> Orphans { get; }
    }

    public static class SoundCuePlan
    {
        // Pure; every list in ordinal order.
        public static SoundCuePlanResult Decide(IEnumerable<string> wavPaths, IEnumerable<string> cuePaths)
            => throw new NotImplementedException("T7.7");
    }
}
