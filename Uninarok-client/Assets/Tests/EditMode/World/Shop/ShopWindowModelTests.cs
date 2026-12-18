using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.World.Tests
{
    // SPEC-0029 FR-5, FR-12 (PLAN-0029 4.4): altura 2..9, opção de venda lembrada.
    [Ignore("pending T2.4")]
    public class ShopWindowModelTests
    {
        sealed class MemoryPrefs : IShopPrefs
        {
            public int Rows { get; set; } = ShopWindowModel.DefaultRows;
            public bool SellWholeStack { get; set; }
        }

        [Test]
        public void DefaultsAre5RowsAndAskAmount()
        {
            var model = new ShopWindowModel(new MemoryPrefs());
            Assert.AreEqual(5, model.Rows);
            Assert.IsFalse(model.SellWholeStack);
        }

        [TestCase(2, 2)]
        [TestCase(9, 9)]
        [TestCase(6, 6)]
        [TestCase(1, 2)]
        [TestCase(0, 2)]
        [TestCase(-3, 2)]
        [TestCase(10, 9)]
        [TestCase(100, 9)]
        public void Resize_ClampsTo2To9_AndSaves(int asked, int expected)
        {
            var prefs = new MemoryPrefs();
            var model = new ShopWindowModel(prefs);
            model.Resize(asked);
            Assert.AreEqual(expected, model.Rows);
            Assert.AreEqual(expected, prefs.Rows);
        }

        [Test]
        public void Rows_AreRememberedBetweenInstances()
        {
            var prefs = new MemoryPrefs();
            new ShopWindowModel(prefs).Resize(7);
            Assert.AreEqual(7, new ShopWindowModel(prefs).Rows);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(10)]
        [TestCase(-5)]
        public void RememberedRowsOutOfRange_FallBackToDefaultWithWarning(int remembered)
        {
            var prefs = new MemoryPrefs { Rows = remembered };
            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            var model = new ShopWindowModel(prefs);
            Assert.AreEqual(ShopWindowModel.DefaultRows, model.Rows);
        }

        [Test]
        public void ToggleSellWholeStack_FlipsAndSaves()
        {
            var prefs = new MemoryPrefs();
            var model = new ShopWindowModel(prefs);
            model.ToggleSellWholeStack();
            Assert.IsTrue(model.SellWholeStack);
            Assert.IsTrue(prefs.SellWholeStack);
            model.ToggleSellWholeStack();
            Assert.IsFalse(model.SellWholeStack);
            Assert.IsFalse(prefs.SellWholeStack);
        }

        [Test]
        public void SellWholeStack_IsRememberedBetweenInstances()
        {
            var prefs = new MemoryPrefs();
            new ShopWindowModel(prefs).ToggleSellWholeStack();
            Assert.IsTrue(new ShopWindowModel(prefs).SellWholeStack);
        }
    }
}
