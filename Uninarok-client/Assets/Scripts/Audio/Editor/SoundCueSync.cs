using System;
using System.Collections.Generic;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, plan 4.4. STUB of T7.4; T7.11 implements it.
    public readonly struct SoundSyncResult
    {
    }

    public static class SoundCueSync
    {
        // null = every wav under Assets/Audio (not BGM).
        public static SoundSyncResult Run(IEnumerable<string> wavPaths = null) => throw new NotImplementedException("T7.11");

        internal static void Queue(string path) => throw new NotImplementedException("T7.11");

        internal static bool RebuildPending => throw new NotImplementedException("T7.11");
    }
}
