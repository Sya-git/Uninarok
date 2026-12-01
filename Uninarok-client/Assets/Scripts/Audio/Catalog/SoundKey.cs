using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Uninarok.Audio
{
    // Stub of T2.2 (SPEC-0013 FR-3); implemented in T2.3.
    [NoAutoStaticsCleanup] // stateless comparer, nothing to reset
    public static class SoundKey
    {
        public static readonly SoundKeyComparer Comparer = new SoundKeyComparer();

        public static bool TryFromAssetPath(string assetPath, out string key)
        {
            throw new NotImplementedException();
        }
    }

    public sealed class SoundKeyComparer : IEqualityComparer<string>
    {
        public bool Equals(string x, string y)
        {
            throw new NotImplementedException();
        }

        public int GetHashCode(string obj)
        {
            throw new NotImplementedException();
        }
    }
}
