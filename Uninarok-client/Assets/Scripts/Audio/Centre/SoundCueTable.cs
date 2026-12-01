using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-10, plan 4.5, D10, D19. One row per cue seen: Holds (preload requests),
    // OnDemand (in the on-demand list), Playing (active voices), State. A cue loads on its first
    // reason to be loaded and unloads when Holds == 0, it is not on demand and nothing plays it.
    // STUB (T4.4): signatures only; T4.5 implements it.
    internal sealed class SoundCueTable
    {
        public SoundCueTable(ISoundClipLoader loader, int onDemandCapacity)
        {
            throw new NotImplementedException();
        }

        // Preload: one hold per distinct cue, Remaining = cues not Ready. Map slots end with EndMapScope.
        public PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope)
        {
            throw new NotImplementedException();
        }

        // Remaining == 0; allocation-free.
        public bool IsDone(PreloadHandle handle)
        {
            throw new NotImplementedException();
        }

        // Completes when the request is done (allocates at the request only).
        public Awaitable WaitAsync(PreloadHandle handle)
        {
            throw new NotImplementedException();
        }

        // Removes the holds and invalidates the handle; a second release is ignored.
        public void Release(PreloadHandle handle)
        {
            throw new NotImplementedException();
        }

        // Releases every Map slot and empties the on-demand list; Session slots stay.
        public void EndMapScope()
        {
            throw new NotImplementedException();
        }

        // Called on every play of a cue: checks the loader (a Ready row it reports Unloaded is reset),
        // and for a cue with no hold that is not Ready puts it on the on-demand list and starts its load.
        // Returns the cue's state now: Ready (play), Loading (park), Failed (drop).
        public SoundLoadState Request(SoundCue cue)
        {
            throw new NotImplementedException();
        }

        // Advances Loading rows; a row turning Ready counts down the Remaining of the slots waiting on it.
        public void Tick()
        {
            throw new NotImplementedException();
        }

        public void VoiceStarted(SoundCue cue)
        {
            throw new NotImplementedException();
        }

        // The last voice of a cue with no hold and not on demand unloads it.
        public void VoiceEnded(SoundCue cue)
        {
            throw new NotImplementedException();
        }

        public int Holds(SoundCue cue)
        {
            throw new NotImplementedException();
        }

        public int Playing(SoundCue cue)
        {
            throw new NotImplementedException();
        }

        public bool IsOnDemand(SoundCue cue)
        {
            throw new NotImplementedException();
        }

        public int OnDemandCount
        {
            get { throw new NotImplementedException(); }
        }
    }
}
