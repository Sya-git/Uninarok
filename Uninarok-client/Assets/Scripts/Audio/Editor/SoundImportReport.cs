using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;

namespace Uninarok.Audio.Editor
{
    // One wav under Assets/Audio (not BGM) as the report sees it.
    public readonly struct SoundReportWav
    {
        public SoundReportWav(string path, long bytesBefore, long bytesAfter, SoundBucket bucket, bool readable)
        {
            Path = path;
            BytesBefore = bytesBefore;
            BytesAfter = bytesAfter;
            Bucket = bucket;
            Readable = readable;
        }

        public string Path { get; }
        public long BytesBefore { get; }   // file size on disk
        public long BytesAfter { get; }    // runtime memory of the imported clip (0 when unreadable)
        public SoundBucket Bucket { get; }
        public bool Readable { get; }
    }

    public sealed class SoundImportReportInput
    {
        public IReadOnlyList<SoundReportWav> Wavs = Array.Empty<SoundReportWav>();
        public IReadOnlyList<string> Unsupported = Array.Empty<string>();
        public int CuesMade;
        public int CuesKept;
        public IReadOnlyList<string> CuesWithoutWav = Array.Empty<string>();
        public IReadOnlyList<string> MissingNames = Array.Empty<string>();
    }

    // SPEC-0013 FR-1, FR-2, plan 2 and 6. The sound import report: counts per folder, cues made and kept, total size
    // before and after, per-bucket count and memory, unreadable and unsupported files, cues without a wav and the names
    // consumers asked for that are absent, each once. Same state gives the same text (ordinal order, no time stamps).
    public static class SoundImportReport
    {
        public const string RootFolderLabel = "(root)";

        public static string Format(SoundImportReportInput input)
        {
            var wavs = input.Wavs ?? Array.Empty<SoundReportWav>();
            var sb = new StringBuilder();
            sb.Append("[Audio] Import report\n");

            // Counts per folder: first sub-folder under Assets/Audio; ordinal sort.
            var perFolder = new SortedDictionary<string, int>(StringComparer.Ordinal);
            long before = 0, after = 0;
            int[] bucketCount = new int[2];
            long[] bucketBytes = new long[2];
            var unreadable = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var wav in wavs)
            {
                string folder = FolderOf(wav.Path);
                perFolder.TryGetValue(folder, out int n);
                perFolder[folder] = n + 1;
                before += wav.BytesBefore;
                if (!wav.Readable)
                {
                    unreadable.Add(wav.Path);
                    continue;
                }
                after += wav.BytesAfter;
                bucketCount[(int)wav.Bucket]++;
                bucketBytes[(int)wav.Bucket] += wav.BytesAfter;
            }

            sb.Append("Wavs per folder (").Append(wavs.Count.ToString(CultureInfo.InvariantCulture)).Append(" total)\n");
            if (perFolder.Count == 0) sb.Append("  none\n");
            foreach (var pair in perFolder)
                sb.Append("  ").Append(pair.Key).Append(": ").Append(pair.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');

            sb.Append("Cues: ").Append(input.CuesMade.ToString(CultureInfo.InvariantCulture)).Append(" made, ")
              .Append(input.CuesKept.ToString(CultureInfo.InvariantCulture)).Append(" kept\n");
            sb.Append("Size: ").Append(FormatBytes(before)).Append(" before import, ")
              .Append(FormatBytes(after)).Append(" after import\n");
            sb.Append("Short (uncompressed): ").Append(bucketCount[(int)SoundBucket.Short].ToString(CultureInfo.InvariantCulture))
              .Append(" clips, ").Append(FormatBytes(bucketBytes[(int)SoundBucket.Short])).Append('\n');
            sb.Append("Long (compressed): ").Append(bucketCount[(int)SoundBucket.Long].ToString(CultureInfo.InvariantCulture))
              .Append(" clips, ").Append(FormatBytes(bucketBytes[(int)SoundBucket.Long])).Append('\n');

            AppendList(sb, "Unreadable sounds", unreadable);
            AppendList(sb, "Unsupported files", input.Unsupported);
            AppendList(sb, "Cues without a wav", input.CuesWithoutWav);
            AppendList(sb, "Asked and missing names", input.MissingNames);
            return sb.ToString();
        }

        // Reads the project (and the missing-names file) into the report input. Cue counts come from a sync run.
        public static SoundImportReportInput Gather(SoundSyncResult sync)
        {
            var wavs = new List<SoundReportWav>();
            var unsupported = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (string guid in AssetDatabase.FindAssets("", new[] { "Assets/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!seen.Add(path) || AssetDatabase.IsValidFolder(path)) continue;
                if (path.StartsWith("Assets/Audio/BGM/", StringComparison.OrdinalIgnoreCase)) continue;

                if (SoundImportPostprocessor.IsInScope(path))
                {
                    wavs.Add(Describe(path));
                }
                else if (!path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)
                         && !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                {
                    unsupported.Add(path);
                }
            }

            return new SoundImportReportInput
            {
                Wavs = wavs,
                Unsupported = unsupported,
                CuesMade = sync.Made.Count,
                CuesKept = sync.Kept,
                CuesWithoutWav = sync.Orphans,
                MissingNames = SoundMissingNames.ReadAll()
            };
        }

        static SoundReportWav Describe(string path)
        {
            long before = 0;
            try
            {
                string full = Path.GetFullPath(path);
                if (File.Exists(full)) before = new FileInfo(full).Length;
            }
            catch (Exception)
            {
                // an unreadable size stays 0
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null || clip.length <= 0f) return new SoundReportWav(path, before, 0, SoundBucket.Long, false);

            var bucket = SoundBucket.Long;
            if (AssetImporter.GetAtPath(path) is AudioImporter importer
                && importer.defaultSampleSettings.loadType == AudioClipLoadType.DecompressOnLoad)
                bucket = SoundBucket.Short;
            return new SoundReportWav(path, before, Profiler.GetRuntimeMemorySizeLong(clip), bucket, true);
        }

        static string FolderOf(string path)
        {
            string rel = path.StartsWith(SoundImportPostprocessor.AudioRoot, StringComparison.OrdinalIgnoreCase)
                ? path.Substring(SoundImportPostprocessor.AudioRoot.Length)
                : path;
            int slash = rel.IndexOf('/');
            return slash > 0 ? rel.Substring(0, slash) : RootFolderLabel;
        }

        // Sorted ordinally and listed once each.
        static void AppendList(StringBuilder sb, string title, IEnumerable<string> items)
        {
            var set = new SortedSet<string>(StringComparer.Ordinal);
            if (items != null)
                foreach (string item in items)
                    if (!string.IsNullOrEmpty(item)) set.Add(item);

            sb.Append(title).Append(" (").Append(set.Count.ToString(CultureInfo.InvariantCulture)).Append(")\n");
            if (set.Count == 0)
            {
                sb.Append("  none\n");
                return;
            }
            foreach (string item in set) sb.Append("  ").Append(item).Append('\n');
        }

        static string FormatBytes(long bytes)
        {
            if (bytes < 1024) return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.00", CultureInfo.InvariantCulture) + " MB";
        }
    }
}
