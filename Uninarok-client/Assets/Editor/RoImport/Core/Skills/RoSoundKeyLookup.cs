using System.Collections.Generic;
using Uninarok.Audio;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>
    /// Resolves wav names to cues over the keys of a <see cref="SoundCatalog"/> with the <see cref="SoundKey"/> rules (slashes, case,
    /// <c>.wav</c>), for the skill data import (PLAN-0014 4.5, D5). Unlike <see cref="SoundCatalog.TryResolve"/> it logs no warning
    /// and writes no missing-names file, so an unknown wav costs nothing; the builder lists it once itself.
    /// </summary>
    public sealed class RoSoundKeyLookup : ISoundLookup
    {
        readonly Dictionary<string, SoundCue> _cues = new Dictionary<string, SoundCue>(SoundKey.Comparer);

        /// <summary>A null catalog or one without keys is an empty lookup. A key whose cue is missing is skipped.</summary>
        public RoSoundKeyLookup(SoundCatalog catalog)
        {
            if (catalog == null || catalog.Keys == null || catalog.Cues == null) return;
            for (int i = 0; i < catalog.Keys.Length && i < catalog.Cues.Length; i++)
            {
                if (catalog.Keys[i] != null && catalog.Cues[i] != null) _cues[catalog.Keys[i]] = catalog.Cues[i];
            }
        }

        public bool TryResolve(string name, out SoundCue cue)
        {
            if (name != null && _cues.TryGetValue(name, out cue)) return true;
            cue = null;
            return false;
        }
    }
}
