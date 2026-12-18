using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0029 FR-4, FR-6, FR-7 (PLAN-0029 4.3).
    [Ignore("pending T2.2")]
    public class ShopCartTests
    {
        const uint Potion = 501, Knife = 1201;

        // Poção: lista 50z, final 46z (desconto). Faca: tipo 4 (equipamento), 100z sem desconto.
        static ShopLine PotionUnit => new ShopLine(Potion, Potion, 50, 46, 0, 1);
        static ShopLine KnifeUnit => new ShopLine(Knife, Knife, 100, 100, 4, 1);

        [Test]
        public void Total_UsesFinalPriceTimesAmount_PerLineAndSum()
        {
            var cart = new ShopCart(false);
            Assert.IsTrue(cart.TryAdd(PotionUnit, 10, ShopCart.MaxAmount, 1_000_000));
            Assert.IsTrue(cart.TryAdd(KnifeUnit, 1, ShopCart.MaxAmount, 1_000_000));
            Assert.AreEqual(2, cart.Count);
            Assert.AreEqual(10, cart[0].Amount);
            Assert.AreEqual(10 * 46 + 100, cart.Total);   // FR-6: preço final, não o da lista
        }

        [Test]
        public void Total_IsLong_NoOverflow()
        {
            var cart = new ShopCart(true);
            var unit = new ShopLine(1, 985, 3_000_000_000u, 3_000_000_000u, 0, 1);
            Assert.IsTrue(cart.TryAdd(unit, 30000, 30000, 0));
            Assert.AreEqual(90_000_000_000_000L, cart.Total);
        }

        [Test]
        public void Room_Buy_IsLimitedByZeny()
        {
            var cart = new ShopCart(false);
            Assert.AreEqual(2, cart.Room(new ShopLine(Potion, Potion, 40, 40, 0, 1), ShopCart.MaxAmount, 100));
            Assert.AreEqual(0, cart.Room(new ShopLine(Potion, Potion, 200, 200, 0, 1), ShopCart.MaxAmount, 100));
        }

        [Test]
        public void TryAdd_100Zeny_NeverGoesOver100Zeny()
        {
            var cart = new ShopCart(false);
            var unit = new ShopLine(Potion, Potion, 50, 50, 0, 1);
            Assert.IsTrue(cart.TryAdd(unit, 5, ShopCart.MaxAmount, 100));   // pede 5, cabem 2
            Assert.AreEqual(2, cart.AmountOf(Potion));
            Assert.AreEqual(100, cart.Total);
            Assert.AreEqual(0, cart.Room(unit, ShopCart.MaxAmount, 100));
            Assert.IsFalse(cart.TryAdd(unit, 1, ShopCart.MaxAmount, 100));
            Assert.AreEqual(100, cart.Total);
        }

        [Test]
        public void Room_Buy_CountsWhatIsAlreadyInTheCart()
        {
            var cart = new ShopCart(false);
            var unit = new ShopLine(Potion, Potion, 40, 40, 0, 1);
            cart.TryAdd(unit, 1, ShopCart.MaxAmount, 100);
            Assert.AreEqual(1, cart.Room(unit, ShopCart.MaxAmount, 100));   // (100 - 40) / 40
        }

        [Test]
        public void Room_Buy_ZeroFinalPriceDoesNotLimitByZeny()
        {
            var cart = new ShopCart(false);
            var free = new ShopLine(Potion, Potion, 0, 0, 0, 1);
            Assert.AreEqual(ShopCart.MaxAmount, cart.Room(free, ShopCart.MaxAmount, 0));
        }

        [Test]
        public void TryAdd_Limit30000_PerLine()
        {
            var cart = new ShopCart(false);
            var unit = new ShopLine(Potion, Potion, 1, 1, 0, 1);
            Assert.IsTrue(cart.TryAdd(unit, 30001, ShopCart.MaxAmount, long.MaxValue / 2));   // 30001 vira 30000
            Assert.AreEqual(30000, cart.AmountOf(Potion));
            Assert.AreEqual(0, cart.Room(unit, ShopCart.MaxAmount, long.MaxValue / 2));
            Assert.IsFalse(cart.TryAdd(unit, 1, ShopCart.MaxAmount, long.MaxValue / 2));
            Assert.AreEqual(1, cart.Count);
        }

        [Test]
        public void Room_Sell_IsLimitedByPossessionAndIgnoresZeny()
        {
            var cart = new ShopCart(true);
            var unit = new ShopLine(7, 501, 25, 25, 0, 1);   // índice 7 do inventário
            Assert.AreEqual(12, cart.Room(unit, 12, 0));
            Assert.IsTrue(cart.TryAdd(unit, 5, 12, 0));
            Assert.AreEqual(7, cart.Room(unit, 12, 0));
            Assert.IsTrue(cart.TryAdd(unit, 99, 12, 0));
            Assert.AreEqual(12, cart.AmountOf(7));
            Assert.AreEqual(0, cart.Room(unit, 12, 0));
        }

        [Test]
        public void TryAdd_NonStackable_AccumulatesInTheSameLine()
        {
            var cart = new ShopCart(false);
            Assert.IsTrue(cart.TryAdd(KnifeUnit, 1, ShopCart.MaxAmount, 1000));
            Assert.IsTrue(cart.TryAdd(KnifeUnit, 1, ShopCart.MaxAmount, 1000));
            Assert.IsTrue(cart.TryAdd(KnifeUnit, 1, ShopCart.MaxAmount, 1000));
            Assert.AreEqual(1, cart.Count);
            Assert.AreEqual(3, cart[0].Amount);
            Assert.AreEqual(300, cart.Total);
        }

        [Test]
        public void Remove_Part_KeepsTheLine_All_DropsIt()
        {
            var cart = new ShopCart(false);
            cart.TryAdd(PotionUnit, 10, ShopCart.MaxAmount, 1_000_000);
            Assert.IsTrue(cart.Remove(0, 4));
            Assert.AreEqual(1, cart.Count);
            Assert.AreEqual(6, cart[0].Amount);
            Assert.AreEqual(6 * 46, cart.Total);
            Assert.IsTrue(cart.Remove(0, 6));
            Assert.AreEqual(0, cart.Count);
            Assert.AreEqual(0, cart.Total);
        }

        [Test]
        public void Remove_InvalidLine_ReturnsFalse()
        {
            var cart = new ShopCart(false);
            Assert.IsFalse(cart.Remove(0, 1));
            cart.TryAdd(PotionUnit, 2, ShopCart.MaxAmount, 1_000);
            Assert.IsFalse(cart.Remove(1, 1));
            Assert.IsFalse(cart.Remove(-1, 1));
        }

        [Test]
        public void Clear_EmptiesTheCart()
        {
            var cart = new ShopCart(false);
            cart.TryAdd(PotionUnit, 3, ShopCart.MaxAmount, 1_000);
            cart.TryAdd(KnifeUnit, 1, ShopCart.MaxAmount, 1_000);
            cart.Clear();
            Assert.AreEqual(0, cart.Count);
            Assert.AreEqual(0, cart.Total);
            Assert.AreEqual(0, cart.AmountOf(Potion));
        }

        [Test]
        public void Version_RisesOnEveryChange()
        {
            var cart = new ShopCart(false);
            int v0 = cart.Version;
            cart.TryAdd(PotionUnit, 3, ShopCart.MaxAmount, 1_000);
            int v1 = cart.Version;
            Assert.AreNotEqual(v0, v1);
            cart.Remove(0, 1);
            int v2 = cart.Version;
            Assert.AreNotEqual(v1, v2);
            cart.Clear();
            Assert.AreNotEqual(v2, cart.Version);
        }
    }
}
