using System;
using System.Collections.Generic;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4 (6), plan 4.5, D10: fixed ring of cue rows, no allocation after construction.
    // Stub until T4.3.
    internal sealed class SoundOnDemandList
    {
        public SoundOnDemandList(int capacity) { throw new NotImplementedException(); }
        public int Count { get { throw new NotImplementedException(); } }
        public int Capacity { get { throw new NotImplementedException(); } }
        public bool Contains(int row) { throw new NotImplementedException(); }
        public bool Add(int row, out int evicted) { throw new NotImplementedException(); }
        public bool Remove(int row) { throw new NotImplementedException(); }
        public void Clear(List<int> evictedInto) { throw new NotImplementedException(); }
    }
}
