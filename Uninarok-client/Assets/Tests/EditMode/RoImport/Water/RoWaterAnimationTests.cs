using NUnit.Framework;
using Uninarok.RoImport.Core.Water;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T11.2 (FR-31): as duas fórmulas do shader da água. O sinal de cz e a constante de fase são ajustados na T11.8.
    [Ignore("pending T11.4")]
    public class RoWaterAnimationTests
    {
        const float Eps = 1e-4f;

        // Instante no meio do quadro n de um período (evita o erro de ponto flutuante na borda).
        static float MidFrame(int n, int period) => (n + 0.5f) * period / 60f;

        [TestCase(0, 3, 0)]
        [TestCase(1, 3, 1)]
        [TestCase(31, 3, 31)]
        [TestCase(32, 3, 0)]
        [TestCase(95, 3, 31)]
        [TestCase(96, 3, 0)]
        [TestCase(5, 1, 5)]
        [TestCase(40, 15, 8)]
        public void TheFrame_CyclesThrough32(int tick, int period, int expected)
        {
            Assert.AreEqual(expected, RoWaterAnimation.Frame(MidFrame(tick, period), period));
        }

        [Test]
        public void WithPeriodThree_ACycleIs96Ticks()
        {
            // 32 quadros x 3 = 96 quadros de 60 Hz = 1,6 s
            Assert.AreEqual(0, RoWaterAnimation.Frame(0f, 3));
            Assert.AreEqual(31, RoWaterAnimation.Frame(1.59f, 3));
            Assert.AreEqual(0, RoWaterAnimation.Frame(1.61f, 3));
        }

        [TestCase(0f, 2f, 50f, 0f, 0f, -180f)]
        [TestCase(0.5f, 2f, 50f, 1f, 2f, 30f)]       // 60 - 180 + 50 * 3
        [TestCase(1f, 2f, 50f, 0f, 0f, -60f)]       // 120 - 180
        [TestCase(3f, 2f, 50f, 0f, 0f, -180f)]      // 360 mod 360 = 0
        [TestCase(1f, 3f, 0f, 4f, 4f, 0f)]          // 180 - 180, pitch 0
        public void ThePhase_FollowsTheFormula(float t, float speed, float pitch, float cx, float cz, float expected)
        {
            Assert.AreEqual(expected, RoWaterAnimation.PhaseDegrees(t, speed, pitch, cx, cz), Eps);
        }

        [TestCase(0.5f, 2f, 50f, 0.2f, 1f, 2f, 0.1f)]          // sin(30) * 0,2
        [TestCase(1f, 2f, 50f, 0.2f, 0f, 0f, -0.17320508f)]    // sin(-60) * 0,2
        [TestCase(0f, 2f, 50f, 0.2f, 0f, 0f, 0f)]              // sin(-180)
        public void TheOffset_IsTheSineOfThePhaseTimesTheHeight(float t, float speed, float pitch, float height, float cx, float cz, float expected)
        {
            Assert.AreEqual(expected, RoWaterAnimation.Offset(t, speed, pitch, height, cx, cz), Eps);
        }

        [TestCase(0.37f, 2f, 50f, 3f, 4f)]
        [TestCase(5.5f, 1f, 100f, 0f, 9f)]
        public void AHeightOfZero_DoesNotMove(float t, float speed, float pitch, float cx, float cz)
        {
            Assert.AreEqual(0f, RoWaterAnimation.Offset(t, speed, pitch, 0f, cx, cz), 0f);
        }
    }
}
