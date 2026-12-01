using System;
using System.Collections.Generic;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, FR-3, plan 4.4. STUB of T7.8; T7.9 implements it.
    public readonly struct SoundCatalogBuildResult
    {
        public SoundCatalogBuildResult(string[] keys, SoundCue[] cues, IReadOnlyList<string> duplicates)
        {
            Keys = keys;
            Cues = cues;
            Duplicates = duplicates;
        }

        public string[] Keys { get; }                      // canonical, sorted ordinally
        public SoundCue[] Cues { get; }                    // parallel to Keys
        public IReadOnlyList<string> Duplicates { get; }   // cue paths dropped because another path has the same key
    }

    public static class SoundCatalogBuilder
    {
        public const string CatalogPath = "Assets/Data/Audio/SoundCatalog.asset";

        // Pure: keys, sorted; a duplicate key keeps the ordinal-first path and lists the others; BGM never appears.
        public static SoundCatalogBuildResult Build(IEnumerable<(string cuePath, SoundCue cue)> cues) => throw new NotImplementedException("T7.9");

        // Rewrites SoundCatalog.asset only when keys or cues changed; true when the file was written.
        public static bool Write(SoundCatalogBuildResult result) => Write(result, CatalogPath);

        // Same, to another asset path (tests).
        public static bool Write(SoundCatalogBuildResult result, string assetPath) => throw new NotImplementedException("T7.9");
    }
}
