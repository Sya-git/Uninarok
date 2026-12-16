using System.Globalization;
using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0025 FR-4, FR-6 (PLAN-0025 4.1): percentual, barra baixa, separador de milhar e peso.
    public class BasicInfoFormatTests
    {
        [Test, Ignore("pending T1.2")]
        public void Percent_FloorsTheValue()
        {
            Assert.AreEqual(0, BasicInfoFormat.Percent(0, 200));
            Assert.AreEqual(50, BasicInfoFormat.Percent(100, 200));
            Assert.AreEqual(33, BasicInfoFormat.Percent(1, 3));
            Assert.AreEqual(66, BasicInfoFormat.Percent(2, 3));
            Assert.AreEqual(99, BasicInfoFormat.Percent(199, 200));
            Assert.AreEqual(100, BasicInfoFormat.Percent(200, 200));
            // EXP não cabe em 32 bits
            Assert.AreEqual(50, BasicInfoFormat.Percent(5_000_000_000L, 10_000_000_000L));
        }

        [Test, Ignore("pending T1.2")]
        public void Percent_StaysWithinLimits()
        {
            Assert.AreEqual(100, BasicInfoFormat.Percent(300, 200));
            Assert.AreEqual(0, BasicInfoFormat.Percent(-5, 200));
            // Sem próximo nível: barra em 0%
            Assert.AreEqual(0, BasicInfoFormat.Percent(500, 0));
            Assert.AreEqual(0, BasicInfoFormat.Percent(500, -1));
        }

        [Test, Ignore("pending T1.2")]
        public void IsLow_OnlyBelowAQuarter()
        {
            Assert.IsFalse(BasicInfoFormat.IsLow(25, 100), "25% exato não é baixo");
            Assert.IsTrue(BasicInfoFormat.IsLow(24, 100));
            Assert.IsTrue(BasicInfoFormat.IsLow(20, 100));
            Assert.IsTrue(BasicInfoFormat.IsLow(0, 100));
            Assert.IsFalse(BasicInfoFormat.IsLow(100, 100));
            // Máximo que não é múltiplo de 4
            Assert.IsTrue(BasicInfoFormat.IsLow(2, 9));
            Assert.IsFalse(BasicInfoFormat.IsLow(3, 9));
            // Sem máximo, nada é baixo
            Assert.IsFalse(BasicInfoFormat.IsLow(0, 0));
        }

        [Test, Ignore("pending T1.2")]
        public void Thousands_UsesDotWhateverTheSystemCulture()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
                Assert.AreEqual("0", BasicInfoFormat.Thousands(0));
                Assert.AreEqual("999", BasicInfoFormat.Thousands(999));
                Assert.AreEqual("1.000", BasicInfoFormat.Thousands(1000));
                Assert.AreEqual("1.234.567", BasicInfoFormat.Thousands(1234567));
                Assert.AreEqual("2.147.483.647", BasicInfoFormat.Thousands(int.MaxValue));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Test, Ignore("pending T1.2")]
        public void Weight_DividesTenthsAndSeparatesThousands()
        {
            Assert.AreEqual("1.234 / 8.000", BasicInfoFormat.Weight(12340, 80000));
            Assert.AreEqual("0 / 2.400", BasicInfoFormat.Weight(0, 24000));
            // A fração é descartada, como no rodapé do inventário
            Assert.AreEqual("1 / 2.000", BasicInfoFormat.Weight(19, 20009));
        }
    }
}
