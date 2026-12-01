using System;
using System.Collections.Generic;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, plan 4.4.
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
        {
            var wavs = new HashSet<string>(wavPaths, StringComparer.Ordinal);
            var cues = new HashSet<string>(cuePaths, StringComparer.Ordinal);

            var make = new List<string>();
            var keep = new List<string>();
            var orphans = new List<string>();

            foreach (var wav in wavs)
            {
                if (!cues.Contains(wav + ".asset")) make.Add(wav);
            }
            foreach (var cue in cues)
            {
                // A cue path is its wav path plus ".asset".
                var wav = cue.EndsWith(".asset", StringComparison.Ordinal) ? cue.Substring(0, cue.Length - ".asset".Length) : cue;
                if (wavs.Contains(wav)) keep.Add(cue);
                else orphans.Add(cue);
            }

            make.Sort(StringComparer.Ordinal);
            keep.Sort(StringComparer.Ordinal);
            orphans.Sort(StringComparer.Ordinal);
            return new SoundCuePlanResult(make, keep, orphans);
        }
    }
}
