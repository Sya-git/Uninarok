using NUnit.Framework;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-5, FR-10, FR-12, plan 6 (SoundMixerLevelTests).
    [Ignore("pending T2.7")]
    public class SoundMixerLevelTests
    {
        [Test]
        public void ToDecibels_Zero_IsSilent()
        {
            Assert.AreEqual(-80f, SoundMixerLevel.ToDecibels(0f));
        }

        [Test]
        public void ToDecibels_Negative_IsSilent()
        {
            Assert.AreEqual(-80f, SoundMixerLevel.ToDecibels(-0.5f));
        }

        [Test]
        public void ToDecibels_One_IsZeroDecibels()
        {
            Assert.AreEqual(0f, SoundMixerLevel.ToDecibels(1f), 1e-4f);
        }

        [Test]
        public void ToDecibels_Half_IsMinus6_02()
        {
            Assert.AreEqual(-6.02f, SoundMixerLevel.ToDecibels(0.5f), 0.01f);
        }

        [Test]
        public void ToDecibels_VerySmall_ClampsToSilent()
        {
            Assert.AreEqual(-80f, SoundMixerLevel.ToDecibels(0.0001f), 1e-3f);
        }

        [Test]
        public void ToDecibels_AboveOne_IsZeroDecibels()
        {
            Assert.AreEqual(0f, SoundMixerLevel.ToDecibels(2f), 1e-4f);
        }

        [Test]
        public void ToDecibels_IsMonotonicOverZeroToOne()
        {
            float previous = SoundMixerLevel.ToDecibels(0f);
            for (int i = 1; i <= 100; i++)
            {
                float current = SoundMixerLevel.ToDecibels(i / 100f);
                Assert.GreaterOrEqual(current, previous, "step " + i);
                previous = current;
            }
        }
    }
}
