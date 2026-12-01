using System;
using System.Collections.Generic;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-3, plan 4.2 (D11). Appends each missed sound name, once, to Library/Uninarok/sound-missing-names.txt.
    [NoAutoStaticsCleanup] // the listener and the written-name set live for the whole editor session, across play mode
    public static class SoundMissingNames
    {
        public const string DefaultPath = "Library/Uninarok/sound-missing-names.txt";

        // Tests point this at a temp file; null means DefaultPath.
        public static string PathOverride;

        static HashSet<string> _written;
        static string _writtenFor;

        public static string FilePath => PathOverride ?? DefaultPath;

        [InitializeOnLoadMethod]
        static void Register()
        {
            SoundCatalog.MissingNameRecorded -= Record;
            SoundCatalog.MissingNameRecorded += Record;
        }

        // Lines already in the file; empty when the file is absent.
        public static IReadOnlyList<string> ReadAll()
        {
            var path = FilePath;
            return File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
        }

        public static void Record(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            var path = FilePath;
            if (_written == null || _writtenFor != path)
            {
                _written = new HashSet<string>(SoundKey.Comparer);
                _writtenFor = path;
                foreach (var line in ReadAll())
                    if (line.Length > 0) _written.Add(line);
            }
            if (!_written.Add(name)) return;

            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.AppendAllText(path, name + "\n");
        }

        public static void ResetForTests()
        {
            _written = null;
            _writtenFor = null;
        }
    }
}
