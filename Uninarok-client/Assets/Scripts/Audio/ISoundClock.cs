namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-10, plan 4.5. The game uses Time.unscaledTimeAsDouble; tests use a manual clock.
    public interface ISoundClock
    {
        double NowSeconds { get; }
    }
}
