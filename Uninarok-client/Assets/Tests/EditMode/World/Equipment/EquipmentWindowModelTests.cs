using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;
using static Uninarok.World.Tests.OwnInventoryTests;

namespace Uninarok.World.Tests
{
    // SPEC-0027 FR-2, FR-3, FR-4, FR-6, FR-11 (PLAN-0027 4.4, 6): o modelo da janela Equipamentos, com o inventário pela
    // conexão simulada e prefs em memória. Escritos antes do código (T3.1).
    public class EquipmentWindowModelTests
    {
        const uint Arrow = 1750, Knife = 1201, Bow = 1701, Armor = 2301, Hat = 5001, Ring = 2601;
        const uint HandRight = 0x0002, HandLeft = 0x0020, Body = 0x0010, Accessories = 0x0088, AmmoMask = 0x8000;
        const uint HeadTop = 0x0100, CostumeHeadTop = 0x0400, ShadowArmor = 0x10000;
        const byte ArmorType = 4, WeaponType = 5, AmmoType = 10;

        // Começa com o que uma instalação nova devolve.
        sealed class MemoryPrefs : IEquipmentPrefs
        {
            public int Tab { get; set; }
            public bool Collapsed { get; set; }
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

        void ListEquip(params string[] records) =>
            _rig.Client.Deliver(new INVENTORY_LIST_EQUIP(Hex("00" + string.Concat(records))));

        void Unequip(int index, uint location) =>
            _rig.Client.Deliver(new UNEQUIP_ITEM_ACK(Hex(Le16(index) + Le(location) + "00")));

        InventoryItem Item(ushort index)
        {
            Assert.IsTrue(Inventory.TryGet(index, out var item), $"sem item no índice {index}");
            return item;
        }

        EquipmentWindowModel Synced()
        {
            var model = new EquipmentWindowModel(_prefs);
            model.Sync(Inventory);
            return model;
        }

        // Os slots ocupados e o índice de cada um.
        static Dictionary<EquipSlot, int> Occupied(EquipmentWindowModel model)
        {
            var occupied = new Dictionary<EquipSlot, int>();
            foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
            {
                ushort index = model.IndexAt(slot);
                if (index != 0) occupied.Add(slot, index);
            }
            return occupied;
        }

        static List<EquipSlot> Accepted(EquipmentWindowModel model, in InventoryItem item)
        {
            var slots = new List<EquipSlot>();
            foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
                if (model.Accepts(item, slot)) slots.Add(slot);
            return slots;
        }

        // ---- slots (FR-2, FR-3; E1) ----

        [Ignore("pending T3.2")]
        [TestCase(EquipSlot.HeadTop, 0x100u, false)]
        [TestCase(EquipSlot.HeadMid, 0x200u, false)]
        [TestCase(EquipSlot.HeadLow, 0x1u, false)]
        [TestCase(EquipSlot.Armor, 0x10u, false)]
        [TestCase(EquipSlot.HandRight, 0x2u, false)]
        [TestCase(EquipSlot.HandLeft, 0x20u, false)]
        [TestCase(EquipSlot.Garment, 0x4u, false)]
        [TestCase(EquipSlot.Shoes, 0x40u, false)]
        [TestCase(EquipSlot.AccLeft, 0x8u, false)]
        [TestCase(EquipSlot.AccRight, 0x80u, false)]
        [TestCase(EquipSlot.Ammo, 0x8000u, false)]
        [TestCase(EquipSlot.CostumeHeadTop, 0x400u, true)]
        [TestCase(EquipSlot.CostumeHeadMid, 0x800u, true)]
        [TestCase(EquipSlot.CostumeHeadLow, 0x1000u, true)]
        [TestCase(EquipSlot.CostumeGarment, 0x2000u, true)]
        [TestCase(EquipSlot.ShadowArmor, 0x10000u, true)]
        [TestCase(EquipSlot.ShadowWeapon, 0x20000u, true)]
        [TestCase(EquipSlot.ShadowShield, 0x40000u, true)]
        [TestCase(EquipSlot.ShadowShoes, 0x80000u, true)]
        [TestCase(EquipSlot.ShadowAccRight, 0x100000u, true)]
        [TestCase(EquipSlot.ShadowAccLeft, 0x200000u, true)]
        public void Slot_HasTheServerMask_AndItsTab(EquipSlot slot, uint mask, bool special)
        {
            Assert.AreEqual(mask, EquipSlots.Mask(slot));
            Assert.AreEqual(special, EquipSlots.IsSpecial(slot));
        }

        [Test, Ignore("pending T3.2")]
        public void Count_CoversEverySlot() => Assert.AreEqual(Enum.GetValues(typeof(EquipSlot)).Length, EquipSlots.Count);

        // ---- o que está vestido (FR-2 a FR-4) ----

        [Test, Ignore("pending T3.2")]
        public void EmptyInventory_LeavesEverySlotEmpty()
        {
            var model = Synced();
            CollectionAssert.IsEmpty(Occupied(model));
        }

        [Test, Ignore("pending T3.2")]
        public void WornItem_IsInItsSlot_AndTheRestAreEmpty()
        {
            ListEquip(Equip(5, Knife, WeaponType, HandRight, HandRight), Equip(6, Armor, ArmorType, Body));
            CollectionAssert.AreEquivalent(new Dictionary<EquipSlot, int> { { EquipSlot.HandRight, 5 } }, Occupied(Synced()));
        }

        [Test, Ignore("pending T3.2")]
        public void TwoHandedBow_IsInBothHands()
        {
            ListEquip(Equip(5, Bow, WeaponType, HandRight | HandLeft, HandRight | HandLeft));
            CollectionAssert.AreEquivalent(new Dictionary<EquipSlot, int>
            {
                { EquipSlot.HandRight, 5 }, { EquipSlot.HandLeft, 5 },
            }, Occupied(Synced()));
        }

        [Test, Ignore("pending T3.2")]
        public void CostumeAndShadow_AreOnlyInTheSpecialSlots()
        {
            ListEquip(Equip(5, Hat, ArmorType, CostumeHeadTop, CostumeHeadTop),
                Equip(6, Armor, ArmorType, ShadowArmor, ShadowArmor));
            var occupied = Occupied(Synced());
            CollectionAssert.AreEquivalent(new Dictionary<EquipSlot, int>
            {
                { EquipSlot.CostumeHeadTop, 5 }, { EquipSlot.ShadowArmor, 6 },
            }, occupied);
            foreach (var slot in occupied.Keys) Assert.IsTrue(EquipSlots.IsSpecial(slot), $"{slot}");
        }

        [Test, Ignore("pending T3.2")]
        public void WornAmmo_IsInTheAmmoSlot()
        {
            _rig.Client.Deliver(new INVENTORY_LIST_NORMAL(Hex("00" + Normal(3, Arrow, AmmoType, 100, AmmoMask))));
            var model = Synced();
            CollectionAssert.IsEmpty(Occupied(model));

            _rig.Client.Deliver(new ARROW_EQUIP(Hex(Le16(3))));
            model.Sync(Inventory);
            CollectionAssert.AreEquivalent(new Dictionary<EquipSlot, int> { { EquipSlot.Ammo, 3 } }, Occupied(model));
        }

        // ---- onde cabe (FR-6) ----

        [Test, Ignore("pending T3.2")]
        public void Accepts_TheSlotsOfTheItemLocation()
        {
            ListEquip(Equip(5, Knife, WeaponType, HandRight), Equip(6, Bow, WeaponType, HandRight | HandLeft),
                Equip(7, Ring, ArmorType, Accessories), Equip(8, Hat, ArmorType, CostumeHeadTop),
                Equip(9, Hat, ArmorType, HeadTop));
            var model = Synced();
            CollectionAssert.AreEqual(new[] { EquipSlot.HandRight }, Accepted(model, Item(5)));
            CollectionAssert.AreEqual(new[] { EquipSlot.HandRight, EquipSlot.HandLeft }, Accepted(model, Item(6)));
            CollectionAssert.AreEqual(new[] { EquipSlot.AccLeft, EquipSlot.AccRight }, Accepted(model, Item(7)));
            CollectionAssert.AreEqual(new[] { EquipSlot.CostumeHeadTop }, Accepted(model, Item(8)));
            CollectionAssert.AreEqual(new[] { EquipSlot.HeadTop }, Accepted(model, Item(9)));
        }

        [Test, Ignore("pending T3.2")]
        public void Accepts_NoSlot_ForAWornItem()
        {
            ListEquip(Equip(5, Knife, WeaponType, HandRight, HandRight));
            var model = Synced();
            CollectionAssert.IsEmpty(Accepted(model, Item(5)));
        }

        // ---- versão (PLAN-0027 4.4) ----

        [Test, Ignore("pending T3.2")]
        public void Sync_ChangesOnlyWithTheInventoryVersion()
        {
            ListEquip(Equip(5, Knife, WeaponType, HandRight, HandRight));
            var model = new EquipmentWindowModel(_prefs);
            Assert.IsTrue(model.Sync(Inventory));
            int version = model.Version;
            Assert.IsFalse(model.Sync(Inventory));
            Assert.AreEqual(version, model.Version);
            Assert.AreEqual(5, model.IndexAt(EquipSlot.HandRight));

            Unequip(5, HandRight);
            Assert.IsTrue(model.Sync(Inventory));
            Assert.AreNotEqual(version, model.Version);
            Assert.AreEqual(0, model.IndexAt(EquipSlot.HandRight));
        }

        // ---- aba, minimizado e o que se lembra (FR-11) ----

        [Test, Ignore("pending T3.2")]
        public void Defaults_AreEquipTab_AndOpen()
        {
            var model = new EquipmentWindowModel(_prefs);
            Assert.AreEqual((0, false), (model.Tab, model.Collapsed));
            Assert.IsEmpty(_warnings);
        }

        [Test, Ignore("pending T3.2")]
        public void TabAndCollapsed_AreRemembered()
        {
            var model = new EquipmentWindowModel(_prefs);
            int version = model.Version;
            model.SelectTab(1);
            Assert.AreNotEqual(version, model.Version);
            version = model.Version;
            model.ToggleCollapsed();
            Assert.AreNotEqual(version, model.Version);
            Assert.AreEqual((1, true), (_prefs.Tab, _prefs.Collapsed));

            var again = new EquipmentWindowModel(_prefs);
            Assert.AreEqual((1, true), (again.Tab, again.Collapsed));
        }

        [Ignore("pending T3.2")]
        [TestCase(-1)]
        [TestCase(2)]
        public void SelectTab_OutOfRange_GoesBackToTheDefault(int tab)
        {
            var model = new EquipmentWindowModel(_prefs);
            model.SelectTab(1);
            model.SelectTab(tab);
            Assert.AreEqual(0, model.Tab);
            Assert.AreEqual(0, _prefs.Tab);
        }

        [Ignore("pending T3.2")]
        [TestCase(-1)]
        [TestCase(2)]
        public void UnreadablePref_FallsBackToTheDefault_WithOneWarning(int tab)
        {
            _prefs.Tab = tab;
            var model = new EquipmentWindowModel(_prefs);
            Assert.AreEqual(0, model.Tab);
            Assert.AreEqual(1, _warnings.Count);
        }
    }
}
