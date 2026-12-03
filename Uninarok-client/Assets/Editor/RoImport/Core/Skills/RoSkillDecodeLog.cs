using System;
using System.Collections.Generic;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>Collects what the client-table readers decoded, found missing or could not decode (FR-1, FR-6). Stub: filled by T2.2.</summary>
    public sealed class RoSkillDecodeLog
    {
        public void Decoded(string file, int count) => throw new NotImplementedException();
        public void Missing(string file) => throw new NotImplementedException();

        /// <summary>Records a cell/entry that could not be decoded.</summary>
        public void Undecodable(string file, string key, string reason) => throw new NotImplementedException();

        /// <summary>One entry per Undecodable call, formatted "file|key|reason". For the message table the reason names the column (e.g. "column 7: invalid base64").</summary>
        public IReadOnlyList<string> UndecodableEntries => throw new NotImplementedException();

        /// <summary>Files reported through Missing.</summary>
        public IReadOnlyList<string> MissingFiles => throw new NotImplementedException();

        /// <summary>Sum of the counts reported through Decoded for the file (0 when none).</summary>
        public int DecodedCount(string file) => throw new NotImplementedException();
    }
}
