using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-3, plan 4.2. Canonical form: '\' -> '/', ToLowerInvariant, leading separators
    // skipped, a trailing ".wav" (any case) ignored. Applied on the fly, no string is built.
    [NoAutoStaticsCleanup] // stateless comparer, nothing to reset
    public static class SoundKey
    {
        const string AssetRoot = "Assets/Audio/";
        const string BgmFolder = "BGM/";
        const string AssetSuffix = ".asset";
        const string WavSuffix = ".wav";

        public static readonly SoundKeyComparer Comparer = new SoundKeyComparer();

        // "Assets/Audio/Effect/EF_Fire.wav.asset" -> "effect/ef_fire"; false for BGM or outside the root.
        public static bool TryFromAssetPath(string assetPath, out string key)
        {
            key = null;
            if (string.IsNullOrEmpty(assetPath))
                return false;

            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(AssetRoot, StringComparison.OrdinalIgnoreCase))
                return false;

            string rel = path.Substring(AssetRoot.Length);
            if (rel.StartsWith(BgmFolder, StringComparison.OrdinalIgnoreCase))
                return false;

            if (rel.EndsWith(AssetSuffix, StringComparison.OrdinalIgnoreCase))
                rel = rel.Substring(0, rel.Length - AssetSuffix.Length);
            if (rel.EndsWith(WavSuffix, StringComparison.OrdinalIgnoreCase))
                rel = rel.Substring(0, rel.Length - WavSuffix.Length);

            rel = rel.TrimStart('/');
            if (rel.Length == 0)
                return false;

            key = rel.ToLowerInvariant();
            return true;
        }
    }

    public sealed class SoundKeyComparer : IEqualityComparer<string>
    {
        public bool Equals(string x, string y)
        {
            if (ReferenceEquals(x, y))
                return true;
            if (x == null || y == null)
                return false;

            Bounds(x, out int xi, out int xe);
            Bounds(y, out int yi, out int ye);
            if (xe - xi != ye - yi)
                return false;

            for (; xi < xe; xi++, yi++)
            {
                if (Canon(x[xi]) != Canon(y[yi]))
                    return false;
            }
            return true;
        }

        public int GetHashCode(string obj)
        {
            if (obj == null)
                return 0;

            Bounds(obj, out int i, out int end);
            unchecked
            {
                uint h = 2166136261u;
                for (; i < end; i++)
                {
                    h ^= Canon(obj[i]);
                    h *= 16777619u;
                }
                return (int)h;
            }
        }

        static char Canon(char c)
        {
            return c == '\\' ? '/' : char.ToLowerInvariant(c);
        }

        // Canonical range [start, end): leading separators skipped, trailing ".wav" dropped.
        static void Bounds(string s, out int start, out int end)
        {
            start = 0;
            while (start < s.Length && (s[start] == '/' || s[start] == '\\'))
                start++;

            end = s.Length;
            if (end - start >= 4
                && s[end - 4] == '.'
                && char.ToLowerInvariant(s[end - 3]) == 'w'
                && char.ToLowerInvariant(s[end - 2]) == 'a'
                && char.ToLowerInvariant(s[end - 1]) == 'v')
            {
                end -= 4;
            }
        }
    }
}
