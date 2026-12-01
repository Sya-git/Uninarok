namespace Uninarok.Audio.Testing
{
    // SPEC-0013 FR-10, plan 4.11. A clock the test moves by hand.
    public sealed class ManualSoundClock : ISoundClock
    {
        public double NowSeconds { get; set; }
    }
}
