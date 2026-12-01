using NUnit.Framework;
using Uninarok.Audio.Editor;

namespace Uninarok.Audio.Tests
{
    // T7.14: the SoundSettings inspector message (SPEC-0013 FR-7, FR-12).
    public sealed class SoundSettingsEditorTests
    {
        [Test]
        public void InvalidRadius18FullPan16_ShowsMessage_FR7()
        {
            var d = SoundSpatialData.Default;
            d.BothEarsRadiusCells = 18f;
            d.FullPanCells = 16f;

            Assert.AreEqual(
                "Invalid spatial settings: both-ears radius (18) must be less than full pan (16). The defaults are used.",
                SoundSettingsEditor.WarningMessage(d));
        }

        [Test]
        public void ValidDefaults_NoMessage_FR7()
        {
            Assert.IsNull(SoundSettingsEditor.WarningMessage(SoundSpatialData.Default));
        }
    }
}
