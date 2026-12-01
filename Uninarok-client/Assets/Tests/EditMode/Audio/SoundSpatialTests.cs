using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-7, FR-10, FR-12, plan 4.8 and 6 (SoundSpatial, build-time cases).
    public class SoundSpatialTests
    {
        const float Cell = 0.5f;
        const float Tol = 0.001f;

        static float Units(float cells) => cells * Cell;

        static bool SameCurve(AnimationCurve a, AnimationCurve b)
        {
            if (a.length != b.length)
            {
                return false;
            }

            for (int i = 0; i < a.length; i++)
            {
                Keyframe x = a[i], y = b[i];
                if (!Mathf.Approximately(x.time, y.time) || !Mathf.Approximately(x.value, y.value)
                    || !Mathf.Approximately(x.inTangent, y.inTangent) || !Mathf.Approximately(x.outTangent, y.outTangent))
                {
                    return false;
                }
            }

            return true;
        }

        static SoundSpatialCurves BuildDefault() => SoundSpatial.Build(SoundSpatialData.Default);

        static AnimationCurve BendedBlendShape() =>
            new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.3f, 0.7f, 0f, 0f), new Keyframe(1f, 1f, 0f, 0f));

        static AnimationCurve BendedFallOff() =>
            new AnimationCurve(new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.5f, 0.2f, 0f, 0f), new Keyframe(1f, 0f, 0f, 0f));

        [Test]
        public void Defaults_BlendIsZeroUpToRadius()
        {
            var c = BuildDefault();
            foreach (float cells in new[] { 0f, 1f, 3f, 5f })
            {
                Assert.AreEqual(0f, SoundSpatial.BlendAt(c, Units(cells)), Tol, "cells " + cells);
            }
        }

        [Test]
        public void Defaults_BlendIsHalfAtTenAndAHalfCells()
        {
            Assert.AreEqual(0.5f, SoundSpatial.BlendAt(BuildDefault(), Units(10.5f)), Tol);
        }

        [Test]
        public void Defaults_BlendIsOneAtFullPanAndBeyond()
        {
            var c = BuildDefault();
            foreach (float cells in new[] { 16f, 18f, 20f, 30f })
            {
                Assert.AreEqual(1f, SoundSpatial.BlendAt(c, Units(cells)), Tol, "cells " + cells);
            }
        }

        [Test]
        public void Defaults_VolumeIsOneUpToRadiusThenFallsToZeroAtSilent()
        {
            var c = BuildDefault();
            foreach (float cells in new[] { 0f, 2f, 5f })
            {
                Assert.AreEqual(1f, SoundSpatial.VolumeAt(c, Units(cells)), Tol, "cells " + cells);
            }

            float previous = 1f;
            foreach (float cells in new[] { 6f, 8f, 10f, 14f, 18f, 19.5f })
            {
                float v = SoundSpatial.VolumeAt(c, Units(cells));
                Assert.Less(v, previous, "cells " + cells);
                previous = v;
            }

            Assert.AreEqual(0f, SoundSpatial.VolumeAt(c, Units(20f)), Tol);
        }

        [Test]
        public void Defaults_BlendKeysAreTheExpectedFour()
        {
            var keys = BuildDefault().Blend.keys;
            Assert.AreEqual(4, keys.Length);
            float[,] expected = { { 0f, 0f }, { 0.25f, 0f }, { 0.8f, 1f }, { 1f, 1f } };
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(expected[i, 0], keys[i].time, Tol, "time " + i);
                Assert.AreEqual(expected[i, 1], keys[i].value, Tol, "value " + i);
            }
        }

        [Test]
        public void Defaults_MinAndMaxDistanceAreInEngineUnits()
        {
            var c = BuildDefault();
            Assert.AreEqual(2.5f, c.MinDistance, Tol);
            Assert.AreEqual(10f, c.MaxDistance, Tol);
        }

        [Test]
        public void FullPan15And17_ChangeTheBlendCurve()
        {
            var baseline = BuildDefault();
            foreach (float pan in new[] { 15f, 17f })
            {
                var d = SoundSpatialData.Default;
                d.FullPanCells = pan;
                var c = SoundSpatial.Build(d);
                Assert.IsFalse(SameCurve(baseline.Blend, c.Blend), "blend, pan " + pan);
                Assert.AreEqual(1f, SoundSpatial.BlendAt(c, Units(pan)), Tol, "full at " + pan);
            }
        }

        [Test]
        public void AnotherFallOff_ChangesTheRolloffCurve()
        {
            var d = SoundSpatialData.Default;
            d.FallOff = BendedFallOff();
            var c = SoundSpatial.Build(d);
            Assert.IsFalse(SameCurve(BuildDefault().Rolloff, c.Rolloff));
        }

        [Test]
        public void AnotherBlendShape_ChangesTheBlendCurve()
        {
            var d = SoundSpatialData.Default;
            d.BlendShape = BendedBlendShape();
            var c = SoundSpatial.Build(d);
            Assert.IsFalse(SameCurve(BuildDefault().Blend, c.Blend));
        }

        [Test]
        public void CellSize1_ChangesDistancesAndCurves()
        {
            var d = SoundSpatialData.Default;
            d.CellSize = 1f;
            var c = SoundSpatial.Build(d);
            Assert.AreEqual(5f, c.MinDistance, Tol);
            Assert.AreEqual(20f, c.MaxDistance, Tol);
            Assert.AreEqual(1f, SoundSpatial.VolumeAt(c, 5f), Tol);
            Assert.AreEqual(0f, SoundSpatial.VolumeAt(c, 20f), Tol);
        }

        [Test]
        public void DataDifferingOnlyInBlendShape_ChangesOnlyTheBlendCurve()
        {
            var d = SoundSpatialData.Default;
            d.BlendShape = BendedBlendShape();
            var baseline = BuildDefault();
            var c = SoundSpatial.Build(d);
            Assert.IsTrue(SameCurve(baseline.Rolloff, c.Rolloff), "rolloff unchanged");
            Assert.IsFalse(SameCurve(baseline.Blend, c.Blend), "blend changed");
            Assert.AreEqual(baseline.MinDistance, c.MinDistance, Tol);
            Assert.AreEqual(baseline.MaxDistance, c.MaxDistance, Tol);
        }

        [Test]
        public void DataDifferingOnlyInFallOff_ChangesOnlyTheRolloffCurve()
        {
            var d = SoundSpatialData.Default;
            d.FallOff = BendedFallOff();
            var baseline = BuildDefault();
            var c = SoundSpatial.Build(d);
            Assert.IsTrue(SameCurve(baseline.Blend, c.Blend), "blend unchanged");
            Assert.IsFalse(SameCurve(baseline.Rolloff, c.Rolloff), "rolloff changed");
            Assert.AreEqual(baseline.MaxDistance, c.MaxDistance, Tol);
        }

        [Test]
        public void Radius18FullPan16_IsRefusedWithOneWarningAndDefaultsKept()
        {
            var d = SoundSpatialData.Default;
            d.BothEarsRadiusCells = 18f;
            d.FullPanCells = 16f;

            Assert.IsFalse(SoundSpatial.Validate(d, out string reason));
            Assert.IsNotEmpty(reason);

            LogAssert.Expect(LogType.Warning, new Regex(@"\[Audio\]"));
            var result = SoundSpatial.OrDefaults(d);
            LogAssert.NoUnexpectedReceived();

            Assert.AreEqual(5f, result.BothEarsRadiusCells, Tol);
            Assert.AreEqual(16f, result.FullPanCells, Tol);
            Assert.AreEqual(20f, result.SilentCells, Tol);
        }

        [Test]
        public void ValidData_IsAcceptedAndReturnedUnchangedWithoutWarning()
        {
            var d = SoundSpatialData.Default;
            Assert.IsTrue(SoundSpatial.Validate(d, out _));
            var result = SoundSpatial.OrDefaults(d);
            LogAssert.NoUnexpectedReceived();
            Assert.AreEqual(d.FullPanCells, result.FullPanCells, Tol);
        }

        [Test]
        public void Apply_ThreeDSource_ReadsBackDistancesAndCurvesAndLeavesSpreadZero()
        {
            var go = new GameObject("apply-3d", typeof(AudioSource));
            try
            {
                var source = go.GetComponent<AudioSource>();
                var curves = BuildDefault();

                SoundSourceConfig.Apply(source, curves);

                Assert.AreEqual(curves.MinDistance, source.minDistance, Tol);
                Assert.AreEqual(curves.MaxDistance, source.maxDistance, Tol);
                Assert.AreEqual(AudioRolloffMode.Custom, source.rolloffMode);
                Assert.IsTrue(SameCurve(curves.Rolloff, source.GetCustomCurve(AudioSourceCurveType.CustomRolloff)));
                Assert.IsTrue(SameCurve(curves.Blend, source.GetCustomCurve(AudioSourceCurveType.SpatialBlend)));
                Assert.AreEqual(0f, source.spread, Tol);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void UiSource_NeverConfigured_HasNoCustomCurve()
        {
            var go = new GameObject("apply-ui", typeof(AudioSource));
            try
            {
                var source = go.GetComponent<AudioSource>();
                source.spatialBlend = 0f;

                Assert.AreNotEqual(AudioRolloffMode.Custom, source.rolloffMode);
                // The engine reports the plain spatialBlend value as a one-key curve when no custom curve is set.
                var blend = source.GetCustomCurve(AudioSourceCurveType.SpatialBlend);
                Assert.LessOrEqual(blend.length, 1);
                Assert.AreEqual(0f, blend.Evaluate(0.5f), Tol);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
