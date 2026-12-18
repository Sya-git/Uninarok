using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.World.Tests
{
    // SPEC-0029 FR-5, FR-12 (PLAN-0029 4.4): altura 2..9, opção de venda lembrada.
    public class ShopWindowModelTests
    {
        sealed class MemoryPrefs : IShopPrefs
        {
            public readonly System.Collections.Generic.Dictionary<string, int> Rows = new System.Collections.Generic.Dictionary<string, int>();
            public int GetRows(string windowId) => Rows.TryGetValue(windowId, out int rows) ? rows : ShopWindowModel.DefaultRows;
            public void SetRows(string windowId, int rows) => Rows[windowId] = rows;
            public bool SellWholeStack { get; set; }
        }

        [Test]
        public void DefaultsAre5RowsAndAskAmount()
        {
            var model = new ShopWindowModel(new MemoryPrefs());
            Assert.AreEqual(5, model.RowsOf("a"));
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
            model.Resize("a", asked);
            Assert.AreEqual(expected, model.RowsOf("a"));
            Assert.AreEqual(expected, prefs.GetRows("a"));
        }

        [Test]
        public void Rows_AreRememberedBetweenInstances()
        {
            var prefs = new MemoryPrefs();
            new ShopWindowModel(prefs).Resize("a", 7);
            Assert.AreEqual(7, new ShopWindowModel(prefs).RowsOf("a"));
        }

        [Test]
        public void Rows_AreIndependentPerWindow()
        {
            var prefs = new MemoryPrefs();
            var model = new ShopWindowModel(prefs);
            model.Resize("a", 8);
            Assert.AreEqual(8, model.RowsOf("a"));
            Assert.AreEqual(ShopWindowModel.DefaultRows, model.RowsOf("b"), "a outra janela não muda");
            Assert.AreEqual(ShopWindowModel.DefaultRows, new ShopWindowModel(prefs).RowsOf("b"));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(10)]
        [TestCase(-5)]
        public void RememberedRowsOutOfRange_FallBackToDefaultWithWarning(int remembered)
        {
            var prefs = new MemoryPrefs();
            prefs.Rows["a"] = remembered;
            var model = new ShopWindowModel(prefs);
            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            Assert.AreEqual(ShopWindowModel.DefaultRows, model.RowsOf("a"));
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
