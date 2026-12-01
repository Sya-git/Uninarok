using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, FR-2, plan 4.3. Applies the FR-2 settings to every wav under Assets/Audio (not BGM) on every
    // import, so a hand change is put back. The length is known only after import: the bucket comes from the
    // importer's userData ("len=<seconds>", Long when none); OnPostprocessAllAssets compares it with the real length and
    // queues a single re-import that records the length.
    [NoAutoStaticsCleanup] // editor-session queues and listed-once sets; they must survive between import callbacks
    sealed class SoundImportPostprocessor : AssetPostprocessor
    {
        public const string AudioRoot = "Assets/Audio/";
        const string BgmRoot = "Assets/Audio/BGM/";
        const string LenKey = "len=";

        // wav path -> measured length, waiting for the delayCall flush.
        static readonly Dictionary<string, float> Pending = new Dictionary<string, float>();
        static readonly HashSet<string> ListedUnreadable = new HashSet<string>();
        static readonly HashSet<string> ListedUnsupported = new HashSet<string>();
        static bool _flushScheduled;
        static bool _refreshScheduled;

        // Scope rule: a .wav under Assets/Audio/, BGM excluded. Case-insensitive.
        public static bool IsInScope(string path) =>
            path != null && IsUnderAudio(path) && path.EndsWith(".wav", System.StringComparison.OrdinalIgnoreCase);

        static bool IsUnderAudio(string path) =>
            path.StartsWith(AudioRoot, System.StringComparison.OrdinalIgnoreCase)
            && !path.StartsWith(BgmRoot, System.StringComparison.OrdinalIgnoreCase);

        // A cue: "<wav>.asset" beside a wav of the scope.
        static bool IsCue(string path) =>
            path != null && path.EndsWith(".wav.asset", System.StringComparison.OrdinalIgnoreCase)
            && IsInScope(path.Substring(0, path.Length - ".asset".Length));

        public static bool TryReadLength(string userData, out float seconds)
        {
            seconds = 0f;
            if (string.IsNullOrEmpty(userData) || !userData.StartsWith(LenKey, System.StringComparison.Ordinal)) return false;
            return float.TryParse(userData.Substring(LenKey.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
        }

        public static string FormatLength(float seconds) => LenKey + seconds.ToString("R", CultureInfo.InvariantCulture);

        static SoundBucket AppliedBucket(SoundImportRules rules, string userData) =>
            TryReadLength(userData, out float len) ? rules.Choose(len) : SoundBucket.Long;

        static SoundBucket ActualBucket(AudioImporter importer) =>
            importer.defaultSampleSettings.loadType == AudioClipLoadType.DecompressOnLoad ? SoundBucket.Short : SoundBucket.Long;

        // Bumped when Apply changes. Not path specific: Unity re-imports every AudioImporter asset on a change.
        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            if (!IsInScope(assetPath)) return;

            var rules = SoundImportRules.Load();
            context.DependsOnCustomDependency(SoundImportRules.CustomDependency);
            var importer = (AudioImporter)assetImporter;
            rules.Apply(importer, AppliedBucket(rules, importer.userData));
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported)
            {
                if (path == SoundImportRules.AssetPath)
                {
                    // The rules asset was saved: register the new hash and refresh, so every wav re-imports by itself (FR-2).
                    SoundImportRules.Load().RegisterDependency();
                    if (!_refreshScheduled)
                    {
                        _refreshScheduled = true;
                        EditorApplication.delayCall += RefreshForRules;
                    }
                    continue;
                }

                if (IsInScope(path))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip == null || clip.length <= 0f)
                    {
                        if (ListedUnreadable.Add(path)) Debug.LogWarning("[Audio] unreadable sound, skipped: " + path);
                        continue;
                    }

                    // The length check: the import may run in a worker, so it is done here, where the length is known.
                    var rules = SoundImportRules.Load();
                    if (AssetImporter.GetAtPath(path) is AudioImporter importer
                        && ActualBucket(importer) != rules.Choose(clip.length))
                        Pending[path] = clip.length;
                    SoundCueSync.Queue(path);
                }
                else if (IsCue(path))
                {
                    SoundCueSync.RequestRebuild();
                }
                else if (IsUnderAudio(path) && !path.EndsWith(".asset", System.StringComparison.OrdinalIgnoreCase)
                         && !AssetDatabase.IsValidFolder(path) && ListedUnsupported.Add(path))
                {
                    Debug.LogWarning("[Audio] unsupported file under Assets/Audio, skipped: " + path);
                }
            }

            // A deleted cue is made again (its wav is queued) and the catalog is rebuilt; a moved cue changes a key.
            foreach (string path in deleted)
            {
                // A file that is gone can be listed again if it comes back.
                ListedUnreadable.Remove(path);
                ListedUnsupported.Remove(path);
                if (!IsCue(path)) continue;
                string wav = path.Substring(0, path.Length - ".asset".Length);
                if (AssetDatabase.AssetPathToGUID(wav).Length > 0) SoundCueSync.Queue(wav);
                SoundCueSync.RequestRebuild();
            }
            foreach (string path in moved)
            {
                if (IsCue(path)) SoundCueSync.RequestRebuild();
                else if (IsInScope(path)) SoundCueSync.Queue(path);
            }

            if (Pending.Count > 0 && !_flushScheduled)
            {
                _flushScheduled = true;
                EditorApplication.delayCall += Flush;
            }
        }

        static void RefreshForRules()
        {
            _refreshScheduled = false;
            AssetDatabase.Refresh();
        }

        // Records the length in userData and re-imports each queued wav once; the second import matches and queues nothing.
        static void Flush()
        {
            _flushScheduled = false;
            if (Pending.Count == 0) return;

            var work = new List<KeyValuePair<string, float>>(Pending);
            Pending.Clear();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var item in work)
                {
                    if (AssetImporter.GetAtPath(item.Key) is AudioImporter importer)
                    {
                        importer.userData = FormatLength(item.Value);
                        importer.SaveAndReimport();
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }
    }
}
