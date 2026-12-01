using UnityEditor;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-3, plan 4.2: the catalog at editor import time, no scene and no play mode.
    public static class SoundCatalogEditor
    {
        // Runs a pending cue sync and rebuild first, so a consumer importer called right after wavs were added sees them.
        // Returns null when no catalog exists yet.
        public static SoundCatalog Load()
        {
            SoundCueSync.FlushPending();
            return AssetDatabase.LoadAssetAtPath<SoundCatalog>(SoundCatalogBuilder.CatalogPath);
        }
    }
}
