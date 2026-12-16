using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0025 FR-2, FR-7, FR-9 (PLAN-0025 4.1): forma, menu e marca de item novo.
    public class BasicInfoModelTests
    {
        // Os padrões da primeira vez: forma completa e menu aberto
        private sealed class FakePrefs : IBasicInfoPrefs
        {
            public bool Compact { get; set; }
            public bool MenuOpen { get; set; } = true;
        }

        [Test, Ignore("pending T1.4")]
        public void Defaults_FullFormOpenMenuAndNoMark()
        {
            var model = new BasicInfoModel(new FakePrefs());

            Assert.IsFalse(model.Compact);
            Assert.IsTrue(model.MenuOpen);
            Assert.IsFalse(model.NewItem);
        }

        [Test, Ignore("pending T1.4")]
        public void RememberedChoices_AreRead()
        {
            var model = new BasicInfoModel(new FakePrefs { Compact = true, MenuOpen = false });

            Assert.IsTrue(model.Compact);
            Assert.IsFalse(model.MenuOpen);
        }

        [Test, Ignore("pending T1.4")]
        public void ToggleCompact_SavesAtOnce()
        {
            var prefs = new FakePrefs();
            var model = new BasicInfoModel(prefs);

            model.ToggleCompact();
            Assert.IsTrue(model.Compact);
            Assert.IsTrue(prefs.Compact);
            Assert.IsTrue(prefs.MenuOpen, "o menu não muda junto");

            model.ToggleCompact();
            Assert.IsFalse(model.Compact);
            Assert.IsFalse(prefs.Compact);
        }

        [Test, Ignore("pending T1.4")]
        public void ToggleMenu_SavesAtOnce()
        {
            var prefs = new FakePrefs();
            var model = new BasicInfoModel(prefs);

            model.ToggleMenu();
            Assert.IsFalse(model.MenuOpen);
            Assert.IsFalse(prefs.MenuOpen);
            Assert.IsFalse(prefs.Compact, "a forma não muda junto");

            model.ToggleMenu();
            Assert.IsTrue(model.MenuOpen);
            Assert.IsTrue(prefs.MenuOpen);
        }

        [Test, Ignore("pending T1.4")]
        public void ItemArrived_MarksOnlyWithTheInventoryClosed()
        {
            var model = new BasicInfoModel(new FakePrefs());

            model.ItemArrived(inventoryOpen: true);
            Assert.IsFalse(model.NewItem);

            model.ItemArrived(inventoryOpen: false);
            Assert.IsTrue(model.NewItem);
        }

        [Test, Ignore("pending T1.4")]
        public void InventorySeen_ClearsTheMarkUntilTheNextItem()
        {
            var model = new BasicInfoModel(new FakePrefs());
            model.ItemArrived(inventoryOpen: false);

            model.InventorySeen();
            Assert.IsFalse(model.NewItem);

            model.ItemArrived(inventoryOpen: false);
            Assert.IsTrue(model.NewItem);
        }

        [Test, Ignore("pending T1.4")]
        public void Reset_ClearsTheMarkAndKeepsTheChoices()
        {
            var prefs = new FakePrefs { Compact = true, MenuOpen = false };
            var model = new BasicInfoModel(prefs);
            model.ItemArrived(inventoryOpen: false);

            model.Reset();

            Assert.IsFalse(model.NewItem);
            Assert.IsTrue(model.Compact);
            Assert.IsFalse(model.MenuOpen);
            Assert.IsTrue(prefs.Compact);
            Assert.IsFalse(prefs.MenuOpen);
        }
    }
}
