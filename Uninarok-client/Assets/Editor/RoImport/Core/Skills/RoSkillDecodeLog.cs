using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// Collects what the client-table readers decoded, found missing or could not decode (FR-1, FR-6).
    /// Collection is silent; <see cref="Print"/> emits one summary line plus one LogWarning per missing file and per undecodable entry.
    /// </summary>
    public sealed class RoSkillDecodeLog
    {
        readonly Dictionary<string, int> _decoded = new Dictionary<string, int>();
        readonly List<string> _missing = new List<string>();
        readonly List<string> _undecodable = new List<string>();

        public void Decoded(string file, int count)
        {
            _decoded.TryGetValue(file, out int current);
            _decoded[file] = current + count;
        }

        public void Missing(string file) => _missing.Add(file);

        /// <summary>Records a cell/entry that could not be decoded.</summary>
        public void Undecodable(string file, string key, string reason) => _undecodable.Add(file + "|" + key + "|" + reason);

        /// <summary>One entry per Undecodable call, formatted "file|key|reason". For the message table the reason names the column (e.g. "column 7: invalid base64").</summary>
        public IReadOnlyList<string> UndecodableEntries => _undecodable;

        /// <summary>Files reported through Missing.</summary>
        public IReadOnlyList<string> MissingFiles => _missing;

        /// <summary>The files reported through Decoded, in the order first reported.</summary>
        public IReadOnlyCollection<string> DecodedFiles => _decoded.Keys;

        /// <summary>Sum of the counts reported through Decoded for the file (0 when none).</summary>
        public int DecodedCount(string file) => _decoded.TryGetValue(file, out int count) ? count : 0;

        /// <summary>Prints the collected result once: a summary Log and one LogWarning per missing file and per undecodable entry.</summary>
        public void Print()
        {
            var parts = new List<string>();
            foreach (var kv in _decoded) parts.Add(kv.Key + ": " + kv.Value);
            Debug.Log("[RoSkillDecode] decoded " + (parts.Count == 0 ? "nothing" : string.Join(", ", parts)));
            foreach (var file in _missing) Debug.LogWarning("[RoSkillDecode] missing: " + file);
            foreach (var entry in _undecodable) Debug.LogWarning("[RoSkillDecode] undecodable: " + entry);
        }
    }
}
