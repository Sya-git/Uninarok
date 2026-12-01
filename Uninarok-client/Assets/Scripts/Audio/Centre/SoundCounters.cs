namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-6, plan 4.6. Counts of requests the centre dropped; written by the centre only.
    public sealed class SoundCounters
    {
        public int DroppedLoads { get; internal set; }        // not ready within the loading delay (FR-4 (3))
        public int DroppedCopies { get; internal set; }       // cue already at its maximum copies (FR-6 (c))
        public int DroppedSilent { get; internal set; }       // at or beyond the silent distance (FR-6 (d))
        public int DroppedZeroVolume { get; internal set; }   // given volume 0 (FR-6 (d))
        public int DroppedMuted { get; internal set; }        // stored master or category volume 0 (FR-6 (d))
        public int LoadFailures { get; internal set; }        // cue whose clips failed to load
    }
}
