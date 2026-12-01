using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-5, FR-6, FR-7, FR-11, FR-12: every default of plan 4.1.
    public class SoundDataDefaultsTests
    {
        [Test]
        public void SoundCue_Defaults()
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            try
            {
                Assert.AreEqual(1f, cue.BaseVolume);
                Assert.AreEqual(0f, cue.PitchVariation);
                Assert.AreEqual(4, cue.MaxCopies);
                Assert.AreEqual(128, cue.Priority);
            }
            finally { Object.DestroyImmediate(cue); }
        }

        [Test]
        public void SoundSettings_Defaults()
        {
            var s = ScriptableObject.CreateInstance<SoundSettings>();
            try
            {
                Assert.AreEqual("MasterVolume", s.MasterVolumeParameter);
                Assert.AreEqual(1f, s.MasterVolume);
                Assert.AreEqual(100f, s.LoadingDelayMs);
                Assert.AreEqual(32, s.OnDemandCapacity);
                Assert.AreEqual(64, s.Warm3D);
                Assert.AreEqual(8, s.WarmUi);

                Assert.AreEqual(0, s.Priority.UiPriority);
                Assert.AreEqual(64, s.Priority.OwnCharacterBoost);
                Assert.AreEqual(1, s.Priority.MostImportantNonUi);

                Assert.AreEqual(5f, s.Spatial.BothEarsRadiusCells);
                Assert.AreEqual(16f, s.Spatial.FullPanCells);
                Assert.AreEqual(20f, s.Spatial.SilentCells);
                Assert.AreEqual(0.5f, s.Spatial.CellSize);
            }
            finally { Object.DestroyImmediate(s); }
        }

        [Test]
        public void SoundSpatialData_Default_CurvesAreLinear()
        {
            var d = SoundSpatialData.Default;
            Assert.AreEqual(1f, d.FallOff.Evaluate(0f), 1e-4f);
            Assert.AreEqual(0.5f, d.FallOff.Evaluate(0.5f), 1e-4f);
            Assert.AreEqual(0f, d.FallOff.Evaluate(1f), 1e-4f);
            Assert.AreEqual(0f, d.BlendShape.Evaluate(0f), 1e-4f);
            Assert.AreEqual(0.5f, d.BlendShape.Evaluate(0.5f), 1e-4f);
            Assert.AreEqual(1f, d.BlendShape.Evaluate(1f), 1e-4f);
        }

        [Test]
        public void SoundSettings_Changed_RaisedFromOnValidate()
        {
            var s = ScriptableObject.CreateInstance<SoundSettings>();
            try
            {
                int n = 0;
                s.Changed += () => n++;
                typeof(SoundSettings).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(s, null);
                Assert.AreEqual(1, n);
            }
            finally { Object.DestroyImmediate(s); }
        }
    }
}
