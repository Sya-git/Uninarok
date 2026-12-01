using NUnit.Framework;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-6, FR-10, plan 4.7 (SoundPriority).
    public class SoundPriorityTests
    {
        const string Pending = "pending T2.9";

        [Test, Ignore(Pending)]
        public void Of_Ui_IsUiPriority()
        {
            Assert.AreEqual(0, SoundPriority.Of(SoundPriorityRule.Default, 128, true, false));
        }

        [Test, Ignore(Pending)]
        public void Of_Ui_IgnoresOwnCharacterAndCuePriority()
        {
            Assert.AreEqual(0, SoundPriority.Of(SoundPriorityRule.Default, 250, true, true));
        }

        [Test, Ignore(Pending)]
        public void Of_OwnCharacter128_Is64()
        {
            Assert.AreEqual(64, SoundPriority.Of(SoundPriorityRule.Default, 128, false, true));
        }

        [Test, Ignore(Pending)]
        public void Of_OwnCharacter30_ClampsToMostImportantNonUi()
        {
            Assert.AreEqual(1, SoundPriority.Of(SoundPriorityRule.Default, 30, false, true));
        }

        [Test, Ignore(Pending)]
        public void Of_Monster128_Is128()
        {
            Assert.AreEqual(128, SoundPriority.Of(SoundPriorityRule.Default, 128, false, false));
        }

        [Test, Ignore(Pending)]
        public void Of_NonUi_NeverBelowMostImportantNonUi()
        {
            Assert.AreEqual(1, SoundPriority.Of(SoundPriorityRule.Default, 0, false, false));
            Assert.AreEqual(1, SoundPriority.Of(SoundPriorityRule.Default, -10, false, true));
        }

        [Test, Ignore(Pending)]
        public void Of_OverMaximum_ClampsTo256()
        {
            Assert.AreEqual(256, SoundPriority.Of(SoundPriorityRule.Default, 300, false, false));
            Assert.AreEqual(256, SoundPriority.Of(SoundPriorityRule.Default, 400, false, true));
        }

        [Test, Ignore(Pending)]
        public void Of_ChangedOwnCharacterBoost_ChangesResult()
        {
            var rule = SoundPriorityRule.Default;
            rule.OwnCharacterBoost = 20;
            Assert.AreEqual(108, SoundPriority.Of(rule, 128, false, true));
        }
    }
}
