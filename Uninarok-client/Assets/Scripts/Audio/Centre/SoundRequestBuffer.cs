using System;
using System.Collections.Generic;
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

    // SPEC-0013 FR-6 (b), plan 4.6, D16. Fire-and-forget requests of a frame merge per cue; handle-bearing ones
    // are kept apart and never merged. Preallocated; it grows only when a frame exceeds the capacity ever seen.
    internal sealed class SoundRequestBuffer
    {
        private readonly Dictionary<SoundCue, int> _indexByCue;
        private SoundRequest[] _oneShots;
        private SoundRequest[] _handles;
        private int _oneShotCount;
        private int _handleCount;

        public SoundRequestBuffer(int capacity)
        {
            if (capacity < 1) capacity = 1;
            _indexByCue = new Dictionary<SoundCue, int>(capacity);
            _oneShots = new SoundRequest[capacity];
            _handles = new SoundRequest[capacity];
        }

        // Fire-and-forget entries after merging (one per cue), in order of first request.
        public int OneShotCount { get { return _oneShotCount; } }
        // Handle-bearing entries, never merged.
        public int HandleCount { get { return _handleCount; } }

        // Adds a fire-and-forget request; merges with an entry of the same cue this frame:
        // volume is the higher one, place is the one nearest the listener (ground distance, UI is 0).
        public void AddOneShot(in SoundRequest request, Vector3 listenerPosition)
        {
            if (_indexByCue.TryGetValue(request.Cue, out int index))
            {
                ref SoundRequest entry = ref _oneShots[index];
                if (request.Volume > entry.Volume) entry.Volume = request.Volume;
                if (GroundDistance(request, listenerPosition) < GroundDistance(entry, listenerPosition))
                {
                    entry.Kind = request.Kind;
                    entry.Position = request.Position;
                    entry.Unit = request.Unit;
                }
                return;
            }

            if (_oneShotCount == _oneShots.Length) Array.Resize(ref _oneShots, _oneShots.Length * 2);
            _oneShots[_oneShotCount] = request;
            _indexByCue.Add(request.Cue, _oneShotCount);
            _oneShotCount++;
        }

        public void AddHandle(in SoundRequest request)
        {
            if (_handleCount == _handles.Length) Array.Resize(ref _handles, _handles.Length * 2);
            _handles[_handleCount++] = request;
        }

        public SoundRequest GetOneShot(int index)
        {
            return _oneShots[index];
        }

        public SoundRequest GetHandle(int index)
        {
            return _handles[index];
        }

        // Cancels a handle-bearing request still in the buffer; false when not found.
        public bool CancelHandle(int slot, int generation)
        {
            for (int i = 0; i < _handleCount; i++)
            {
                if (_handles[i].Slot != slot || _handles[i].Generation != generation) continue;
                _handleCount--;
                for (int j = i; j < _handleCount; j++) _handles[j] = _handles[j + 1];
                _handles[_handleCount] = default;
                return true;
            }
            return false;
        }

        public void Clear()
        {
            // Drop the references so a frame's cues and unit transforms are not kept alive.
            Array.Clear(_oneShots, 0, _oneShotCount);
            Array.Clear(_handles, 0, _handleCount);
            _oneShotCount = 0;
            _handleCount = 0;
            _indexByCue.Clear();
        }

        // Ground distance (x, z); a UI place is 0; a destroyed unit is infinitely far.
        private static float GroundDistance(in SoundRequest r, Vector3 listener)
        {
            Vector3 p;
            switch (r.Kind)
            {
                case SoundPlaceKind.Ui:
                    return 0f;
                case SoundPlaceKind.Unit:
                    if (r.Unit == null) return float.PositiveInfinity;
                    p = r.Unit.position;
                    break;
                default:
                    p = r.Position;
                    break;
            }
            float dx = p.x - listener.x;
            float dz = p.z - listener.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
