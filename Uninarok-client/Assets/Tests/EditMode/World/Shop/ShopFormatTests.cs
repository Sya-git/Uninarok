using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0029 FR-6, FR-7 (PLAN-0029 4.4, T4.6): milhar com vírgula, " Z", "Total : N Zeny", "preço → final", igual não mostra a seta.
    public class ShopFormatTests
    {
        [Test]
        public void Zeny_UsesThousandsSeparatorAndSuffix()
        {
            Assert.AreEqual("0 Z", ShopFormat.Zeny(0));
            Assert.AreEqual("50 Z", ShopFormat.Zeny(50));
            Assert.AreEqual("1,000 Z", ShopFormat.Zeny(1000));
            Assert.AreEqual("1,234,567 Z", ShopFormat.Zeny(1_234_567));
            Assert.AreEqual("90,000,000,000,000 Z", ShopFormat.Zeny(90_000_000_000_000L));
        }

        [Test]
        public void Total_ShowsTheCartLine()
        {
            Assert.AreEqual("Total : 0 Zeny", ShopFormat.Total(0));
            Assert.AreEqual("Total : 1,250 Zeny", ShopFormat.Total(1250));
        }

        [Test]
        public void Price_Discount_ShowsListArrowFinal()
        {
            Assert.AreEqual("50 Z \u2192 46 Z", ShopFormat.Price(50, 46));
        }

        [Test]
        public void Price_Overcharge_ShowsListArrowFinal()
        {
            Assert.AreEqual("1,000 Z \u2192 1,250 Z", ShopFormat.Price(1000, 1250));
        }

        [Test]
        public void Price_Equal_HasNoArrow()
        {
            Assert.AreEqual("50 Z", ShopFormat.Price(50, 50));
            Assert.AreEqual("1,000 Z", ShopFormat.Price(1000, 1000));
        }
    }
}
