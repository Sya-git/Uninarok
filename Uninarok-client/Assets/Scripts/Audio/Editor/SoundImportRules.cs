using System;
using UnityEditor;
using UnityEngine;

namespace Uninarok.Audio.Editor
{
    public enum SoundBucket : byte { Short, Long }

    // SPEC-0013 FR-2, plan 4.3. Stub: the implementation is T7.3.
    public sealed class SoundImportRules : ScriptableObject
    {
        public float ShortUnderSeconds = 1f;
        [Range(0f, 1f)] public float LongQuality = 0.7f;

        public SoundBucket Choose(float lengthSeconds) => throw new NotImplementedException();
        public void Apply(AudioImporter importer, SoundBucket bucket) => throw new NotImplementedException();
        public Hash128 RulesHash => throw new NotImplementedException();
        public static SoundImportRules Load() => throw new NotImplementedException();
    }
}
