using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, FR-3, FR-11, FR-12, plan 4.4.
    public readonly struct SoundSyncResult
    {
        public SoundSyncResult(IReadOnlyList<string> made, int kept, IReadOnlyList<string> orphans,
            IReadOnlyList<string> duplicates, int entryChanges, bool catalogWritten)
        {
            Made = made;
            Kept = kept;
            Orphans = orphans;
            Duplicates = duplicates;
            EntryChanges = entryChanges;
            CatalogWritten = catalogWritten;
        }

        public IReadOnlyList<string> Made { get; }         // cue paths created
        public int Kept { get; }                           // existing cues left untouched
        public IReadOnlyList<string> Orphans { get; }      // cues whose wav is gone (kept, reported); full runs only
        public IReadOnlyList<string> Duplicates { get; }   // cue paths dropped from the catalog (same key)
        public int EntryChanges { get; }                   // Addressables groups/entries added
        public bool CatalogWritten { get; }
    }

    [NoAutoStaticsCleanup] // editor-session queue; it must survive between import callbacks
    public static class SoundCueSync
    {
        const string CueSuffix = ".asset";

        static readonly HashSet<string> Queued = new HashSet<string>(StringComparer.Ordinal);
        static bool _rebuildRequested;
        static bool _flushScheduled;

        // Work is waiting: wavs queued by the postprocessor, or a catalog rebuild after cues were deleted or moved.
        internal static bool RebuildPending => _rebuildRequested || Queued.Count > 0;

        // null = every wav under Assets/Audio (not BGM).
        public static SoundSyncResult Run(IEnumerable<string> wavPaths = null)
        {
            bool full = wavPaths == null;
            var wavs = new List<string>();
            if (full)
            {
                foreach (string guid in AssetDatabase.FindAssets("a:assets", new[] { "Assets/Audio" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (SoundImportPostprocessor.IsInScope(path)) wavs.Add(path);
                }
            }
            else
            {
                foreach (string path in wavPaths)
                    if (SoundImportPostprocessor.IsInScope(path) && !wavs.Contains(path)) wavs.Add(path);
            }

            // Cues that exist: every SoundCue beside a wav of the scope (a full run sees the orphans too).
            var cuePaths = new List<string>();
            if (full)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:SoundCue", new[] { "Assets/Audio" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.EndsWith(CueSuffix, StringComparison.OrdinalIgnoreCase)
                        && SoundImportPostprocessor.IsInScope(path.Substring(0, path.Length - CueSuffix.Length)))
                        cuePaths.Add(path);
                }
            }
            else
            {
                foreach (string wav in wavs)
                    if (AssetDatabase.LoadAssetAtPath<SoundCue>(wav + CueSuffix) != null) cuePaths.Add(wav + CueSuffix);
            }

            var plan = SoundCuePlan.Decide(wavs, cuePaths);
            var made = new List<string>();
            var settings = FindSettings();

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string wav in plan.Make)
                {
                    // An unreadable wav gets no cue; it is listed by the postprocessor.
                    if (AssetDatabase.LoadAssetAtPath<AudioClip>(wav) == null) continue;
                    var cue = ScriptableObject.CreateInstance<SoundCue>();
                    cue.Clips = new[] { new AssetReferenceT<AudioClip>(AssetDatabase.AssetPathToGUID(wav)) };
                    cue.Category = CategoryFor(settings, wav);
                    AssetDatabase.CreateAsset(cue, wav + CueSuffix);
                    made.Add(wav + CueSuffix);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            var allCues = new List<string>(plan.Keep);
            allCues.AddRange(made);

            // The catalog first, so its folder exists when the entries are ensured.
            bool catalogWritten = false;
            var duplicates = new List<string>();
            bool rebuild = made.Count > 0 || _rebuildRequested
                           || AssetDatabase.LoadAssetAtPath<SoundCatalog>(SoundCatalogBuilder.CatalogPath) == null;
            if (rebuild)
            {
                _rebuildRequested = false;
                catalogWritten = RebuildCatalog(duplicates);
            }

            int entryChanges = 0;
            if (AddressableAssetSettingsDefaultObject.SettingsExists)
                entryChanges = SoundAddressables.Ensure(AddressableAssetSettingsDefaultObject.Settings, wavs, allCues);

            foreach (string orphan in plan.Orphans)
                Debug.LogWarning("[Audio] cue without a wav, kept: " + orphan);
            foreach (string dup in duplicates)
                Debug.LogWarning("[Audio] cue dropped from the catalog, same key as another: " + dup);

            return new SoundSyncResult(made, plan.Keep.Count, plan.Orphans, duplicates, entryChanges, catalogWritten);
        }

        // From the postprocessor: a wav changed or its cue was deleted. Flushed once on delayCall, outside the import callback.
        internal static void Queue(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            Queued.Add(path);
            Schedule();
        }

        // From the postprocessor: a cue was deleted or moved, so the catalog needs a rebuild.
        internal static void RequestRebuild()
        {
            _rebuildRequested = true;
            Schedule();
        }

        // Runs what is pending now (SoundCatalogEditor.Load calls it before it reads the catalog).
        internal static void FlushPending()
        {
            if (!RebuildPending) return;
            var batch = new List<string>(Queued);
            Queued.Clear();
            Run(batch.Count > 0 ? batch : new List<string>());
        }

        static void Schedule()
        {
            if (_flushScheduled) return;
            _flushScheduled = true;
            EditorApplication.delayCall += () =>
            {
                _flushScheduled = false;
                FlushPending();
            };
        }

        static bool RebuildCatalog(List<string> duplicates)
        {
            var cues = new List<(string cuePath, SoundCue cue)>();
            foreach (string guid in AssetDatabase.FindAssets("t:SoundCue", new[] { "Assets/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(path);
                if (cue != null) cues.Add((path, cue));
            }
            var result = SoundCatalogBuilder.Build(cues);
            duplicates.AddRange(result.Duplicates);
            return SoundCatalogBuilder.Write(result);
        }

        static SoundSettings FindSettings()
        {
            string best = null;
            foreach (string guid in AssetDatabase.FindAssets("t:SoundSettings"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                // The shipped asset is the one outside the test fixture folder.
                if (best == null || (best.StartsWith("Assets/Audio/__soundtests", StringComparison.Ordinal)
                                     && !path.StartsWith("Assets/Audio/__soundtests", StringComparison.Ordinal)))
                    best = path;
            }
            return best == null ? null : AssetDatabase.LoadAssetAtPath<SoundSettings>(best);
        }

        // First sub-folder under Assets/Audio against FolderRule (case-insensitive); the default category otherwise.
        static SoundCategory CategoryFor(SoundSettings settings, string wavPath)
        {
            if (settings == null) return null;
            string rel = wavPath.Substring(SoundImportPostprocessor.AudioRoot.Length);
            int slash = rel.IndexOf('/');
            if (slash > 0 && settings.FolderRule != null)
            {
                string folder = rel.Substring(0, slash);
                foreach (var rule in settings.FolderRule)
                    if (string.Equals(rule.Folder, folder, StringComparison.OrdinalIgnoreCase) && rule.Category != null)
                        return rule.Category;
            }
            return settings.DefaultCategory;
        }
    }
}
