using System;
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-3, plan 4.2. Data fields only here; lookup is implemented in T2.5.
    public sealed class SoundCatalog : ScriptableObject
    {
        public string[] Keys;     // canonical, sorted ordinally
        public SoundCue[] Cues;   // parallel, direct references

        public bool TryResolve(string name, out SoundCue cue)
        {
            throw new NotImplementedException("pending T2.5");
        }
    }
}
