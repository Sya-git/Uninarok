using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0029 FR-6, FR-7 (PLAN-0029 4.4): milhar, "preço → final", igual não mostra a seta.
    [Ignore("pending T2.3")]
    public class ShopFormatTests
    {
        [Test]
        public void Zeny_UsesThousandsSeparatorAndSuffix()
        {
            Assert.AreEqual("0z", ShopFormat.Zeny(0));
            Assert.AreEqual("50z", ShopFormat.Zeny(50));
            Assert.AreEqual("1.000z", ShopFormat.Zeny(1000));
            Assert.AreEqual("1.234.567z", ShopFormat.Zeny(1_234_567));
            Assert.AreEqual("90.000.000.000.000z", ShopFormat.Zeny(90_000_000_000_000L));
        }

        [Test]
        public void Price_Discount_ShowsListArrowFinal()
        {
            Assert.AreEqual("50z \u2192 46z", ShopFormat.Price(50, 46));
        }

        [Test]
        public void Price_Overcharge_ShowsListArrowFinal()
        {
            Assert.AreEqual("1.000z \u2192 1.250z", ShopFormat.Price(1000, 1250));
        }

        [Test]
        public void Price_Equal_HasNoArrow()
        {
            Assert.AreEqual("50z", ShopFormat.Price(50, 50));
            Assert.AreEqual("1.000z", ShopFormat.Price(1000, 1000));
        }
    }
}
