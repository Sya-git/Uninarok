using System;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-5, plan 4.6. Handle of a handle-bearing sound (loop or stoppable); Generation 0 is the invalid handle.
    public readonly struct SoundHandle : IEquatable<SoundHandle>
    {
        internal readonly int Slot;
        internal readonly int Generation;

        internal SoundHandle(int slot, int generation)
        {
            Slot = slot;
            Generation = generation;
        }

        public bool IsValid => Generation != 0;

        public bool Equals(SoundHandle other) => Slot == other.Slot && Generation == other.Generation;
        public override bool Equals(object obj) => obj is SoundHandle other && Equals(other);
        public override int GetHashCode() => unchecked(Slot * 397) ^ Generation;
        public static bool operator ==(SoundHandle a, SoundHandle b) => a.Equals(b);
        public static bool operator !=(SoundHandle a, SoundHandle b) => !a.Equals(b);
    }
}
