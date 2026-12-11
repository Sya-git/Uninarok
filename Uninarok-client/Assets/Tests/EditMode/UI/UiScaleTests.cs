using NUnit.Framework;

namespace Uninarok.UI.Tests
{
    // SPEC-0018 FR-5; PLAN-0018 4.3 e 6. Escala = max(1, altura / referência) * multiplicador.
    [Ignore("T1.2")]
    public class UiScaleTests
    {
        const int Reference = 1080;
        const float Tolerance = 0.0001f;

        // 720p fica em 100%: a interface não diminui abaixo de 1080p.
        [Test]
        public void For_720p_IsMinimumOne()
        {
            Assert.That(UiScale.For(720, Reference, 1f), Is.EqualTo(1f).Within(Tolerance));
        }

        // 1080p é a referência: 100%.
        [Test]
        public void For_1080p_IsOne()
        {
            Assert.That(UiScale.For(1080, Reference, 1f), Is.EqualTo(1f).Within(Tolerance));
        }

        // 1440p: proporção 1440 / 1080.
        [Test]
        public void For_1440p_IsHeightRatio()
        {
            Assert.That(UiScale.For(1440, Reference, 1f), Is.EqualTo(1440f / 1080f).Within(Tolerance));
        }

        // 4K é o dobro de 1080p.
        [Test]
        public void For_2160p_IsDoubleOf1080p()
        {
            Assert.That(UiScale.For(2160, Reference, 1f), Is.EqualTo(2f).Within(Tolerance));
        }

        // Multiplicador configurável em 1080p.
        [Test]
        public void For_1080p_WithMultiplier_IsMultiplier()
        {
            Assert.That(UiScale.For(1080, Reference, 1.5f), Is.EqualTo(1.5f).Within(Tolerance));
        }

        // Multiplicador aplicado sobre a escala de 4K.
        [Test]
        public void For_2160p_WithMultiplier_MultipliesDoubleScale()
        {
            Assert.That(UiScale.For(2160, Reference, 1.5f), Is.EqualTo(3f).Within(Tolerance));
        }

        // Mínimo de 100% vale antes do multiplicador: 720p com 1.5 dá 1.5, não 0.67 * 1.5.
        [Test]
        public void For_720p_WithMultiplier_KeepsMinimumBeforeMultiplier()
        {
            Assert.That(UiScale.For(720, Reference, 1.5f), Is.EqualTo(1.5f).Within(Tolerance));
        }
    }
}
