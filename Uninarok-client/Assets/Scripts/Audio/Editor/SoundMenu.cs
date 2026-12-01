using UnityEditor;
using UnityEngine;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, plan 3. Menu root Tools/Ragnarok/Audio (importer family of SPEC-0002).
    public static class SoundMenu
    {
        public const string Root = "Tools/Ragnarok/Audio";

        [MenuItem(Root + "/Sync Sounds")]
        public static void SyncSounds()
        {
            var result = SoundCueSync.Run();
            Debug.Log("[Audio] Sync Sounds: " + result.Made.Count + " cues made, " + result.Kept + " kept, "
                      + result.Orphans.Count + " without a wav, " + result.EntryChanges + " Addressables changes");
        }
    }
}
