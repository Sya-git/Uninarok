using UnityEditor;
using UnityEngine;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, FR-2, plan 4.3. STUB of T7.4: the bodies are empty (not throwing) because a throw here would
    // fail every audio import in the project until T7.5 implements them. No GetVersion override either: a version
    // other than the default would re-import every audio asset in the project.
    sealed class SoundImportPostprocessor : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
        }

        void OnPostprocessAudio(AudioClip clip)
        {
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
        }
    }
}
