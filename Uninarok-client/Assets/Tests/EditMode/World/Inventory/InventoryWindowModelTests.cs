using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;
using static Uninarok.World.Tests.OwnInventoryTests;

namespace Uninarok.World.Tests
{
    // SPEC-0026 FR-3, FR-4, FR-5, FR-7, FR-14 (PLAN-0026 4.4, 6): o modelo da janela, com o inventário pela conexão
    // simulada e prefs em memória. Escritos antes do código (T4.1).
    [Ignore("pending T4.4")]
    public class InventoryWindowModelTests
    {
        const uint Potion = 501, Arrow = 1750, Card = 4001, Knife = 1201, Armor = 2301;
        const uint Hand = 0x0002, Body = 0x0010, Ammo = 0x8000;
        const byte Healing = 0, ArmorType = 4, WeaponType = 5, CardType = 6, AmmoType = 10;
        const int NormalFavorite = 3, EquipFavorite = 5; // identificado + favorito

        // Começa com o que uma instalação nova devolve.
        sealed class MemoryPrefs : IInventoryPrefs
        {
            public int Tab { get; set; }
            public int Columns { get; set; } = 7;
            public int Rows { get; set; } = 4;
            public bool Collapsed { get; set; }
            public bool DropLocked { get; set; }
        }

        Rig _rig;
        MemoryPrefs _prefs;
        readonly List<string> _warnings = new List<string>();

        OwnInventory Inventory => _rig.Session.Inventory;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character(null));
            _prefs = new MemoryPrefs();
            _warnings.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count);
            _rig.Dispose();
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning) _warnings.Add(message);
        }

        // Fora de ordem de propósito. Item: 2, 9. Equip: 5. Etc: 3 (flecha vestida), 4, 11. Fav: 7, 8. Fora: 6 (vestida).
        void Fill()
        {
            _rig.Client.Deliver(new INVENTORY_START(Hex("0000")));
            _rig.Client.Deliver(new INVENTORY_LIST_NORMAL(Hex("00" +
                Normal(11, Arrow, AmmoType, 50, Ammo) + Normal(9, Potion, Healing, 3) + Normal(4, Card, CardType, 1) +
                Normal(3, Arrow, AmmoType, 100, Ammo) + Normal(2, Potion, Healing, 20) +
                Normal(7, Potion, Healing, 1, flags: NormalFavorite))));
            _rig.Client.Deliver(new INVENTORY_LIST_EQUIP(Hex("00" +
                Equip(8, Knife, WeaponType, Hand, flags: EquipFavorite) + Equip(6, Armor, ArmorType, Body, Body) +
                Equip(5, Knife, WeaponType, Hand))));
            _rig.Client.Deliver(new INVENTORY_END(Hex("0000")));
            // A flecha do índice 3 está na aljava.
            _rig.Client.Deliver(new EQUIP_ITEM_ACK(Hex(Le16(3) + Le(Ammo) + Le16(0) + "00")));
        }

        void Delete(int index, int amount) => _rig.Client.Deliver(new ITEM_DELETE(Hex(Le16(0) + Le16(index) + Le16(amount))));

        static int[] Indices(InventoryWindowModel model)
        {
            var indices = new int[model.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = model.IndexAt(i);
            return indices;
        }

        InventoryWindowModel Synced()
        {
            var model = new InventoryWindowModel(_prefs);
            model.Sync(Inventory);
            return model;
        }

        // ---- abas (FR-4, FR-5) ----

        [TestCase(InventoryTab.Item, new[] { 2, 9 })]
        [TestCase(InventoryTab.Equip, new[] { 5 })] // a armadura vestida fica fora
        [TestCase(InventoryTab.Etc, new[] { 3, 4, 11 })] // a munição vestida fica dentro
        [TestCase(InventoryTab.Fav, new[] { 7, 8 })] // favorito só aqui
        public void Tab_ListsItsItems_InIndexOrder(InventoryTab tab, int[] expected)
        {
            Fill();
            var model = Synced();
            model.SelectTab(tab);
            model.Sync(Inventory);
            Assert.AreEqual(tab, model.Tab);
            CollectionAssert.AreEqual(expected, Indices(model));
        }

        [Test]
        public void Sync_ReportsOnlyChanges()
        {
            Fill();
            var model = new InventoryWindowModel(_prefs);
            Assert.IsTrue(model.Sync(Inventory));
            int version = model.Version;
            Assert.IsFalse(model.Sync(Inventory));
            Assert.AreEqual(version, model.Version);

            Delete(9, 3);
            Assert.IsTrue(model.Sync(Inventory));
            Assert.AreNotEqual(version, model.Version);
            CollectionAssert.AreEqual(new[] { 2 }, Indices(model));
        }

        [Test]
        public void EquippedItem_LeavesTheTab()
        {
            Fill();
            _prefs.Tab = (int)InventoryTab.Equip;
            var model = Synced();
            _rig.Client.Deliver(new EQUIP_ITEM_ACK(Hex(Le16(5) + Le(Hand) + Le16(0) + "00")));
            model.Sync(Inventory);
            Assert.AreEqual(0, model.Count);
        }

        // ---- tamanho e o que se lembra (FR-3, FR-14) ----

        [Test]
        public void Defaults_AreItemTab_SevenByFour_OpenAndUnlocked()
        {
            var model = new InventoryWindowModel(_prefs);
            Assert.AreEqual((InventoryTab.Item, 7, 4), (model.Tab, model.Columns, model.Rows));
            Assert.AreEqual((false, false), (model.Collapsed, model.DropLocked));
            Assert.IsEmpty(_warnings);
        }

        [TestCase(6, 3, 6, 3)]
        [TestCase(9, 8, 9, 8)]
        [TestCase(5, 2, 6, 3)]
        [TestCase(10, 9, 9, 8)]
        public void Resize_StaysWithinTheLimits(int columns, int rows, int expectedColumns, int expectedRows)
        {
            var model = new InventoryWindowModel(_prefs);
            model.Resize(columns, rows);
            Assert.AreEqual((expectedColumns, expectedRows), (model.Columns, model.Rows));
            Assert.AreEqual((expectedColumns, expectedRows), (_prefs.Columns, _prefs.Rows));
        }

        [Test]
        public void TabSizeCollapsedAndLock_AreRemembered()
        {
            var model = new InventoryWindowModel(_prefs);
            int version = model.Version;
            model.SelectTab(InventoryTab.Etc);
            model.Resize(8, 6);
            model.ToggleCollapsed();
            model.ToggleDropLock();
            Assert.AreNotEqual(version, model.Version);

            var again = new InventoryWindowModel(_prefs);
            Assert.AreEqual((InventoryTab.Etc, 8, 6), (again.Tab, again.Columns, again.Rows));
            Assert.AreEqual((true, true), (again.Collapsed, again.DropLocked));
        }

        [TestCase(-1, 7, 4)]
        [TestCase(4, 7, 4)]
        [TestCase(0, 5, 4)]
        [TestCase(0, 10, 4)]
        [TestCase(0, 7, 2)]
        [TestCase(0, 7, 9)]
        public void UnreadablePref_FallsBackToTheDefault_WithOneWarning(int tab, int columns, int rows)
        {
            _prefs.Tab = tab;
            _prefs.Columns = columns;
            _prefs.Rows = rows;
            var model = new InventoryWindowModel(_prefs);
            Assert.AreEqual((InventoryTab.Item, 7, 4), (model.Tab, model.Columns, model.Rows));
            Assert.AreEqual(1, _warnings.Count);
        }

        // ---- marcas novas (FR-7) ----

        [Test]
        public void NewMark_LastsUntilCleared()
        {
            Fill();
            var model = Synced();
            Assert.IsFalse(model.IsNew(2));
            int version = model.Version;
            model.MarkNew(2);
            Assert.IsTrue(model.IsNew(2));
            Assert.IsFalse(model.IsNew(9));
            Assert.AreNotEqual(version, model.Version);

            model.SelectTab(InventoryTab.Etc); // trocar de aba não apaga
            model.Sync(Inventory);
            Assert.IsTrue(model.IsNew(2));

            model.ClearNew();
            Assert.IsFalse(model.IsNew(2));
        }

        [Test]
        public void EmptiedIndex_LosesTheMark()
        {
            Fill();
            var model = Synced();
            model.MarkNew(4); // fora da aba atual
            Delete(4, 1);
            model.Sync(Inventory);
            Assert.IsFalse(model.IsNew(4));
        }

        [Test]
        public void ResentList_MarksNothing()
        {
            Fill();
            var model = Synced();
            Fill();
            model.Sync(Inventory);
            for (ushort index = 2; index <= 11; index++) Assert.IsFalse(model.IsNew(index), $"índice {index}");
        }
    }
}
