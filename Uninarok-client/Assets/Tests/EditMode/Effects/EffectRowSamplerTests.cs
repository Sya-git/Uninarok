using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Uninarok.Effects.Tests
{
    /// <summary>
    /// Fixa a amostragem das linhas `part`, `ring` e `spr` (SPEC-0012 FR-12, FR-13, FR-10; plano 4.13, D51;
    /// effect-parameters.md). Os dados são montados em código, como o RoEffectRowParser os grava.
    /// Células viram unidades por 0,5 (RoUnits.GatCell); x continua x, y (chão) vira z e a altura vira y.
    /// Não são fixados: os canais de sorteio, o zero e o sentido do ângulo na tela e o valor de campos de uma amostra invisível.
    /// </summary>
    public class EffectRowSamplerTests
    {
        const float Tol = 2e-3f;
        const float Cell = 0.5f;
        const float Tick = 0.016f;
        const float NearEnd = 0.9999f;
        const uint Seed = 7u;

        static Vector3 Anchor => new Vector3(10f, 20f, 30f);            // propriedade: campo estático daria UAL0010

        EffectSettings settings;

        [SetUp] public void SetUp() => settings = ScriptableObject.CreateInstance<EffectSettings>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(settings);

        static EffectRange Fixed(float v) => new EffectRange { Min = v, Max = v };
        static EffectRange Between(float min, float max) => new EffectRange { Min = min, Max = max };
        static EffectAxis Axis(float start, float end) => new EffectAxis { Start = Fixed(start), End = Fixed(end) };

        /// <summary>Uma `part` de textura, 35 px (uma célula) de lado, vida de 1 s.</summary>
        static EffectRowData Part() => new EffectRowData { SizeX = Axis(35f, 35f), SizeY = Axis(35f, 35f), TextureCount = 1 };

        /// <summary>Um `spr`: o sprite vem da coluna do arquivo e não há parâmetro de tamanho.</summary>
        static EffectRowData Spr() => new EffectRowData { SpriteName = "x" };

        static EffectView View() => new EffectView { Right = Vector3.right, Up = Vector3.up, Forward = Vector3.forward };

        EffectRowSample Sample(EffectRowData d, float age, int copy = 0, uint seed = Seed)
        {
            EffectRowSampler.Sample(d, settings, copy, age, seed, Anchor, Anchor, View(), out var q);
            return q;
        }

        EffectRowSample Travel(EffectRowData d, float age, Vector3 other, int copy = 0)
        {
            EffectRowSampler.Sample(d, settings, copy, age, Seed, Anchor, other, View(), out var q);
            return q;
        }

        EffectRingSample Ring(EffectRowData d, float age, int copy = 0, uint seed = Seed)
        {
            EffectRowSampler.SampleRing(d, settings, copy, age, seed, Anchor, out var r);
            return r;
        }

        static void AreClose(Vector3 expected, Vector3 actual, string message = null)
            => Assert.AreEqual(0f, (expected - actual).magnitude, Tol, $"{message} esperado {expected:F4}, veio {actual:F4}");

        // ----- posição -----

        [Test, Ignore("pending T13.6")]
        public void Part_Position_FixedValue_IsAddedToTheAnchorInUnits_FR12()
        {
            var d = Part();
            d.PosX = Axis(2f, 2f); d.PosY = Axis(4f, 4f); d.PosZ = Axis(6f, 6f);
            foreach (float age in new[] { 0f, 0.5f, NearEnd })
            {
                var q = Sample(d, age);
                Assert.IsTrue(q.Visible);
                AreClose(Anchor + new Vector3(2f, 6f, 4f) * Cell, q.Pivot, "idade " + age);
            }
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Position_StartToEnd_IsLinearOverTheCopyLife_FR12()
        {
            var d = Part();
            d.Duration = Fixed(2000f);
            d.PosX = Axis(2f, 6f); d.PosY = Axis(1f, 3f); d.PosZ = Axis(0f, 4f);
            AreClose(Anchor + new Vector3(2f, 0f, 1f) * Cell, Sample(d, 0f).Pivot);
            AreClose(Anchor + new Vector3(4f, 2f, 2f) * Cell, Sample(d, 1f).Pivot);
            AreClose(Anchor + new Vector3(6f, 4f, 3f) * Cell, Sample(d, 2f * NearEnd).Pivot);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Visible_OnlyWhileTheCopyLives_FR12()
        {
            var d = Part();
            Assert.IsTrue(Sample(d, 0.5f).Visible);
            Assert.IsFalse(Sample(d, 1.1f).Visible);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Position_Smooth_UsesTheLogCurve_OnlyOnItsAxis_FR12()
        {
            var d = Part();
            d.PosY = Axis(0f, 10f); d.PosZ = Axis(0f, 10f);
            d.PosZ.Smooth = true;
            var q = Sample(d, 0.5f);
            Assert.AreEqual(Anchor.z + 5f * Cell, q.Pivot.z, Tol, "y linear");
            Assert.AreEqual(Anchor.y + 10f * Mathf.Log10(5.5f) * Cell, q.Pivot.y, Tol, "z suavizado: log10(1 + 9p)");
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Position_OneDraw_IsTheSameAtBothEnds_FR12()
        {
            var d = Part();
            d.PosX = new EffectAxis { Start = Between(-4f, 4f), End = Between(-4f, 4f), OneDraw = true };
            bool differs = false;
            float first = Sample(d, 0f, 0, 1u).Pivot.x;
            for (uint seed = 1; seed <= 50; seed++)
            {
                float start = Sample(d, 0f, 0, seed).Pivot.x;
                Assert.AreEqual(start, Sample(d, NearEnd, 0, seed).Pivot.x, Tol);
                Assert.LessOrEqual(Mathf.Abs(start - Anchor.x), 4f * Cell + Tol);
                differs |= Mathf.Abs(start - first) > Tol;
            }
            Assert.IsTrue(differs, "sementes diferentes sorteiam valores diferentes");
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Position_EachEndIsDrawnAroundItsMiddle_AndHeldForTheWholeLife_FR12()
        {
            var d = Part();
            d.PosX = new EffectAxis { Start = Between(8f, 12f), End = Between(-22f, -18f) };
            for (uint seed = 1; seed <= 50; seed++)
            {
                float start = Sample(d, 0f, 0, seed).Pivot.x - Anchor.x;
                float middle = Sample(d, 0.5f, 0, seed).Pivot.x - Anchor.x;
                float end = Sample(d, NearEnd, 0, seed).Pivot.x - Anchor.x;
                Assert.That(start, Is.InRange(8f * Cell - Tol, 12f * Cell + Tol));
                Assert.That(end, Is.InRange(-22f * Cell - Tol, -18f * Cell + Tol));
                Assert.AreEqual((start + end) * 0.5f, middle, 5e-3f, "o mesmo sorteio em todo frame");
            }
        }

        // ----- tamanho -----

        [Test, Ignore("pending T13.6")]
        public void Part_Size_WidthAndHeightAreIndependent_PixelsToUnits_FR12()
        {
            var d = Part();
            d.SizeX = Axis(35f, 105f); d.SizeY = Axis(70f, 70f);
            var q = Sample(d, 0.5f);
            Assert.AreEqual(2f * Cell, q.Size.x, Tol);
            Assert.AreEqual(2f * Cell, q.Size.y, Tol);
            q = Sample(d, 0f);
            Assert.AreEqual(1f * Cell, q.Size.x, Tol);
            Assert.AreEqual(2f * Cell, q.Size.y, Tol);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Size_Smooth_UsesTheLogCurve_FR12()
        {
            var d = Part();
            d.SizeX = Axis(0f, 350f);
            d.SizeX.Smooth = true;
            Assert.AreEqual(10f * Mathf.Log10(5.5f) * Cell, Sample(d, 0.5f).Size.x, Tol);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Size_DeltaIsAddedPerCopy_FR12()
        {
            var d = Part();
            d.Duplicate = 3;
            d.SizeDelta = 35f;
            for (int copy = 0; copy < 3; copy++)
            {
                var q = Sample(d, 0.5f, copy);
                Assert.AreEqual((1 + copy) * Cell, q.Size.x, Tol);
                Assert.AreEqual((1 + copy) * Cell, q.Size.y, Tol);
            }
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Size_SizeRandUsesOneDrawForWidthAndHeight_FR12()
        {
            var d = Part();
            d.SizeX = d.SizeY = new EffectAxis { Start = Between(35f, 105f), End = Between(35f, 105f), OneDraw = true };
            for (uint seed = 1; seed <= 20; seed++)
            {
                var q = Sample(d, 0f, 0, seed);
                Assert.AreEqual(q.Size.x, q.Size.y, Tol);
                Assert.That(q.Size.x, Is.InRange(1f * Cell - Tol, 3f * Cell + Tol));
                Assert.AreEqual(q.Size.x, Sample(d, NearEnd, 0, seed).Size.x, Tol);
            }
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Size_OfASprite_IsPercentOfItsNaturalSize_FR12()
        {
            var d = Part();
            d.TextureCount = 0; d.SpriteName = "x";
            d.SizeX = Axis(150f, 150f); d.SizeY = Axis(50f, 50f);
            var q = Sample(d, 0.5f);
            Assert.AreEqual(1.5f, q.Size.x, Tol);
            Assert.AreEqual(0.5f, q.Size.y, Tol);
        }

        // ----- rotação e órbita -----

        [Test, Ignore("pending T13.6")]
        public void Part_Angle_IsFixedUnlessRotate_ThenGoesToToAngle_FR12()
        {
            var d = Part();
            d.Angle = Fixed(30f);
            Assert.AreEqual(30f, Sample(d, 0.5f).AngleDegrees, Tol);
            d.Rotate = true; d.ToAngle = 90f;
            Assert.AreEqual(30f, Sample(d, 0f).AngleDegrees, Tol);
            Assert.AreEqual(60f, Sample(d, 0.5f).AngleDegrees, Tol);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Angle_RandomIsDrawnOncePerCopy_FR12()
        {
            var d = Part();
            d.Angle = Between(10f, 50f);
            for (uint seed = 1; seed <= 20; seed++)
            {
                float angle = Sample(d, 0f, 0, seed).AngleDegrees;
                Assert.That(angle, Is.InRange(10f - Tol, 50f + Tol));
                Assert.AreEqual(angle, Sample(d, 0.7f, 0, seed).AngleDegrees, Tol);
            }
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Angle_RotateWithCameraAddsTheViewYaw_FR12()
        {
            var d = Part();
            d.Angle = Fixed(30f);
            var view = View();
            view.YawDegrees = 45f;
            EffectRowSampler.Sample(d, settings, 0, 0.5f, Seed, Anchor, Anchor, view, out var q);
            Assert.AreEqual(30f, q.AngleDegrees, Tol, "sem rotateWithCamera o giro não conta");
            d.RotateWithCamera = true;
            EffectRowSampler.Sample(d, settings, 0, 0.5f, Seed, Anchor, Anchor, view, out q);
            Assert.AreEqual(0f, Mathf.DeltaAngle(75f, q.AngleDegrees), Tol);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Angle_RotateToTargetFollowsTheTrajectoryOnScreen_FR13()
        {
            var d = Part();
            d.Trajectory = EffectTrajectory.FromSrc;
            d.RotateToTarget = true;
            float right = Travel(d, 0.5f, Anchor + new Vector3(4, 0, 0)).AngleDegrees;
            float up = Travel(d, 0.5f, Anchor + new Vector3(0, 4, 0)).AngleDegrees;
            float left = Travel(d, 0.5f, Anchor + new Vector3(-4, 0, 0)).AngleDegrees;
            Assert.AreEqual(90f, Mathf.Abs(Mathf.DeltaAngle(right, up)), 0.1f);
            Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(right, left)), 0.1f);

            // A cena e a câmera giradas juntas dão o mesmo ângulo na tela.
            var turn = Quaternion.Euler(0f, 90f, 0f);
            var view = new EffectView { Right = turn * Vector3.right, Up = Vector3.up, Forward = turn * Vector3.forward, YawDegrees = 90f };
            EffectRowSampler.Sample(d, settings, 0, 0.5f, Seed, Anchor, Anchor + turn * new Vector3(4, 0, 0), view, out var q);
            Assert.AreEqual(0f, Mathf.DeltaAngle(right, q.AngleDegrees), 0.1f);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Orbit_ReplacesThePositionOnlyOnTheAxesWithARadius_FR12()
        {
            var d = Part();
            d.PosX = Axis(7f, 7f); d.PosY = Axis(3f, 3f);
            d.OrbitRadius = new Vector2(2f, 0f);
            AreClose(Anchor + new Vector3(2f, 0f, 3f) * Cell, Sample(d, 0f).Pivot);
            AreClose(Anchor + new Vector3(-2f, 0f, 3f) * Cell, Sample(d, 0.5f).Pivot);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Orbit_TurnsPhaseAndCopyDelta_FR12()
        {
            var d = Part();
            d.OrbitRadius = new Vector2(2f, 3f);
            AreClose(Anchor + new Vector3(2f, 0f, 0f) * Cell, Sample(d, 0f).Pivot, "início");
            AreClose(Anchor + new Vector3(0f, 0f, 3f) * Cell, Sample(d, 0.25f).Pivot, "uma volta por vida");

            d.OrbitTurns = 2f;
            AreClose(Anchor + new Vector3(0f, 0f, 3f) * Cell, Sample(d, 0.125f).Pivot, "duas voltas");

            // Fase e delta em unidades de 90°.
            d.OrbitTurns = 1f; d.OrbitPhase = 1f; d.OrbitPhaseDelta = 1f; d.Duplicate = 2;
            AreClose(Anchor + new Vector3(0f, 0f, 3f) * Cell, Sample(d, 0f, 0).Pivot, "fase");
            AreClose(Anchor + new Vector3(-2f, 0f, 0f) * Cell, Sample(d, 0f, 1).Pivot, "fase da segunda cópia");
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Orbit_ClockwiseInvertsTheXAxis_FR12()
        {
            var d = Part();
            d.OrbitRadius = new Vector2(2f, 3f);
            var plain = Sample(d, 0.1f).Pivot - Anchor;
            d.OrbitClockwise = true;
            var inverted = Sample(d, 0.1f).Pivot - Anchor;
            AreClose(new Vector3(-plain.x, plain.y, plain.z), inverted);
        }

        // ----- opacidade, cor, textura e mistura -----

        [Test, Ignore("pending T13.6")]
        public void Part_Alpha_ColourIsTheTint_AndAlphaMaxIsSaturated_FR12()
        {
            var d = Part();
            d.Tint = new Color(0.2f, 0.4f, 0.6f, 1f);
            d.AlphaMax = 2f;
            var c = Sample(d, 0.5f).Color;
            Assert.AreEqual(0.2f, c.r, Tol);
            Assert.AreEqual(0.4f, c.g, Tol);
            Assert.AreEqual(0.6f, c.b, Tol);
            Assert.AreEqual(1f, c.a, Tol);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Alpha_DeltaPerCopyIsSaturatedAfterTheSum_FR12()
        {
            var d = Part();
            d.Duplicate = 4;
            d.AlphaMax = 1.5f;
            d.AlphaMaxDelta = -0.25f;
            Assert.AreEqual(1f, Sample(d, 0.5f, 0).Color.a, Tol);
            Assert.AreEqual(1f, Sample(d, 0.5f, 1).Color.a, Tol);
            Assert.AreEqual(0.75f, Sample(d, 0.5f, 3).Color.a, Tol);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Alpha_FadesOverTheFirstAndLastQuarter_FR12()
        {
            var d = Part();
            d.AlphaMax = 0.8f;
            d.Duration = Fixed(2000f);
            d.FadeIn = true;
            Assert.AreEqual(0.4f, Sample(d, 0.25f).Color.a, Tol);
            Assert.AreEqual(0.8f, Sample(d, 1.75f).Color.a, Tol, "sem fadeOut");
            d.FadeIn = false; d.FadeOut = true;
            Assert.AreEqual(0.8f, Sample(d, 0.25f).Color.a, Tol, "sem fadeIn");
            Assert.AreEqual(0.8f, Sample(d, 1f).Color.a, Tol);
            Assert.AreEqual(0.4f, Sample(d, 1.75f).Color.a, Tol);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Alpha_SparklingBlinksAtTheDrawnFrequency_FR12()
        {
            var d = Part();
            d.Sparkling = true;
            d.SparkNumber = Fixed(2f);
            Assert.AreEqual(1f, Sample(d, 0f).Color.a, Tol);
            Assert.AreEqual(0.5f, Sample(d, 0.125f).Color.a, Tol);
            Assert.AreEqual(0f, Sample(d, 0.25f).Color.a, Tol);
            Assert.AreEqual(1f, Sample(d, 0.5f).Color.a, Tol);

            d.SparkNumber = Between(1f, 3f);
            bool differs = false;
            float first = Sample(d, 0.2f, 0, 1u).Color.a;
            for (uint seed = 2; seed <= 16; seed++) differs |= Mathf.Abs(Sample(d, 0.2f, 0, seed).Color.a - first) > Tol;
            Assert.IsTrue(differs);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Texture_ChangesEveryFrameDelay_AndWraps_FR12()
        {
            var d = Part();
            d.FirstTexture = 3; d.TextureCount = 4; d.FrameDelay = 50f;
            Assert.AreEqual(3, Sample(d, 0.01f).Texture);
            Assert.AreEqual(4, Sample(d, 0.06f).Texture);
            Assert.AreEqual(6, Sample(d, 0.16f).Texture);
            Assert.AreEqual(3, Sample(d, 0.21f).Texture);
        }

        // A mistura não passa pela amostra: os códigos da linha vão para o material como estão (§4.5).
        [Test, Ignore("pending T13.6")]
        public void Part_Blend_RowCodesMapToUnityFactors_AndSamplingKeepsThem_FR12()
        {
            var d = Part();
            foreach (var (code, factor) in new[] { ((byte)6, BlendMode.OneMinusSrcAlpha), ((byte)2, BlendMode.One), ((byte)1, BlendMode.Zero) })
            {
                d.DstBlend = code;
                Assert.IsTrue(Sample(d, 0.5f).Visible);
                EffectBlend.ToUnityPair(d.SrcBlend, d.DstBlend, out var source, out var destination, out bool known);
                Assert.IsTrue(known);
                Assert.AreEqual(BlendMode.SrcAlpha, source);
                Assert.AreEqual(factor, destination);
            }
        }

        // ----- cópias e tempo -----

        [Test, Ignore("pending T13.6")]
        public void Part_CopyCount_DuplicateOrOnePerHit_UpToTheLimit_FR13()
        {
            var d = Part();
            Assert.AreEqual(1, EffectRowSampler.CopyCount(d, 5, settings));
            d.Duplicate = 8;
            Assert.AreEqual(8, EffectRowSampler.CopyCount(d, 5, settings));
            d.Duplicate = -1;
            Assert.AreEqual(5, EffectRowSampler.CopyCount(d, 5, settings));
            Assert.AreEqual(1, EffectRowSampler.CopyCount(d, 1, settings));
            settings.MaxRowCopies = 3;
            Assert.AreEqual(3, EffectRowSampler.CopyCount(d, 5, settings));
            d.Duplicate = 8;
            Assert.AreEqual(3, EffectRowSampler.CopyCount(d, 5, settings));
        }

        [Test, Ignore("pending T13.6")]
        public void Part_CopyBirth_DelayStartPlusTheInterval_FR12()
        {
            var d = Part();
            Assert.AreEqual(0f, EffectRowSampler.CopyBirth(d, 0), Tol);
            Assert.AreEqual(0.4f, EffectRowSampler.CopyBirth(d, 2), Tol, "intervalo padrão 200 ms");
            d.DelayStart = 500f; d.TimeBetweenDupli = 100f; d.DelayLate = 300f;
            Assert.AreEqual(0.5f, EffectRowSampler.CopyBirth(d, 0), Tol, "delayLate não entra no primeiro início");
            Assert.AreEqual(0.8f, EffectRowSampler.CopyBirth(d, 3), Tol);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_CopyLife_DurationOrDurationRandPerCopy_FR12()
        {
            var d = Part();
            Assert.AreEqual(1f, EffectRowSampler.CopyLife(d, 0, Seed), Tol);
            d.Duration = Between(500f, 900f);
            bool differs = false;
            float first = EffectRowSampler.CopyLife(d, 0, Seed);
            for (int copy = 0; copy < 16; copy++)
            {
                float life = EffectRowSampler.CopyLife(d, copy, Seed);
                Assert.That(life, Is.InRange(0.5f - Tol, 0.9f + Tol));
                Assert.AreEqual(life, EffectRowSampler.CopyLife(d, copy, Seed));
                differs |= Mathf.Abs(life - first) > Tol;
            }
            Assert.IsTrue(differs);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Length_IsTheLastCopyBirthPlusItsLife_FR12()
        {
            var d = Part();
            d.Duplicate = 3; d.DelayStart = 500f;
            Assert.AreEqual(1.9f, EffectRowSampler.Length(d, 1, Seed, settings), Tol);
            d.Duration = Between(500f, 900f);
            d.Duplicate = -1;
            float expected = EffectRowSampler.CopyBirth(d, 4) + EffectRowSampler.CopyLife(d, 4, Seed);
            Assert.AreEqual(expected, EffectRowSampler.Length(d, 5, Seed, settings), Tol);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_CyclePeriod_RepeatDelayAndDelayLate_WithoutTheFirstDelayStart_FR12()
        {
            var d = Part();
            d.Repeat = true;
            Assert.AreEqual(1f, EffectRowSampler.CyclePeriod(d, settings, 1, Seed), Tol);
            d.DelayStart = 500f;
            Assert.AreEqual(1.5f, EffectRowSampler.Length(d, 1, Seed, settings), Tol);
            Assert.AreEqual(1f, EffectRowSampler.CyclePeriod(d, settings, 1, Seed), Tol, "delayStart só no primeiro ciclo");
            d.DelayLate = 300f;
            Assert.AreEqual(1.3f, EffectRowSampler.CyclePeriod(d, settings, 1, Seed), Tol, "delayLate só no reinício");
            d.DelayLate = 0f; d.RepeatDelay = -400f;
            Assert.AreEqual(0.6f, EffectRowSampler.CyclePeriod(d, settings, 1, Seed), Tol, "repeatDelay negativo sobrepõe");
            d.RepeatDelay = -5000f;
            Assert.AreEqual(Tick, EffectRowSampler.CyclePeriod(d, settings, 1, Seed), 1e-5f, "no mínimo um tick");
        }

        // ----- trajeto -----

        [Test, Ignore("pending T13.6")]
        public void Part_Trajectory_ToSrcGoesFromTheOtherToTheAnchor_FromSrcTheOpposite_FR13()
        {
            var other = Anchor + new Vector3(-10f, 2f, 4f);
            var d = Part();
            d.Trajectory = EffectTrajectory.ToSrc;
            AreClose(other, Travel(d, 0f, other).Pivot);
            AreClose(Vector3.Lerp(other, Anchor, 0.5f), Travel(d, 0.5f, other).Pivot);
            AreClose(Vector3.Lerp(other, Anchor, NearEnd), Travel(d, NearEnd, other).Pivot);
            d.Trajectory = EffectTrajectory.FromSrc;
            AreClose(Anchor, Travel(d, 0f, other).Pivot);
            AreClose(Vector3.Lerp(Anchor, other, 0.25f), Travel(d, 0.25f, other).Pivot);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Trajectory_ArcRisesAndRetreatPullsBackAtTheMiddle_FR13()
        {
            var other = Anchor + new Vector3(8f, 0f, 0f);
            var d = Part();
            d.Trajectory = EffectTrajectory.FromSrc;
            d.Arc = 2f; d.Retreat = 1f;
            AreClose(Anchor, Travel(d, 0f, other).Pivot);
            AreClose(Anchor + new Vector3(4f - 1f * Cell, 2f * Cell, 0f), Travel(d, 0.5f, other).Pivot);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Trajectory_ZOffsetStartRaisesTheStart_ZOffsetBothEnds_FR13()
        {
            var other = Anchor + new Vector3(8f, 0f, 0f);
            var d = Part();
            d.Trajectory = EffectTrajectory.FromSrc;
            d.ZOffsetStart = 4f;
            AreClose(Anchor + Vector3.up * (4f * Cell), Travel(d, 0f, other).Pivot);
            AreClose(Anchor + new Vector3(4f, 2f * Cell, 0f), Travel(d, 0.5f, other).Pivot);
            d.ZOffsetStart = 0f; d.ZOffset = 4f;
            AreClose(Anchor + Vector3.up * (4f * Cell), Travel(d, 0f, other).Pivot);
            AreClose(Anchor + new Vector3(4f, 4f * Cell, 0f), Travel(d, 0.5f, other).Pivot);
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Trajectory_SoulStrikeRepeatsTheFirstSide_DrainChangesSidePerCopy_FR13()
        {
            var other = Anchor + new Vector3(8f, 0f, 0f);
            var d = Part();
            d.Trajectory = EffectTrajectory.ToSrc;
            d.Duplicate = 5;
            var straight = Travel(d, 0.25f, other).Pivot;

            d.SidePattern = EffectSidePattern.SoulStrike;
            var soul = Travel(d, 0.25f, other, 0).Pivot;
            Assert.Greater((soul - straight).magnitude, 0.05f);
            for (int copy = 1; copy < 5; copy++) AreClose(soul, Travel(d, 0.25f, other, copy).Pivot, "cópia " + copy);

            d.SidePattern = EffectSidePattern.Drain;
            var sides = new Vector3[5];
            for (int copy = 0; copy < 5; copy++)
            {
                sides[copy] = Travel(d, 0.25f, other, copy).Pivot;
                for (int before = 0; before < copy; before++)
                    Assert.Greater((sides[copy] - sides[before]).magnitude, 0.05f, $"cópias {before} e {copy}");
            }
        }

        // ----- circlePattern -----

        [Test, Ignore("pending T13.6")]
        public void Part_CirclePattern_RaysAroundTheAnchorMovingOutwardsOnTheScreenPlane_FR12()
        {
            var d = Part();
            d.CirclePattern = true;
            d.Duplicate = 4; d.TimeBetweenDupli = 0f;
            d.Angle = Fixed(10f);
            d.SizeX = Axis(35f, 35f); d.SizeY = Axis(70f, 70f);
            d.CircleInnerSize = 35f; d.CircleOuterSize = Fixed(105f);

            var offsets = new Vector3[4];
            for (int copy = 0; copy < 4; copy++)
            {
                var q = Sample(d, 0.5f, copy);
                Assert.IsTrue(q.Ray);
                Assert.AreEqual(0f, Mathf.DeltaAngle(10f + 90f * copy, q.AngleDegrees), Tol);
                Assert.AreEqual(1f * Cell, q.Size.x, Tol, "largura");
                Assert.AreEqual(2f * Cell, q.Size.y, Tol, "comprimento");
                offsets[copy] = q.Pivot - Anchor;
                Assert.AreEqual(2f * Cell, offsets[copy].magnitude, Tol, "no meio entre o raio interno e o externo");
                Assert.AreEqual(0f, Vector3.Dot(offsets[copy], View().Forward), Tol, "no plano da tela");
            }
            Assert.AreEqual(90f, Vector3.Angle(offsets[0], offsets[1]), 0.1f);
            Assert.AreEqual(180f, Vector3.Angle(offsets[0], offsets[2]), 0.1f);
            Assert.AreEqual(1f * Cell, (Sample(d, 0f).Pivot - Anchor).magnitude, Tol);

            d.CircleInnerSize = 0f; d.CircleOuterSize = default;
            AreClose(Anchor, Sample(d, 0.5f).Pivot, "sem os dois parâmetros a distância é 0");
        }

        // ----- semente e alocação -----

        static EffectRowData RandomPart()
        {
            var d = Part();
            d.Duplicate = 6;
            d.Duration = Between(500f, 900f);
            d.PosX = new EffectAxis { Start = Between(-4f, 4f), End = Between(-4f, 4f), OneDraw = true };
            d.PosZ = new EffectAxis { Start = Between(0f, 2f), End = Between(3f, 5f) };
            d.SizeX = d.SizeY = new EffectAxis { Start = Between(35f, 105f), End = Between(35f, 105f), OneDraw = true };
            d.Angle = Between(0f, 360f);
            d.Sparkling = true; d.SparkNumber = Between(1f, 3f);
            return d;
        }

        [Test, Ignore("pending T13.6")]
        public void Part_SameSeed_GivesTheSameSample_InAnyCallOrder_FR12()
        {
            var d = RandomPart();
            var forward = new EffectRowSample[6];
            var lives = new float[6];
            for (int copy = 0; copy < 6; copy++)
            {
                lives[copy] = EffectRowSampler.CopyLife(d, copy, Seed);
                forward[copy] = Sample(d, 0.3f, copy);
            }
            for (int copy = 5; copy >= 0; copy--)
            {
                Sample(d, 0.1f, copy, 99u);                 // outra semente e outra idade no meio não mudam nada
                var again = Sample(d, 0.3f, copy);
                Assert.AreEqual(forward[copy], again, "cópia " + copy);
                Assert.AreEqual(lives[copy], EffectRowSampler.CopyLife(d, copy, Seed));
            }
            Assert.AreNotEqual(forward[0].Pivot, forward[1].Pivot, "cada cópia tem o seu sorteio");
        }

        [Test, Ignore("pending T13.6")]
        public void Part_Sampling_AllocatesNothing_FR9()
        {
            var d = RandomPart();
            d.Trajectory = EffectTrajectory.ToSrc; d.SidePattern = EffectSidePattern.Drain; d.RotateToTarget = true;
            var view = View();
            var other = Anchor + new Vector3(8f, 0f, 0f);
            EffectRowSampler.Sample(d, settings, 0, 0.1f, Seed, Anchor, other, view, out _);
            EffectRowSampler.Length(d, 1, Seed, settings);
            long before = GC.GetAllocatedBytesForCurrentThread();
            float sum = 0f;
            for (int i = 0; i < 10000; i++)
            {
                EffectRowSampler.Sample(d, settings, i % 6, (i % 50) / 100f, (uint)i, Anchor, other, view, out var q);
                sum += q.Size.x + EffectRowSampler.Length(d, 1, (uint)i, settings);
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0, after - before, "soma " + sum);
        }

        // ----- ring -----

        static EffectRowData Cylinder() => new EffectRowData
        {
            TopSize = 4f, BottomSize = 2f, Height = 6f, Duration = Fixed(2000f), TextureCount = 1,
        };

        // Aos 0,5 s de uma vida de 2 s: p = 0,25; o crescimento das animações 1 e 2 dura no máximo 1 s, então está em 0,5.
        [TestCase(0, 4f, 2f, 6f, Ignore = "pending T13.7")]
        [TestCase(1, 4f, 2f, 3f, Ignore = "pending T13.7")]
        [TestCase(2, 2f, 2f, 6f, Ignore = "pending T13.7")]
        [TestCase(3, 3f, 1.5f, 3f, Ignore = "pending T13.7")]
        [TestCase(4, 1f, 0.5f, 6f, Ignore = "pending T13.7")]
        [TestCase(5, 4f, 2f, 3f, Ignore = "pending T13.7")]
        public void Ring_Animation_ShapesRadiiAndHeight_FR12(int animation, float top, float bottom, float height)
        {
            var d = Cylinder();
            d.Animation = animation;
            var r = Ring(d, 0.5f);
            Assert.IsTrue(r.Visible);
            Assert.AreEqual(top * Cell, r.TopRadius, Tol, "topo");
            Assert.AreEqual(bottom * Cell, r.BottomRadius, Tol, "base");
            Assert.AreEqual(height * Cell, r.Height, Tol, "altura");
        }

        [Test, Ignore("pending T13.7")]
        public void Ring_CenterColourAndQuarterFades_FR12()
        {
            var d = Cylinder();
            d.RingOffset = new Vector3(0f, 0f, 4f);
            d.Tint = new Color(0.2f, 0.4f, 0.6f, 1f);
            d.AlphaMax = 0.8f;
            d.FadeIn = d.FadeOut = true;
            var r = Ring(d, 0.25f);
            AreClose(Anchor + Vector3.up * (4f * Cell), r.Center);
            Assert.AreEqual(0.2f, r.Color.r, Tol);
            Assert.AreEqual(0.4f, r.Color.g, Tol);
            Assert.AreEqual(0.6f, r.Color.b, Tol);
            Assert.AreEqual(0.4f, r.Color.a, Tol);
            Assert.AreEqual(0.8f, Ring(d, 1f).Color.a, Tol);
            Assert.AreEqual(0.4f, Ring(d, 1.75f).Color.a, Tol);
            Assert.IsFalse(Ring(d, 2.1f).Visible);
        }

        [Test, Ignore("pending T13.7")]
        public void Ring_SpinIsAQuarterDegreePerMillisecond_FR12()
        {
            var d = Cylinder();
            Assert.AreEqual(0f, Ring(d, 0.5f).SpinDegrees, Tol);
            d.Spin = true;
            Assert.AreEqual(0f, Mathf.DeltaAngle(125f, Ring(d, 0.5f).SpinDegrees), Tol);
            Assert.AreEqual(0f, Mathf.DeltaAngle(375f, Ring(d, 1.5f).SpinDegrees), Tol);
        }

        [Test, Ignore("pending T13.7")]
        public void Ring_Tilt_PlusATruncatedRandomDrawnOncePerCopy_FR12()
        {
            var d = Cylinder();
            d.Tilt = new Vector3(90f, 15f, 5f);
            AreClose(d.Tilt, Ring(d, 0.5f).Tilt);
            d.TiltRandom = new Vector3(30f, 0f, 0f);
            for (uint seed = 1; seed <= 20; seed++)
            {
                float extra = Ring(d, 0f, 0, seed).Tilt.x - 90f;
                Assert.That(extra, Is.InRange(0f, 29f));
                Assert.AreEqual(Mathf.Round(extra), extra, Tol);
                Assert.AreEqual(90f + extra, Ring(d, 1f, 0, seed).Tilt.x, Tol);
                Assert.AreEqual(15f, Ring(d, 0f, 0, seed).Tilt.y, Tol);
            }
        }

        [Test, Ignore("pending T13.7")]
        public void Ring_PartialArc_StretchesTheTextureOverTheShownSides_FR12()
        {
            var d = Cylinder();
            var r = Ring(d, 0.5f);
            Assert.AreEqual(20, r.TotalSides);
            Assert.AreEqual(20, r.ShownSides);
            Assert.AreEqual(1f / 20f, r.UPerSide, 1e-5f);
            d.ShownSides = 10; d.RepeatTextureX = 2f;
            r = Ring(d, 0.5f);
            Assert.AreEqual(20, r.TotalSides);
            Assert.AreEqual(10, r.ShownSides);
            Assert.AreEqual(0.2f, r.UPerSide, 1e-5f);
        }

        [Test, Ignore("pending T13.7")]
        public void Ring_SameSeed_SameSample_InAnyOrder_AndAllocatesNothing_FR9()
        {
            var d = Cylinder();
            d.Duplicate = 3; d.TiltRandom = new Vector3(360f, 360f, 0f); d.Spin = true; d.Animation = 3;
            var forward = new EffectRingSample[3];
            for (int copy = 0; copy < 3; copy++) forward[copy] = Ring(d, 0.5f, copy);
            for (int copy = 2; copy >= 0; copy--)
            {
                Ring(d, 0.1f, copy, 99u);
                Assert.AreEqual(forward[copy], Ring(d, 0.5f, copy), "cópia " + copy);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            float sum = 0f;
            for (int i = 0; i < 10000; i++) sum += Ring(d, (i % 100) / 100f, i % 3, (uint)i).Height;
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0, after - before, "soma " + sum);
        }

        // ----- spr -----

        float Life(EffectRowData d, int frames = 10, float actFrameMs = 100f, uint seed = Seed)
            => EffectRowSampler.SpriteLife(d, settings, 0, seed, frames, actFrameMs);

        bool Frame(EffectRowData d, float age, out int frame, int frames = 10, float actFrameMs = 100f)
            => EffectRowSampler.SampleSpriteFrame(d, settings, 0, age, Seed, frames, actFrameMs, out frame);

        void AssertFrame(EffectRowData d, float age, int expected)
        {
            Assert.IsTrue(Frame(d, age, out int frame), "idade " + age);
            Assert.AreEqual(expected, frame, "idade " + age);
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_Action_IsTheSideActionInHalfOfTheDraws_FR12()
        {
            var d = Spr();
            d.Action = 2;
            for (uint seed = 1; seed <= 20; seed++) Assert.AreEqual(2, EffectRowSampler.SpriteAction(d, 0, seed));
            d.SideAction = 5;
            int side = 0;
            for (uint seed = 1; seed <= 1000; seed++)
            {
                int action = EffectRowSampler.SpriteAction(d, 0, seed);
                Assert.That(action, Is.EqualTo(2).Or.EqualTo(5));
                Assert.AreEqual(action, EffectRowSampler.SpriteAction(d, 0, seed));
                if (action == 5) side++;
            }
            Assert.That(side, Is.InRange(400, 600));
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_FrameTime_FromTheActOrDelayFrame_FR12()
        {
            var d = Spr();
            Assert.AreEqual(1f, Life(d), Tol, "10 quadros de 100 ms do ACT");
            AssertFrame(d, 0.25f, 2);
            d.FrameMs = 50f;
            Assert.AreEqual(0.5f, Life(d), Tol);
            AssertFrame(d, 0.26f, 5);
            d.FrameMs = 0.5f;
            Assert.AreEqual(0.01f, Life(d), 1e-5f, "no mínimo 1 ms por quadro");
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_FrameTime_InTicks_WinsOverDelayFrame_AndFirstFrameShortensTheLife_FR12()
        {
            var d = Spr();
            d.FrameTicks = 3; d.FrameMs = 500f; d.FirstFrame = 2;
            Assert.AreEqual(8 * 3 * Tick, Life(d), Tol);
            AssertFrame(d, 0f, 2);
            AssertFrame(d, 0.05f, 3);

            d.FrameTicksRand = 3;
            var seen = new bool[3];
            for (uint seed = 1; seed <= 100; seed++)
            {
                float ticks = Life(d, seed: seed) / (8 * Tick);
                Assert.AreEqual(Mathf.Round(ticks), ticks, Tol, "ticks inteiros");
                Assert.That(Mathf.RoundToInt(ticks), Is.InRange(3, 5));
                seen[Mathf.RoundToInt(ticks) - 3] = true;
            }
            CollectionAssert.AreEqual(new[] { true, true, true }, seen);
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_PlayedOnce_EndsAfterTheLastFrame_UnlessStopAtEndOrHold_FR12()
        {
            var d = Spr();
            AssertFrame(d, 0.95f, 9);
            Assert.IsFalse(Frame(d, 1.05f, out _));

            d.HasDuration = true; d.Duration = Fixed(2000f);
            Assert.AreEqual(1f, Life(d), Tol, "duration sozinho não estende um sprite que toca uma vez");
            d.StopAtEnd = true;
            Assert.AreEqual(2f, Life(d), Tol);
            AssertFrame(d, 1.5f, 9);
            Assert.IsFalse(Frame(d, 2.05f, out _));
            d.StopAtEnd = false; d.Hold = true;
            Assert.AreEqual(2f, Life(d), Tol);
            AssertFrame(d, 1.5f, 9);
            d.HasDuration = false;
            Assert.AreEqual(1f, Life(d), Tol, "sem duration escrito não há o que estender");
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_Drawn_LimitsTheLifeInTicks_FR12()
        {
            var d = Spr();
            d.Drawn = 20;
            Assert.AreEqual(20 * Tick, Life(d), Tol);
            AssertFrame(d, 0.25f, 2);
            Assert.IsFalse(Frame(d, 0.33f, out _), "acaba mesmo com quadros por mostrar");
            d.Drawn = 100;
            Assert.AreEqual(1.6f, Life(d), Tol);
            Assert.IsFalse(Frame(d, 1.05f, out _), "sem stopAtEnd some depois do último quadro");
            d.StopAtEnd = true;
            AssertFrame(d, 1.05f, 9);
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_RepeatWithDuration_LoopsTheFramesUntilItEnds_FR12()
        {
            var d = Spr();
            d.Repeat = true; d.HasDuration = true; d.Duration = Fixed(2500f); d.Drawn = 10;
            Assert.AreEqual(2.5f, Life(d), Tol, "repeat com duration vence drawn");
            AssertFrame(d, 1.25f, 2);
            AssertFrame(d, 2.45f, 4);
            Assert.IsFalse(Frame(d, 2.55f, out _));
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_CopyBirth_SprDelayPlusTheInterval_FR12()
        {
            var d = Spr();
            d.SprDelay = 300f;
            Assert.AreEqual(0.3f, EffectRowSampler.CopyBirth(d, 0), Tol);
            Assert.AreEqual(0.7f, EffectRowSampler.CopyBirth(d, 2), Tol);
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_Sample_RaisedByYOffset_ScaledAndWithItsOwnAlpha_FR12()
        {
            var d = Spr();
            d.Scale = 1.5f; d.SprAlpha = 0.5f;
            d.Head = true; d.YOffset = -100f;
            var q = Sample(d, 0f);
            Assert.IsTrue(q.Visible);
            AreClose(Anchor + Vector3.up * (100f / 35f * Cell), q.Pivot, "head já está em YOffset: sobe uma vez");
            Assert.AreEqual(1.5f, q.Size.x, Tol);
            Assert.AreEqual(1.5f, q.Size.y, Tol);
            Assert.AreEqual(0.5f, q.Color.a, Tol);
            Assert.IsTrue(Sample(d, 3f).Visible, "o fim de um spr é o do SampleSpriteFrame, não o de duration");
            d.YOffset = 35f;
            AreClose(Anchor - Vector3.up * Cell, Sample(d, 0f).Pivot, "y para baixo");
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_PartWithSprite_HoldsFirstFrame_OrLoopsWithPlaySprite_FR12()
        {
            var d = Part();
            d.TextureCount = 0; d.SpriteName = "x";
            d.FirstFrame = 3;
            Assert.AreEqual(3, EffectRowSampler.PartSpriteFrame(d, 0.55f, 4, 100f));
            d.FirstFrame = 0; d.PlaySprite = true;
            Assert.AreEqual(2, EffectRowSampler.PartSpriteFrame(d, 0.25f, 4, 100f));
            Assert.AreEqual(1, EffectRowSampler.PartSpriteFrame(d, 0.55f, 4, 100f));
        }

        [Test, Ignore("pending T13.7")]
        public void Spr_SameSeed_GivesTheSameResult_InAnyCallOrder_FR12()
        {
            var d = Spr();
            d.SideAction = 1; d.FrameTicks = 2; d.FrameTicksRand = 4; d.Duplicate = 4;
            var actions = new int[4];
            var lives = new float[4];
            for (int copy = 0; copy < 4; copy++)
            {
                actions[copy] = EffectRowSampler.SpriteAction(d, copy, Seed);
                lives[copy] = EffectRowSampler.SpriteLife(d, settings, copy, Seed, 10, 100f);
            }
            for (int copy = 3; copy >= 0; copy--)
            {
                EffectRowSampler.SpriteLife(d, settings, copy, 99u, 10, 100f);
                Assert.AreEqual(lives[copy], EffectRowSampler.SpriteLife(d, settings, copy, Seed, 10, 100f));
                Assert.AreEqual(actions[copy], EffectRowSampler.SpriteAction(d, copy, Seed));
            }
        }
    }
}
