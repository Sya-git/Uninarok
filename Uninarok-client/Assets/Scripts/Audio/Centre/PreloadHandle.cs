using System;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, plan 4.5. Handle of a preload request; Generation 0 is the invalid handle.
    public readonly struct PreloadHandle : IEquatable<PreloadHandle>
    {
        internal readonly int Slot;
        internal readonly int Generation;

        internal PreloadHandle(int slot, int generation)
        {
            Slot = slot;
            Generation = generation;
        }

        public bool IsValid => Generation != 0;

        public bool Equals(PreloadHandle other) => Slot == other.Slot && Generation == other.Generation;
        public override bool Equals(object obj) => obj is PreloadHandle other && Equals(other);
        public override int GetHashCode() => unchecked(Slot * 397) ^ Generation;
        public static bool operator ==(PreloadHandle a, PreloadHandle b) => a.Equals(b);
        public static bool operator !=(PreloadHandle a, PreloadHandle b) => !a.Equals(b);
    }
}
