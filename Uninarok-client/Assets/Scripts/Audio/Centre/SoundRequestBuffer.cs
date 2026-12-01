using System;
using UnityEngine;

namespace Uninarok.Audio
{
    internal enum SoundPlaceKind { Position, Unit, Ui }

    // One request of a frame (plan 4.6). Slot and Generation are used by handle-bearing requests only.
    internal struct SoundRequest
    {
        public SoundCue Cue;
        public SoundCategory Category;
        public SoundPlaceKind Kind;
        public Vector3 Position;   // Kind Position
        public Transform Unit;     // Kind Unit
        public float Volume;
        public bool Loop;
        public int Slot;
        public int Generation;
    }

    // SPEC-0013 FR-6 (b), plan 4.6, D16. Stub: the implementation is T5.2.
    internal sealed class SoundRequestBuffer
    {
        public SoundRequestBuffer(int capacity)
        {
            throw new NotImplementedException();
        }

        // Fire-and-forget entries after merging (one per cue), in order of first request.
        public int OneShotCount { get { throw new NotImplementedException(); } }
        // Handle-bearing entries, never merged.
        public int HandleCount { get { throw new NotImplementedException(); } }

        // Adds a fire-and-forget request; merges with an entry of the same cue this frame:
        // volume is the higher one, place is the one nearest the listener (ground distance, UI is 0).
        public void AddOneShot(in SoundRequest request, Vector3 listenerPosition)
        {
            throw new NotImplementedException();
        }

        public void AddHandle(in SoundRequest request)
        {
            throw new NotImplementedException();
        }

        public SoundRequest GetOneShot(int index)
        {
            throw new NotImplementedException();
        }

        public SoundRequest GetHandle(int index)
        {
            throw new NotImplementedException();
        }

        // Cancels a handle-bearing request still in the buffer; false when not found.
        public bool CancelHandle(int slot, int generation)
        {
            throw new NotImplementedException();
        }

        public void Clear()
        {
            throw new NotImplementedException();
        }
    }
}
