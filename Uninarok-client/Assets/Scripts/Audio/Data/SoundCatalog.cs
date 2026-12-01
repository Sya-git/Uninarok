using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-3, plan 4.2.
    public interface ISoundLookup
    {
        bool TryResolve(string name, out SoundCue cue);
    }

    [NoAutoStaticsCleanup] // MissingNameRecorded is subscribed by an editor hook that must survive play mode entry
    public sealed class SoundCatalog : ScriptableObject, ISoundLookup
    {
        public string[] Keys;     // canonical, sorted ordinally
        public SoundCue[] Cues;   // parallel, direct references

        // First miss of a name in this session.
        public static event Action<string> MissingNameRecorded;

        Dictionary<string, int> _index;
        HashSet<string> _missed;

        internal int MissingCount => _missed == null ? 0 : _missed.Count;

        void OnEnable()
        {
            Rebuild();
        }

        // Builds the lookup table from Keys; the only allocation of the lookup path besides the first miss of a name.
        internal void Rebuild()
        {
            int count = Keys == null ? 0 : Keys.Length;
            var index = new Dictionary<string, int>(count, SoundKey.Comparer);
            for (int i = 0; i < count; i++)
            {
                if (Keys[i] != null)
                    index[Keys[i]] = i;
            }
            _index = index;
            _missed = new HashSet<string>(SoundKey.Comparer);
        }

        public bool TryResolve(string name, out SoundCue cue)
        {
            if (_index == null)
                Rebuild();

            if (name != null && _index.TryGetValue(name, out int i) && Cues != null && i < Cues.Length && Cues[i] != null)
            {
                cue = Cues[i];
                return true;
            }

            cue = null;
            if (name != null && _missed.Add(name))
            {
                Debug.LogWarning("[Audio] no sound for '" + name + "'");
                MissingNameRecorded?.Invoke(name);
            }
            return false;
        }
    }
}
