using UnityEditor;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace Uninarok.Audio.Editor
{
    public enum SoundBucket : byte { Short, Long }

    // SPEC-0013 FR-2, plan 4.3. Pure choice of the import bucket and the settings written for it.
    [NoAutoStaticsCleanup] // _warnedMissing only limits the missing-asset warning to one per domain
    public sealed class SoundImportRules : ScriptableObject
    {
        public const string AssetPath = "Assets/Editor/Audio/SoundImportRules.asset";
        public const string CustomDependency = "Uninarok/SoundImportRules";

        static readonly string[] OverridePlatforms =
        {
            "Standalone", "Android", "iOS", "tvOS", "WebGL", "WindowsStoreApps",
            "Switch", "PS4", "PS5", "XboxOne", "GameCoreXboxOne", "GameCoreXboxSeries"
        };

        static bool _warnedMissing;

        public float ShortUnderSeconds = 1f;
        [Range(0f, 1f)] public float LongQuality = 0.7f;

        public SoundBucket Choose(float lengthSeconds) =>
            lengthSeconds < ShortUnderSeconds ? SoundBucket.Short : SoundBucket.Long;

        public void Apply(AudioImporter importer, SoundBucket bucket)
        {
            importer.forceToMono = true;
            importer.loadInBackground = true;

            var s = importer.defaultSampleSettings;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = true;
            if (bucket == SoundBucket.Short)
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.PCM;
            }
            else
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = LongQuality;
            }
            importer.defaultSampleSettings = s;

            foreach (var platform in OverridePlatforms)
            {
                if (importer.ContainsSampleSettingsOverride(platform))
                    importer.ClearSampleSettingOverride(platform);
            }
        }

        public Hash128 RulesHash => Hash128.Compute(ShortUnderSeconds.ToString("R") + "|" + LongQuality.ToString("R"));

        // Registers the hash as the custom dependency the postprocessor declares, so a change re-imports every wav.
        public void RegisterDependency() => AssetDatabase.RegisterCustomDependency(CustomDependency, RulesHash);

        public static SoundImportRules Load()
        {
            var rules = AssetDatabase.LoadAssetAtPath<SoundImportRules>(AssetPath);
            if (rules != null) return rules;

            if (!_warnedMissing)
            {
                _warnedMissing = true;
                Debug.LogWarning("SoundImportRules asset missing at " + AssetPath + "; using defaults.");
            }
            rules = CreateInstance<SoundImportRules>();
            rules.hideFlags = HideFlags.DontSave;
            return rules;
        }

        [InitializeOnLoadMethod]
        static void RegisterOnLoad() => Load().RegisterDependency();
    }
}
