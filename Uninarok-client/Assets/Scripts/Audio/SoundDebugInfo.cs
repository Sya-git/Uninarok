#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-8 (6), plan 4.6 and 4.10. One playing voice as the F8 list shows it. Dev only.
    public struct SoundDebugInfo
    {
        public string CueName;
        public string Category;            // the category's Id
        public string Place;               // "point", "unit" or "ui"
        public string UnitName;            // Place "unit": the followed transform's name, else null
        public float DistanceCells;        // ground distance from the listener, in cells (0 for ui)
        public float GivenVolume;
        public float VolumeAtDistance;     // SoundSpatial.VolumeAt on the curves in force (1 for ui)
        public float BlendAtDistance;      // SoundSpatial.BlendAt on the curves in force (0 for ui)
        public float SourceBlend;          // the source's own spatial blend read back at that distance
        public float MinDistance;          // the source's engine settings
        public float MaxDistance;
        public AudioRolloffMode Rolloff;
        public int Priority;
        public bool IsVirtual;
        public bool FireAndForget;         // false: handle-bearing
        public bool Loop;
        public float AgeSeconds;
    }

    // SPEC-0013 FR-8 (6), plan 4.10. One open preload request as the F8 list shows it. Dev only.
    public struct SoundPreloadInfo
    {
        public PreloadScope Scope;
        public int Cues;                   // distinct cues the request holds
        public bool Done;                  // every cue Ready or Failed
    }

    // One cue the table has loaded or loading. Dev only.
    public struct SoundCueInfo
    {
        public string Name;
        public SoundLoadState State;
        public int Holds;                  // preload requests holding it
        public int Playing;                // active voices
        public bool Always;                // held by a Session request
        public long Bytes;                 // Profiler.GetRuntimeMemorySizeLong of its loaded clips
    }

    // The stored volume of the master or a category and the dB written to its mixer. Dev only.
    public struct SoundVolumeInfo
    {
        public string Name;
        public float Volume;
        public float Decibels;
    }

    // The centre-wide part of the F8 list, filled by SoundCentre.FillDebugState (reuse one instance: lists are cleared, not recreated).
    public sealed class SoundDebugState
    {
        public readonly List<SoundPreloadInfo> Preloads = new List<SoundPreloadInfo>();
        public readonly List<SoundCueInfo> LoadedCues = new List<SoundCueInfo>();
        public readonly List<string> OnDemand = new List<string>();      // oldest first
        public int OnDemandCapacity;
        public readonly List<SoundVolumeInfo> Volumes = new List<SoundVolumeInfo>();   // master first, then the categories
        public long ResidentBytes;                                      // sum over LoadedCues

        public void Clear()
        {
            Preloads.Clear();
            LoadedCues.Clear();
            OnDemand.Clear();
            Volumes.Clear();
            OnDemandCapacity = 0;
            ResidentBytes = 0;
        }
    }
}
#endif
