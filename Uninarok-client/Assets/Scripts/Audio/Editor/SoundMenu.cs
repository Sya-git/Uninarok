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
            Debug.Log("[Audio] Sync Sounds: nothing to do");
        }
    }
}
