using Unity.Profiling;
using Unity.Scripting.LifecycleManagement;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-9, plan 4.6: the profiler markers of the centre's per-frame work.
    [NoAutoStaticsCleanup] // read-only markers, nothing to reset
    internal static class SoundMarkers
    {
        internal static readonly ProfilerMarker Tick = new ProfilerMarker("Sound.Tick");
        internal static readonly ProfilerMarker Flush = new ProfilerMarker("Sound.Flush");
        internal static readonly ProfilerMarker Follow = new ProfilerMarker("Sound.Follow");
    }
}
