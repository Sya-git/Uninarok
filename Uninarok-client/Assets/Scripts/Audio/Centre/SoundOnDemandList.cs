using System;
using System.Collections.Generic;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4 (6), plan 4.5, D10: fixed ring of cue rows, no allocation after construction.
    // First in, first out; adding a present row does not move it.
    internal sealed class SoundOnDemandList
    {
        private readonly int[] _rows;
        private int _head;   // index of the oldest entry
        private int _count;

        public SoundOnDemandList(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            _rows = new int[capacity];
        }

        public int Count { get { return _count; } }
        public int Capacity { get { return _rows.Length; } }

        public bool Contains(int row)
        {
            return IndexOf(row) >= 0;
        }

        // Returns true when the row was added. evicted is the row dropped to make room, or -1.
        public bool Add(int row, out int evicted)
        {
            evicted = -1;
            if (IndexOf(row) >= 0) return false;

            if (_count == _rows.Length)
            {
                evicted = _rows[_head];
                _rows[_head] = row;
                _head = (_head + 1) % _rows.Length;
            }
            else
            {
                _rows[(_head + _count) % _rows.Length] = row;
                _count++;
            }
            return true;
        }

        public bool Remove(int row)
        {
            int at = IndexOf(row);
            if (at < 0) return false;

            int cap = _rows.Length;
            // Shift the younger entries one place towards the head, keeping the order.
            for (int i = at; i < _count - 1; i++)
                _rows[(_head + i) % cap] = _rows[(_head + i + 1) % cap];
            _count--;
            return true;
        }

        // Appends the rows, oldest first, to evictedInto (not cleared) and empties the list.
        public void Clear(List<int> evictedInto)
        {
            int cap = _rows.Length;
            for (int i = 0; i < _count; i++)
                evictedInto.Add(_rows[(_head + i) % cap]);
            _head = 0;
            _count = 0;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // The row at this place, oldest first (the F8 list).
        public int At(int index)
        {
            return _rows[(_head + index) % _rows.Length];
        }
#endif

        private int IndexOf(int row)
        {
            int cap = _rows.Length;
            for (int i = 0; i < _count; i++)
                if (_rows[(_head + i) % cap] == row) return i;
            return -1;
        }
    }
}
