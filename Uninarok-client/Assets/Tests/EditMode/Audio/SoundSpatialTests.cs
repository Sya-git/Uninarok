using System.Collections.Generic;
using System.Reflection;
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

        // ---- dev override and settings change on the centre (T5.7, FR-7, FR-8, FR-12, D6, D21) ----

        static void RaiseChanged(SoundSettings settings)
        {
            // OnValidate is what the editor calls when the asset is edited; it raises Changed.
            typeof(SoundSettings).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(settings, null);
        }

        static AudioSource PlayOne(SoundCentreKit kit, SoundCentre centre)
        {
            var cue = kit.Cue("spatial-test");
            kit.Preload(cue);
            centre.PlayAt(cue, new Vector3(5f, 0f, 0f));
            kit.Frame();
            var active = kit.Active();
            Assert.AreEqual(1, active.Count);
            return active[0];
        }

        [Test]
        public void SpatialInForce_WithoutOverride_IsTheSettingsData()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                var d = centre.SpatialInForce;
                Assert.AreEqual(5f, d.BothEarsRadiusCells, Tol);
                Assert.AreEqual(16f, d.FullPanCells, Tol);
                Assert.AreEqual(20f, d.SilentCells, Tol);
                Assert.AreEqual(0.5f, d.CellSize, Tol);
            }
        }

        [Test]
        public void SetSpatialOverride_SpatialInForceReturnsIt_ClearReturnsTheSettings()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                var d = centre.SpatialInForce;
                d.FullPanCells = 10f;
                d.BlendShape = BendedBlendShape();

                Assert.IsTrue(centre.SetSpatialOverride(d));
                var inForce = centre.SpatialInForce;
                Assert.AreEqual(10f, inForce.FullPanCells, Tol);
                Assert.IsTrue(SameCurve(BendedBlendShape(), inForce.BlendShape));
                Assert.AreEqual(16f, kit.Settings.Spatial.FullPanCells, Tol, "the settings are never written");

                centre.ClearSpatialOverride();
                Assert.AreEqual(16f, centre.SpatialInForce.FullPanCells, Tol);
                Assert.IsTrue(SameCurve(kit.Settings.Spatial.BlendShape, centre.SpatialInForce.BlendShape));
            }
        }

        [Test]
        public void InvalidOverride_IsRefusedWithOneWarning_AndTheDataInForceIsKept()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                var source = PlayOne(kit, centre);
                var before = source.GetCustomCurve(AudioSourceCurveType.SpatialBlend);

                var bad = centre.SpatialInForce;
                bad.BothEarsRadiusCells = 18f;
                bad.FullPanCells = 16f;
                LogAssert.Expect(LogType.Warning, new Regex(@"\[Audio\]"));
                Assert.IsFalse(centre.SetSpatialOverride(bad));
                LogAssert.NoUnexpectedReceived();

                Assert.AreEqual(5f, centre.SpatialInForce.BothEarsRadiusCells, Tol);
                Assert.IsTrue(SameCurve(before, source.GetCustomCurve(AudioSourceCurveType.SpatialBlend)));
            }
        }

        [Test]
        public void ChangedBlendShape_ChangesOnlyTheBlend_OnPlayingAndPooledSources()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                var playing = PlayOne(kit, centre);
                var rolloff = playing.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
                var blend = playing.GetCustomCurve(AudioSourceCurveType.SpatialBlend);
                float min = playing.minDistance, max = playing.maxDistance;

                var d = centre.SpatialInForce;
                d.BlendShape = BendedBlendShape();
                Assert.IsTrue(centre.SetSpatialOverride(d));

                Assert.IsTrue(SameCurve(rolloff, playing.GetCustomCurve(AudioSourceCurveType.CustomRolloff)), "rolloff unchanged");
                Assert.IsFalse(SameCurve(blend, playing.GetCustomCurve(AudioSourceCurveType.SpatialBlend)), "blend changed");
                Assert.AreEqual(min, playing.minDistance, Tol);
                Assert.AreEqual(max, playing.maxDistance, Tol);

                var expected = SoundSpatial.Build(centre.SpatialInForce).Blend;
                int configured = 0;
                var all = new List<AudioSource>();
                kit.RootObject.GetComponentsInChildren(true, all);
                foreach (var s in all)
                {
                    if (s.rolloffMode != AudioRolloffMode.Custom) continue;   // the UI pool's sources are never configured
                    configured++;
                    Assert.IsTrue(SameCurve(expected, s.GetCustomCurve(AudioSourceCurveType.SpatialBlend)), s.name);
                }
                Assert.Greater(configured, 1, "idle pooled 3D sources too");
            }
        }

        [Test]
        public void OverrideDistances_ReachEveryPooledSource_AndClearRestoresThem()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                var d = centre.SpatialInForce;
                d.FullPanCells = 10f;
                Assert.IsTrue(centre.SetSpatialOverride(d));
                var all = new List<AudioSource>();
                kit.RootObject.GetComponentsInChildren(true, all);
                var expected = SoundSpatial.Build(centre.SpatialInForce);
                foreach (var s in all)
                {
                    if (s.rolloffMode != AudioRolloffMode.Custom) continue;
                    Assert.IsTrue(SameCurve(expected.Blend, s.GetCustomCurve(AudioSourceCurveType.SpatialBlend)), s.name);
                }

                centre.ClearSpatialOverride();
                var restored = SoundSpatial.Build(centre.SpatialInForce);
                foreach (var s in all)
                {
                    if (s.rolloffMode != AudioRolloffMode.Custom) continue;
                    Assert.IsTrue(SameCurve(restored.Blend, s.GetCustomCurve(AudioSourceCurveType.SpatialBlend)), s.name);
                }
            }
        }

        [Test]
        public void SettingsChanged_RebuildsTheCurves_AndAnOverrideStaysInForce()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                var playing = PlayOne(kit, centre);

                var spatial = kit.Settings.Spatial;
                spatial.FullPanCells = 15f;
                kit.Settings.Spatial = spatial;
                RaiseChanged(kit.Settings);

                Assert.AreEqual(15f, centre.SpatialInForce.FullPanCells, Tol);
                Assert.IsTrue(SameCurve(SoundSpatial.Build(spatial).Blend, playing.GetCustomCurve(AudioSourceCurveType.SpatialBlend)));

                var d = centre.SpatialInForce;
                d.FullPanCells = 12f;
                Assert.IsTrue(centre.SetSpatialOverride(d));
                spatial.FullPanCells = 17f;
                kit.Settings.Spatial = spatial;
                RaiseChanged(kit.Settings);
                Assert.AreEqual(12f, centre.SpatialInForce.FullPanCells, Tol, "the override stays in force");

                centre.ClearSpatialOverride();
                Assert.AreEqual(17f, centre.SpatialInForce.FullPanCells, Tol);
            }
        }

        [Test]
        public void SettingsChanged_RewritesTheDefaultVolumesToTheMixers()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                centre.Tick();
                centre.SetCategoryVolume(kit.Units, 0.1f);

                kit.Settings.Categories = new[]
                {
                    new CategoryVolume { Category = kit.Effects, Volume = 1f },
                    new CategoryVolume { Category = kit.Units, Volume = 0.5f },
                    new CategoryVolume { Category = kit.Ui, Volume = 1f },
                };
                int changes = 0;
                centre.VolumesChanged += () => changes++;
                RaiseChanged(kit.Settings);

                Assert.AreEqual(0.5f, centre.VolumeOf(kit.Units), Tol);
                Assert.AreEqual(1, changes);
            }
        }

        [Test]
        public void FillDebug_ListsAPlayingVoiceWithDistanceAndCurveValues_FR8()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                var source = PlayOne(kit, centre);   // 5 units = 10 cells to the right of the listener at the origin

                var list = new List<SoundDebugInfo>();
                centre.FillDebug(list);

                Assert.AreEqual(1, list.Count);
                var info = list[0];
                Assert.AreEqual("spatial-test", info.CueName);
                Assert.AreEqual("point", info.Place);
                Assert.AreEqual(10f, info.DistanceCells, Tol);
                Assert.AreEqual(5f / 11f, info.BlendAtDistance, 0.01f);   // linear from 5 to 16 cells
                Assert.AreEqual(info.BlendAtDistance, info.SourceBlend, 0.01f);
                Assert.AreEqual(source.maxDistance, info.MaxDistance, Tol);
                Assert.AreEqual(source.priority, info.Priority);
                Assert.IsTrue(info.FireAndForget);
            }
        }
    }
}
