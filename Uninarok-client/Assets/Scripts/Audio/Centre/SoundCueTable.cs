using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-10, plan 4.5, D10, D19, D22. One row per cue seen: Holds (preload requests),
    // OnDemand (in the on-demand list), Playing (active voices), Copies (active fire-and-forget voices),
    // Always (held by a Session request), State. A cue loads on its first reason to be loaded and unloads
    // when Holds == 0, it is not on demand and nothing plays it. Main thread only; no allocation after
    // warm-up except WaitAsync (one completion source per call).
    internal sealed class SoundCueTable
    {
        private struct Row
        {
            public SoundCue Cue;
            public int Holds;
            public int SessionHolds;
            public int Playing;
            public int Copies;
            public bool OnDemand;
            public bool InLoadingList;
            public SoundLoadState State;
            public int Mark;                 // stamp of the last Preload that counted this row (dedupe)
            public List<long> Waiting;       // (slot, generation) of the requests still counting this row
        }

        private sealed class Slot
        {
            public int Generation = 1;
            public bool InUse;
            public PreloadScope Scope;
            public int Remaining;
            public readonly List<int> Rows = new List<int>();
            public readonly List<AwaitableCompletionSource> Waiters = new List<AwaitableCompletionSource>();
        }

        private readonly ISoundClipLoader _loader;
        private readonly SoundOnDemandList _onDemand;
        private readonly Dictionary<SoundCue, int> _rowOf = new Dictionary<SoundCue, int>();
        private Row[] _rows = new Row[16];
        private int _rowCount;
        private readonly List<Slot> _slots = new List<Slot>();
        private readonly Stack<int> _freeSlots = new Stack<int>();
        private readonly List<int> _loading = new List<int>();
        private readonly List<int> _scratch = new List<int>();
        private readonly List<AwaitableCompletionSource> _toComplete = new List<AwaitableCompletionSource>();
        private int _stamp;

        public SoundCueTable(ISoundClipLoader loader, int onDemandCapacity)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _onDemand = new SoundOnDemandList(Math.Max(1, onDemandCapacity));
        }

        // Preload: one hold per distinct cue, Remaining = cues not yet finished (Ready or Failed, D22).
        // Map slots end with EndMapScope; Session slots live until released.
        public PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope)
        {
            int slotIndex = TakeSlot();
            var slot = _slots[slotIndex];
            slot.Scope = scope;
            slot.Remaining = 0;
            long waitKey = WaitKey(slotIndex, slot.Generation);

            if (++_stamp == 0) _stamp = 1;
            int count = cues != null ? cues.Count : 0;
            for (int i = 0; i < count; i++)
            {
                var cue = cues[i];
                if (cue == null) continue;
                int r = RowOf(cue);
                ref var row = ref _rows[r];
                if (row.Mark == _stamp) continue;   // same cue twice in one request: one hold
                row.Mark = _stamp;
                slot.Rows.Add(r);
                row.Holds++;
                if (scope == PreloadScope.Session) row.SessionHolds++;

                // A listed cue that gets a preload leaves the list: the request owns it now (D10).
                if (row.OnDemand)
                {
                    row.OnDemand = false;
                    _onDemand.Remove(r);
                }

                Refresh(r);
                if (_rows[r].State == SoundLoadState.Unloaded) StartLoad(r);

                ref var now = ref _rows[r];
                if (now.State != SoundLoadState.Ready && now.State != SoundLoadState.Failed)
                {
                    slot.Remaining++;
                    if (now.Waiting == null) now.Waiting = new List<long>(2);
                    now.Waiting.Add(waitKey);
                }
            }
            return new PreloadHandle(slotIndex, slot.Generation);
        }

        // Remaining == 0; allocation-free. A released or invalid handle has nothing left to wait for.
        public bool IsDone(PreloadHandle handle)
        {
            var slot = Live(handle);
            return slot == null || slot.Remaining == 0;
        }

        // Completes when the request is done, or when it is released before (allocates at the call only).
        public Awaitable WaitAsync(PreloadHandle handle)
        {
            var source = new AwaitableCompletionSource();
            var slot = Live(handle);
            if (slot == null || slot.Remaining == 0) source.SetResult();
            else slot.Waiters.Add(source);
            return source.Awaitable;
        }

        // Removes the holds and invalidates the handle; a second release (or a stale handle) is ignored.
        public void Release(PreloadHandle handle)
        {
            if (Live(handle) == null) return;
            ReleaseSlot(handle.Slot);
            CompletePending();
        }

        // Releases every Map slot and empties the on-demand list; Session slots stay. Cues still playing
        // keep their clips until their last voice ends.
        public void EndMapScope()
        {
            for (int i = 0; i < _slots.Count; i++)
                if (_slots[i].InUse && _slots[i].Scope == PreloadScope.Map) ReleaseSlot(i);

            _scratch.Clear();
            _onDemand.Clear(_scratch);
            for (int i = 0; i < _scratch.Count; i++)
            {
                int r = _scratch[i];
                _rows[r].OnDemand = false;
                TryUnload(r);
            }
            _scratch.Clear();
            CompletePending();
        }

        // Dispose of the centre: releases every slot (Map and Session) and empties the on-demand list, so every
        // cue that no voice plays is unloaded. The centre ends its voices first.
        public void ReleaseAll()
        {
            for (int i = 0; i < _slots.Count; i++)
                if (_slots[i].InUse) ReleaseSlot(i);

            _scratch.Clear();
            _onDemand.Clear(_scratch);
            for (int i = 0; i < _scratch.Count; i++)
            {
                int r = _scratch[i];
                _rows[r].OnDemand = false;
                TryUnload(r);
            }
            _scratch.Clear();
            for (int i = 0; i < _loading.Count; i++) _rows[_loading[i]].InLoadingList = false;
            _loading.Clear();
            CompletePending();
        }

        // Loads seen turning Failed (D23: the centre's LoadFailures).
        public int Failures { get; private set; }

        // Called on every play of a cue: checks the loader (a Ready row it reports Unloaded is reset, D19),
        // and for a cue with no hold that is not loaded puts it on the on-demand list and starts its load.
        // Returns the cue's state now: Ready (play), Loading (park), Failed (drop).
        public SoundLoadState Request(SoundCue cue)
        {
            if (cue == null) return SoundLoadState.Failed;
            int r = RowOf(cue);
            Refresh(r);
            if (_rows[r].State == SoundLoadState.Unloaded)
            {
                if (_rows[r].Holds == 0 && !_rows[r].OnDemand) AddOnDemand(r);
                StartLoad(r);
            }
            var state = _rows[r].State;
            CompletePending();
            return state;
        }

        // The table's view of a cue, for a parked request: never loads, never touches the list.
        // Unloaded for a cue never seen or unloaded since (an evicted cue's parked request is dropped).
        public SoundLoadState State(SoundCue cue)
        {
            return cue != null && _rowOf.TryGetValue(cue, out int r) ? _rows[r].State : SoundLoadState.Unloaded;
        }

        // Advances Loading rows; a row turning Ready (or Failed) counts down the Remaining of the
        // requests waiting on it.
        public void Tick()
        {
            int write = 0;
            for (int i = 0; i < _loading.Count; i++)
            {
                int r = _loading[i];
                if (_rows[r].State == SoundLoadState.Loading) Refresh(r);
                if (_rows[r].State == SoundLoadState.Unloaded && HasReason(r)) StartLoad(r);   // released behind our back

                if (_rows[r].State == SoundLoadState.Loading) _loading[write++] = r;
                else _rows[r].InLoadingList = false;
            }
            _loading.RemoveRange(write, _loading.Count - write);
            CompletePending();
        }

        public void VoiceStarted(SoundCue cue, bool fireAndForget = true)
        {
            if (cue == null) return;
            ref var row = ref _rows[RowOf(cue)];
            row.Playing++;
            if (fireAndForget) row.Copies++;
        }

        // The last voice of a cue with no hold and not on demand unloads it.
        public void VoiceEnded(SoundCue cue, bool fireAndForget = true)
        {
            if (cue == null || !_rowOf.TryGetValue(cue, out int r)) return;
            ref var row = ref _rows[r];
            if (row.Playing > 0) row.Playing--;
            if (fireAndForget && row.Copies > 0) row.Copies--;
            TryUnload(r);
            CompletePending();
        }

        public int Holds(SoundCue cue) => Get(cue, out int r) ? _rows[r].Holds : 0;
        public int Playing(SoundCue cue) => Get(cue, out int r) ? _rows[r].Playing : 0;
        public int Copies(SoundCue cue) => Get(cue, out int r) ? _rows[r].Copies : 0;
        public bool IsAlways(SoundCue cue) => Get(cue, out int r) && _rows[r].SessionHolds > 0;
        public bool IsOnDemand(SoundCue cue) => Get(cue, out int r) && _rows[r].OnDemand;
        public int OnDemandCount => _onDemand.Count;
        public int OnDemandCapacity => _onDemand.Capacity;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // The F8 list (FR-8): open preload requests, the cues loaded or loading, the on-demand list oldest first.
        // `into` is cleared by the caller; allocation is accepted here (dev only, four times a second).
        public void FillDebug(SoundDebugState into)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (!slot.InUse) continue;
                into.Preloads.Add(new SoundPreloadInfo { Scope = slot.Scope, Cues = slot.Rows.Count, Done = slot.Remaining == 0 });
            }
            for (int r = 0; r < _rowCount; r++)
            {
                ref var row = ref _rows[r];
                if (row.State == SoundLoadState.Unloaded || row.Cue == null) continue;
                long bytes = 0;
                if (row.State == SoundLoadState.Ready)
                {
                    int clips = row.Cue.Clips != null ? row.Cue.Clips.Length : 0;
                    for (int k = 0; k < clips; k++)
                    {
                        var clip = _loader.Clip(row.Cue, k);
                        if (clip != null) bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(clip);
                    }
                }
                into.LoadedCues.Add(new SoundCueInfo
                {
                    Name = row.Cue.name, State = row.State, Holds = row.Holds, Playing = row.Playing,
                    Always = row.SessionHolds > 0, Bytes = bytes,
                });
                into.ResidentBytes += bytes;
            }
            for (int i = 0; i < _onDemand.Count; i++)
            {
                var cue = _rows[_onDemand.At(i)].Cue;
                into.OnDemand.Add(cue != null ? cue.name : "?");
            }
            into.OnDemandCapacity = _onDemand.Capacity;
        }
#endif

        // ---- rows ----

        private bool Get(SoundCue cue, out int r)
        {
            r = -1;
            return cue != null && _rowOf.TryGetValue(cue, out r);
        }

        private int RowOf(SoundCue cue)
        {
            if (_rowOf.TryGetValue(cue, out int r)) return r;
            if (_rowCount == _rows.Length) Array.Resize(ref _rows, _rows.Length * 2);
            r = _rowCount++;
            _rows[r] = new Row { Cue = cue, State = SoundLoadState.Unloaded };
            _rowOf.Add(cue, r);
            return r;
        }

        private bool HasReason(int r)
        {
            ref var row = ref _rows[r];
            return row.Holds > 0 || row.OnDemand || row.Playing > 0;
        }

        // Re-reads a row the table believes loading or loaded from the loader (D19).
        private void Refresh(int r)
        {
            ref var row = ref _rows[r];
            if (row.State == SoundLoadState.Unloaded) return;
            var s = _loader.State(row.Cue);
            if (s == row.State) return;
            row.State = s;
            if (s == SoundLoadState.Failed) Failures++;
            if (s == SoundLoadState.Ready || s == SoundLoadState.Failed) ResolveWaiting(r);
        }

        private void StartLoad(int r)
        {
            ref var row = ref _rows[r];
            _loader.Load(row.Cue);
            row.State = SoundLoadState.Loading;
            Refresh(r);
            ref var now = ref _rows[r];
            if (now.State == SoundLoadState.Loading && !now.InLoadingList)
            {
                now.InLoadingList = true;
                _loading.Add(r);
            }
        }

        private void AddOnDemand(int r)
        {
            _rows[r].OnDemand = true;
            if (_onDemand.Add(r, out int evicted) && evicted >= 0)
            {
                _rows[evicted].OnDemand = false;
                TryUnload(evicted);   // or when its last voice ends
            }
        }

        private void TryUnload(int r)
        {
            ref var row = ref _rows[r];
            if (row.Holds > 0 || row.OnDemand || row.Playing > 0) return;
            if (row.State == SoundLoadState.Unloaded) return;
            _loader.Unload(row.Cue);
            row.State = SoundLoadState.Unloaded;
            row.Waiting?.Clear();   // no request holds it, so every waiting entry is stale
        }

        // Every live request waiting on this row counts it as finished (Ready or Failed, D22).
        private void ResolveWaiting(int r)
        {
            var waiting = _rows[r].Waiting;
            if (waiting == null) return;
            for (int i = 0; i < waiting.Count; i++)
            {
                long key = waiting[i];
                int s = (int)(key >> 32);
                int generation = (int)key;
                var slot = _slots[s];
                if (!slot.InUse || slot.Generation != generation || slot.Remaining == 0) continue;
                if (--slot.Remaining == 0) MoveWaiters(slot);
            }
            waiting.Clear();
        }

        // ---- slots ----

        private static long WaitKey(int slot, int generation) => ((long)slot << 32) | (uint)generation;

        private Slot Live(PreloadHandle handle)
        {
            if (!handle.IsValid || handle.Slot < 0 || handle.Slot >= _slots.Count) return null;
            var slot = _slots[handle.Slot];
            return slot.InUse && slot.Generation == handle.Generation ? slot : null;
        }

        private int TakeSlot()
        {
            int i;
            if (_freeSlots.Count > 0) i = _freeSlots.Pop();
            else
            {
                i = _slots.Count;
                _slots.Add(new Slot());
            }
            _slots[i].InUse = true;
            return i;
        }

        private void ReleaseSlot(int i)
        {
            var slot = _slots[i];
            for (int k = 0; k < slot.Rows.Count; k++)
            {
                int r = slot.Rows[k];
                ref var row = ref _rows[r];
                if (row.Holds > 0) row.Holds--;
                if (slot.Scope == PreloadScope.Session && row.SessionHolds > 0) row.SessionHolds--;
                TryUnload(r);
            }
            slot.Rows.Clear();
            slot.Remaining = 0;
            MoveWaiters(slot);   // an awaiter of a released request is not left hanging
            slot.InUse = false;
            if (++slot.Generation == 0) slot.Generation = 1;   // old handles and waiting entries go stale
            _freeSlots.Push(i);
        }

        private void MoveWaiters(Slot slot)
        {
            for (int i = 0; i < slot.Waiters.Count; i++) _toComplete.Add(slot.Waiters[i]);
            slot.Waiters.Clear();
        }

        // Completions run last, once the table is consistent: a continuation may call back into it.
        private void CompletePending()
        {
            while (_toComplete.Count > 0)
            {
                int last = _toComplete.Count - 1;
                var source = _toComplete[last];
                _toComplete.RemoveAt(last);
                source.TrySetResult();
            }
        }
    }
}
