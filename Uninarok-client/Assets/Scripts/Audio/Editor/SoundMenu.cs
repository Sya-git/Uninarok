using UnityEditor;
using UnityEngine;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, plan 3. Menu root Tools/Ragnarok/Audio (importer family of SPEC-0002).
    public static class SoundMenu
    {
        public const string Root = "Tools/Ragnarok/Audio";

        // Runs a sync so the cue counts are current, then logs the report text (FR-1, FR-2).
        [MenuItem(Root + "/Report")]
        public static void Report()
        {
            var result = SoundCueSync.Run();
            Debug.Log(SoundImportReport.Format(SoundImportReport.Gather(result)));
        }

        [MenuItem(Root + "/Sync Sounds")]
        public static void SyncSounds()
        {
            var result = SoundCueSync.Run();
            Debug.Log("[Audio] Sync Sounds: " + result.Made.Count + " cues made, " + result.Kept + " kept, "
                      + result.Orphans.Count + " without a wav, " + result.EntryChanges + " Addressables changes");
        }
    }
}
