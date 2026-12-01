using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-1, FR-3, plan 4.4.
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
        public static SoundCatalogBuildResult Build(IEnumerable<(string cuePath, SoundCue cue)> cues)
        {
            var paths = new List<(string path, SoundCue cue)>();
            foreach (var c in cues)
                paths.Add(c);
            paths.Sort((x, y) => string.CompareOrdinal(x.path, y.path));

            var byKey = new SortedDictionary<string, SoundCue>(StringComparer.Ordinal);
            var duplicates = new List<string>();
            foreach (var (path, cue) in paths)
            {
                if (!SoundKey.TryFromAssetPath(path, out string key))
                    continue;
                if (byKey.ContainsKey(key))
                {
                    duplicates.Add(path);
                    continue;
                }
                byKey.Add(key, cue);
            }

            var keys = new string[byKey.Count];
            var list = new SoundCue[byKey.Count];
            byKey.Keys.CopyTo(keys, 0);
            byKey.Values.CopyTo(list, 0);
            return new SoundCatalogBuildResult(keys, list, duplicates);
        }

        // Rewrites SoundCatalog.asset only when keys or cues changed; true when the file was written.
        public static bool Write(SoundCatalogBuildResult result) => Write(result, CatalogPath);

        // Same, to another asset path (tests).
        public static bool Write(SoundCatalogBuildResult result, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<SoundCatalog>(assetPath);
            if (existing != null && Same(existing, result))
                return false;

            if (existing == null)
            {
                EnsureFolder(System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/'));
                var created = ScriptableObject.CreateInstance<SoundCatalog>();
                created.Keys = (string[])result.Keys.Clone();
                created.Cues = (SoundCue[])result.Cues.Clone();
                AssetDatabase.CreateAsset(created, assetPath);
            }
            else
            {
                existing.Keys = (string[])result.Keys.Clone();
                existing.Cues = (SoundCue[])result.Cues.Clone();
                existing.Rebuild();
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
            }
            return true;
        }

        static bool Same(SoundCatalog catalog, SoundCatalogBuildResult result)
        {
            var keys = catalog.Keys;
            var cues = catalog.Cues;
            if (keys == null || cues == null || keys.Length != result.Keys.Length || cues.Length != result.Cues.Length)
                return false;
            for (int i = 0; i < keys.Length; i++)
            {
                if (!string.Equals(keys[i], result.Keys[i], StringComparison.Ordinal) || cues[i] != result.Cues[i])
                    return false;
            }
            return true;
        }

        static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
                return;
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }
}
