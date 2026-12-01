using System;
using UnityEngine;

namespace Uninarok.Audio
{
    // One playing sound (plan 4.6): the record of an active voice.
    internal struct SoundVoice
    {
        public bool InUse;
        public int Generation;          // bumped when the slot is freed; handles carry it (T5.6)
        public AudioSource Source;
        public SoundCue Cue;
        public SoundCategory Category;
        public SoundPlaceKind Kind;
        public Transform Unit;          // Kind Unit: followed by T5.5
        public float GivenVolume;
        public bool Ui;
        public bool FireAndForget;
        public bool Loop;
        public bool Pending;            // handle-bearing slot reserved at the request, no source yet (buffered or parked)
        public double StartTime;
        public double EndTime;          // start + clip.length / pitch for a one-shot
    }

    // SPEC-0013 FR-6, plan 4.6. Preallocated array of active voices with free slots and generations.
    // It grows only when more voices than ever before are active at once.
    internal sealed class SoundVoices
    {
        private SoundVoice[] _voices;
        private int[] _free;
        private int _freeCount;
        private int _high;      // slots below this index have been used at least once
        private int _active;

        public SoundVoices(int capacity)
        {
            if (capacity < 1) capacity = 1;
            _voices = new SoundVoice[capacity];
            _free = new int[capacity];
        }

        public int Count => _active;
        public int High => _high;

        public ref SoundVoice At(int slot) => ref _voices[slot];

        // Takes a free slot; the record is cleared except its generation.
        public int Reserve()
        {
            int slot;
            if (_freeCount > 0) slot = _free[--_freeCount];
            else
            {
                if (_high == _voices.Length)
                {
                    Array.Resize(ref _voices, _voices.Length * 2);
                    Array.Resize(ref _free, _free.Length * 2);
                }
                slot = _high++;
                if (_voices[slot].Generation == 0) _voices[slot].Generation = 1;
            }
            int generation = _voices[slot].Generation;
            _voices[slot] = new SoundVoice { InUse = true, Generation = generation };
            _active++;
            return slot;
        }

        // Frees the slot and invalidates the handles made for it.
        public void Free(int slot)
        {
            ref var v = ref _voices[slot];
            if (!v.InUse) return;
            int generation = v.Generation + 1;
            if (generation == 0) generation = 1;
            v = new SoundVoice { Generation = generation };
            _free[_freeCount++] = slot;
            _active--;
        }

        public bool IsLive(int slot, int generation)
        {
            return slot >= 0 && slot < _high && _voices[slot].InUse && _voices[slot].Generation == generation;
        }
    }
}
