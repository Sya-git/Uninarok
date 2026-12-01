namespace Uninarok.Audio
{
    // SPEC-0013 FR-5, FR-12, plan 4.7. Maps a 0..1 volume to the mixer's attenuation in dB.
    public static class SoundMixerLevel
    {
        public const float SilentDecibels = -80f;   // the mixer's floor

        // <= 0 -> -80; else max(-80, 20 * log10(min(volume, 1))). 1 -> 0 dB, 0.5 -> -6.02 dB.
        public static float ToDecibels(float volume)
        {
            if (volume <= 0f)
            {
                return SilentDecibels;
            }

            return (float)System.Math.Max(SilentDecibels, 20.0 * System.Math.Log10(System.Math.Min(volume, 1f)));
        }
    }
}
