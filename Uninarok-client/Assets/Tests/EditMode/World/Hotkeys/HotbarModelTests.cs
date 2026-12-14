using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.SkillData;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0020 FR-1, FR-3 a FR-5, FR-7 a FR-12 (PLAN-0020 4.3, 4.4 e 6): o modelo da barra de atalhos.
    public class HotbarModelTests
    {
        const int Extra = OwnHotkeys.FirstExtra;
        const int Q = OwnHotkeys.SlotsPerBar;   // primeira tecla da barra 1

        sealed class MemoryPrefs : IHotbarPrefs
        {
            public int Tab { get; set; }
            public int Rows { get; set; } = 1;
            public HotbarHidden Hidden { get; set; }
        }

        readonly MemoryPrefs _prefs = new MemoryPrefs();
        SkillRig _r;
        SkillDatabase _db;
        HotbarModel _model;
        int _warnings;

        OwnHotkeys Hotkeys => _r.Session.Hotkeys;

        [SetUp]
        public void SetUp()
        {
            _prefs.Tab = 0;
            _prefs.Rows = 1;
            _prefs.Hidden = HotbarHidden.Shown;
            _warnings = 0;
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (_r != null)
            {
                Assert.AreEqual(0, _r.Rig.Client.HandlerErrors.Count);
                _r.Dispose();
                _r = null;
            }
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning) _warnings++;
        }

        // ---- visibilidade e versão ----

        void AssertBars(bool shown, int rows, string step = null)
        {
            Assert.AreEqual(shown, _model.Shown, "Shown " + step);
            if (shown) Assert.AreEqual(rows, _model.Rows, "Rows " + step);
        }

        [Test]
        public void New_ShowsOnlyBar0_OnTab0()
        {
            _model = new HotbarModel(_prefs);

            AssertBars(true, 1);
            Assert.AreEqual(0, _model.Tab);
            Assert.AreEqual(0, _warnings);
        }

        [Test]
        public void FiveCycles_ReturnToTheStart()
        {
            _model = new HotbarModel(_prefs);
            var steps = new (bool Shown, int Rows, HotbarHidden Hidden)[]
            {
                (true, 2, HotbarHidden.Shown),
                (true, 3, HotbarHidden.Shown),
                (true, 4, HotbarHidden.Shown),
                (false, 0, HotbarHidden.CycledOff),
                (true, 1, HotbarHidden.Shown),
            };

            for (int i = 0; i < steps.Length; i++)
            {
                int version = _model.Version;
                _model.Cycle();

                AssertBars(steps[i].Shown, steps[i].Rows, $"F12 {i + 1}");
                Assert.AreNotEqual(version, _model.Version);
                Assert.AreEqual(steps[i].Hidden, _prefs.Hidden, $"F12 {i + 1}");
                if (steps[i].Shown) Assert.AreEqual(steps[i].Rows, _prefs.Rows, $"F12 {i + 1}");
            }
        }

        [Test]
        public void Close_ThenCycle_ReopensTheSameBars()
        {
            _prefs.Rows = 3;
            _model = new HotbarModel(_prefs);
            int version = _model.Version;

            _model.Close();

            Assert.IsFalse(_model.Shown);
            Assert.AreNotEqual(version, _model.Version);
            Assert.AreEqual(HotbarHidden.ClosedByX, _prefs.Hidden);

            _model.Cycle();

            AssertBars(true, 3);
            Assert.AreEqual(HotbarHidden.Shown, _prefs.Hidden);
        }

        [Test]
        public void ThreeFewerFromFour_LeaveOne_AndCycleGoesOnFromThere()
        {
            _prefs.Rows = 4;
            _model = new HotbarModel(_prefs);

            for (int i = 0; i < 3; i++) _model.Fewer();

            AssertBars(true, 1);
            Assert.AreEqual(1, _prefs.Rows);

            _model.Cycle();

            AssertBars(true, 2);
        }

        [Test]
        public void Arrows_StayBetweenOneAndFour()
        {
            _model = new HotbarModel(_prefs);

            for (int rows = 1; rows <= 4; rows++)
            {
                AssertBars(true, rows);
                Assert.AreEqual(rows > 1, _model.CanFewer, $"CanFewer com {rows}");
                Assert.AreEqual(rows < 4, _model.CanMore, $"CanMore com {rows}");
                int version = _model.Version;
                _model.More();
                if (rows < 4) Assert.AreNotEqual(version, _model.Version);
            }
            AssertBars(true, 4, "nunca passa de 4");
            Assert.AreEqual(4, _prefs.Rows);

            for (int i = 0; i < 5; i++) _model.Fewer();

            AssertBars(true, 1, "as setas nunca escondem todas");
        }

        [TestCase(HotbarHidden.CycledOff), TestCase(HotbarHidden.ClosedByX)]
        public void Arrows_DoNothingWhileHidden(HotbarHidden hidden)
        {
            _prefs.Rows = 2;
            _prefs.Hidden = hidden;
            _model = new HotbarModel(_prefs);

            _model.More();
            _model.Fewer();
            _model.Fewer();

            Assert.IsFalse(_model.Shown);
            Assert.AreEqual(2, _model.Rows);
            Assert.AreEqual(2, _prefs.Rows);
        }

        [Test]
        public void Prefs_AreRestored()
        {
            _prefs.Tab = 1;
            _prefs.Rows = 3;
            _prefs.Hidden = HotbarHidden.ClosedByX;

            _model = new HotbarModel(_prefs);

            Assert.AreEqual(1, _model.Tab);
            Assert.IsFalse(_model.Shown);
            _model.Cycle();
            AssertBars(true, 3);
            Assert.AreEqual(0, _warnings);
        }

        [Test]
        public void SelectTab_ChangesAndRemembersTheVersion()
        {
            _model = new HotbarModel(_prefs);
            int version = _model.Version;

            _model.SelectTab(1);

            Assert.AreEqual(1, _model.Tab);
            Assert.AreEqual(1, _prefs.Tab);
            Assert.AreNotEqual(version, _model.Version);

            _model.SelectTab(0);

            Assert.AreEqual(0, _model.Tab);
            Assert.AreEqual(0, _prefs.Tab);
        }

        [TestCase(-1, 1, 0), TestCase(2, 1, 0), TestCase(0, 0, 0), TestCase(0, 5, 0), TestCase(0, 1, 9)]
        public void UnreadablePrefs_FallBackToTheDefault_WithOneWarning(int tab, int rows, int hidden)
        {
            _prefs.Tab = tab;
            _prefs.Rows = rows;
            _prefs.Hidden = (HotbarHidden)hidden;

            _model = new HotbarModel(_prefs);

            Assert.AreEqual(0, _model.Tab);
            AssertBars(true, 1);
            Assert.AreEqual(1, _warnings);
        }

        // ---- montagem dos casos de slots e de estado ----

        static T Make<T>(Action<T> fill) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill(a);
            return a;
        }

        // Níveis separados em Curar e Fire Bolt; SP por nível só em Bash e Curar.
        static SkillDatabase Db()
        {
            var records = new List<SkillRecord>();
            var sp = new List<int>();
            void Add(in SkillSpec s, bool separate = false, params int[] costs)
            {
                records.Add(new SkillRecord
                {
                    Id = s.Id, IdName = s.IdName, Names = new[] { s.IdName, "", "", "" }, SeparateLevels = separate, MaxLevel = 10,
                    FirstSp = sp.Count, SpCount = costs.Length,
                });
                sp.AddRange(costs);
            }
            Add(Bash, false, 8, 8, 8, 8, 8, 15, 15, 15, 15, 15);
            Add(Heal, true, 13, 16, 19, 22, 25, 28, 31, 34, 37, 40);
            Add(FireBolt, true);
            Add(Endure);
            Add(Sword);

            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c =>
                {
                    c.Skills = records.ToArray(); c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; c.SpAmounts = sp.ToArray();
                }),
                Make<SkillMotionAsset>(m => { m.Rows = new SkillMotionRow[0]; m.Defaults = new SkillMotion[3]; }),
                Make<EffectTableAsset>(e => { e.Entries = new EffectEntry[0]; e.Parts = new EffectPart[0]; e.Names = new EffectNameId[0]; }),
                Make<SkillEffectAsset>(s =>
                {
                    s.Rows = new SkillEffectRow[0]; s.Refs = new SkillEffectRef[0]; s.GroundUnits = new GroundUnitEffect[0];
                    s.CastAuraByElement = new int[10]; s.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
                }),
                Make<SkillMessageAsset>(g => g.Messages = new SkillMessage[0]),
                Make<SkillConstantsAsset>(k => k.Constants = new SkillConstant[0]));
        }

        static SkillSpec L(in SkillSpec s, int level) => new SkillSpec(s.Id, s.IdName, s.Inf, level, s.Sp, s.Range, s.Flags);

        static HotkeyEntry Skill(in SkillSpec s, int level) => new HotkeyEntry(HotkeyEntry.TypeSkill, (uint)s.Id, (short)level);

        static HotkeyEntry Item() => new HotkeyEntry(HotkeyEntry.TypeItem, 501, 3);

        // Sessão em jogo com as skills aprendidas dadas e o modelo novo; as entradas chegam por Deliver.
        void Open(params SkillSpec[] learned)
        {
            _db = Db();
            _r = new SkillRig(null, learned);
            _model = new HotbarModel(_prefs);
        }

        // 0x0B20 sem o id: rotação 0, a aba e 38 entradas, vazias fora as dadas. Já sincroniza o modelo.
        void Deliver(int tab, params (int Index, HotkeyEntry Entry)[] filled)
        {
            var entries = new HotkeyEntry[HOTKEY_LIST.Entries];
            foreach (var f in filled) entries[f.Index] = f.Entry;
            var b = new StringBuilder("00").Append(Le16(tab));
            foreach (var e in entries) b.Append($"{e.Type:X2}").Append(Le(e.Id)).Append(Le16(e.Count));
            _r.Rig.Client.Deliver(new HOTKEY_LIST(Hex(b.ToString())));
            Sync();
        }

        bool Sync() => _model.Sync(_r.Session, _db, _r.Now);

        bool Advance(int ms)
        {
            _r.Rig.Local.AdvanceMs(ms);
            return Sync();
        }

        void AssertEntry(in HotkeyEntry expected, int tab, int index)
        {
            var e = Hotkeys.Get(tab, index);
            Assert.AreEqual((expected.Type, expected.Id, expected.Count), (e.Type, e.Id, e.Count), $"aba {tab}, índice {index}");
        }

        void AssertSlot(int index, in SkillSpec skill, int level)
        {
            var s = _model.Slot(index);
            Assert.AreEqual((HotbarSlotLook.Ready, skill.Id, level), (s.Look, s.SkillId, s.Level), $"slot {index}");
        }

        // ---- slots ----

        [Test]
        public void Q_UsesBash_WithTheBarsHidden()
        {
            Open(Bash);
            Deliver(0, (Q, Skill(Bash, 10)));
            _model.Close();

            Assert.AreEqual("Q", HotbarModel.KeyLabel(Q));
            Assert.AreEqual(SkillUseResult.Armed, _model.Use(Q));

            Assert.AreEqual(Bash.Id, _r.Session.SkillUse.ArmedSkill);
            Assert.AreEqual(10, _r.Session.SkillUse.ArmedLevel);
        }

        [Test]
        public void Tab1_UsesItsOwnSlot()
        {
            Open(Bash, Heal);
            Deliver(0, (Q, Skill(Bash, 10)));
            Deliver(1, (Q, Skill(Heal, 10)));

            _model.SelectTab(1);
            Sync();

            AssertSlot(Q, Heal, 10);
            Assert.AreEqual(SkillUseResult.Armed, _model.Use(Q));
            Assert.AreEqual(Heal.Id, _r.Session.SkillUse.ArmedSkill);
        }

        [Test, Ignore("pending T6.2")]
        public void EmptyAndMissingItemSlots_UseNothing()
        {
            Open(Bash);
            Deliver(0, (1, Item()));

            Assert.AreEqual(HotbarSlotLook.Empty, _model.Slot(0).Look);
            Assert.AreEqual(HotbarSlotLook.ItemMissing, _model.Slot(1).Look);
            Assert.AreEqual(SkillUseResult.NoData, _model.Use(0));
            Assert.AreEqual(SkillUseResult.NoData, _model.Use(1));
            Assert.AreEqual(SkillUseState.Idle, _r.Session.SkillUse.State);
            Assert.AreEqual(0, _r.Rig.Client.Sent.Count);
        }

        [Test]
        public void SeparateLevels_KeepTheStoredLevel_AfterTheSkillRises()
        {
            Open(L(FireBolt, 3));
            Deliver(0, (0, Skill(FireBolt, 3)));

            _r.Rig.Client.Deliver(List(L(FireBolt, 5)));
            Sync();

            AssertSlot(0, FireBolt, 3);
            _model.Use(0);
            Assert.AreEqual(3, _r.Session.SkillUse.ArmedLevel);
        }

        [Test]
        public void WithoutSeparateLevels_TheSlotFollowsTheLearnedLevel()
        {
            Open(L(Endure, 3));
            Deliver(0, (0, Skill(Endure, 3)));

            _r.Rig.Client.Deliver(List(L(Endure, 5)));
            Sync();

            AssertSlot(0, Endure, 5);
            Assert.AreEqual(SkillUseResult.Sent, _model.Use(0));
            var sent = _r.Rig.Client.Sent[_r.Rig.Client.Sent.Count - 1];
            Assert.AreEqual(PacketIds.USE_SKILL_TO_ID, sent.Id);
            CollectionAssert.AreEqual(UseOnIdBytes(5, Endure.Id, _r.Own), sent.Bytes);
            AssertEntry(Skill(Endure, 3), 0, 0);
        }

        [Test]
        public void StoredLevelAboveTheLearned_UsesTheLearned_AndIsNotRewritten()
        {
            Open(L(FireBolt, 5));
            Deliver(0, (0, Skill(FireBolt, 8)));

            AssertSlot(0, FireBolt, 5);
            _model.Use(0);
            Assert.AreEqual(5, _r.Session.SkillUse.ArmedLevel);
            AssertEntry(Skill(FireBolt, 8), 0, 0);
            Assert.AreEqual(0, _r.Rig.Client.SentCount(PacketIds.HOTKEY_CHANGE));
        }

        [Test]
        public void Accepts_OnlyLearnedActiveSkills()
        {
            Open(Bash, Sword, L(Heal, 0));
            Deliver(0);

            Assert.IsTrue(_model.Accepts(Bash.Id));
            Assert.IsFalse(_model.Accepts(Sword.Id), "passiva");
            Assert.IsFalse(_model.Accepts(Heal.Id), "nível 0");
            Assert.IsFalse(_model.Accepts(FireBolt.Id), "fora da lista");
        }

        // D3: o nível arrastado só nas skills com níveis separados; nas outras, o aprendido.
        [Test]
        public void Assign_StoresTheDraggedOrTheLearnedLevel()
        {
            Open(Bash, FireBolt);
            Deliver(0);

            _model.Assign(0, FireBolt.Id, 3);
            _model.Assign(1, Bash.Id, 3);
            Sync();

            AssertEntry(Skill(FireBolt, 3), 0, 0);
            AssertEntry(Skill(Bash, 10), 0, 1);
            AssertSlot(0, FireBolt, 3);
            AssertSlot(1, Bash, 10);
            Assert.AreEqual(2, _r.Rig.Client.SentCount(PacketIds.HOTKEY_CHANGE));
        }

        [Test]
        public void Assign_WritesToTheCurrentTab()
        {
            Open(Bash);
            Deliver(0);
            _model.SelectTab(1);
            Sync();

            _model.Assign(2, Bash.Id, 10);

            AssertEntry(Skill(Bash, 10), 1, 2);
            Assert.IsTrue(Hotkeys.Get(0, 2).IsEmpty);
        }

        [Test, Ignore("pending T6.2")]
        public void SwapAndClear_ActOnTheCurrentTab()
        {
            Open(Bash);
            Deliver(0, (0, Skill(Bash, 10)), (1, Item()));

            _model.Swap(0, 1);
            Sync();

            Assert.AreEqual(HotbarSlotLook.ItemMissing, _model.Slot(0).Look);
            AssertEntry(Item(), 0, 0);
            AssertSlot(1, Bash, 10);

            _model.Clear(0);   // item esvazia como skill (SPEC-0026 FR-18)
            _model.Clear(1);
            Sync();

            Assert.IsTrue(Hotkeys.Get(0, 0).IsEmpty);
            Assert.IsTrue(Hotkeys.Get(0, 1).IsEmpty);
            Assert.AreEqual(HotbarSlotLook.Empty, _model.Slot(0).Look);
            Assert.AreEqual(HotbarSlotLook.Empty, _model.Slot(1).Look);
        }

        [Test]
        public void ExtraSlots_HaveNoKey_ButHoldAndUseSkills()
        {
            Open(Bash);
            Deliver(0, (Extra, Skill(Bash, 10)), (Extra + 1, Skill(Bash, 10)));

            for (int i = Extra; i < Extra + OwnHotkeys.Extras; i++)
            {
                Assert.IsNull(HotbarModel.KeyLabel(i));
                AssertSlot(i, Bash, 10);
                Assert.AreEqual(SkillUseResult.Armed, _model.Use(i));
            }
        }

        [Test]
        public void KeyLabel_FollowsTheFourKeyboardRows()
        {
            const string Keys = "123456789QWERTYUIOASDFGHJKLZXCVBNM,.";

            for (int i = 0; i < Extra; i++) Assert.AreEqual(Keys[i].ToString(), HotbarModel.KeyLabel(i), $"índice {i}");
        }

        // ---- itens (SPEC-0026 FR-18 a FR-20; PLAN-0026 4.8) ----

        const uint Potion = 501, Card = 4001, Knife = 1201, Arrow = 1750;
        const uint Hand = 0x0002, Ammo = 0x8000;
        const byte Healing = 0, WeaponType = 5, CardType = 6, AmmoType = 10;

        static string Potions(int index, int amount) => OwnInventoryTests.Normal(index, Potion, Healing, amount);

        static string Dagger(int index) => OwnInventoryTests.Equip(index, Knife, WeaponType, Hand);

        // Listas soltas (fora de START/END): cada uma sobe a versão do inventário.
        void Carry(params string[] records) =>
            _r.Rig.Client.Deliver(new INVENTORY_LIST_NORMAL(Hex("00" + string.Concat(records))));

        void CarryEquip(params string[] records) =>
            _r.Rig.Client.Deliver(new INVENTORY_LIST_EQUIP(Hex("00" + string.Concat(records))));

        // A resposta do servidor ao uso, com a quantidade que sobrou.
        void Used(int index, int left) =>
            _r.Rig.Client.Deliver(new USE_ITEM_ACK(Hex(Le16(index) + Le(Potion) + Le(_r.Own) + Le16(left) + "01")));

        void Worn(int index, uint location) =>
            _r.Rig.Client.Deliver(new EQUIP_ITEM_ACK(Hex(Le16(index) + Le(location) + Le16(0) + "00")));

        void AssertItemSlot(int index, uint id, int amount)
        {
            var s = _model.Slot(index);
            var look = amount > 0 ? HotbarSlotLook.Item : HotbarSlotLook.ItemMissing;
            Assert.AreEqual((look, id, amount), (s.Look, s.ItemId, s.Amount), $"slot {index}");
        }

        void AssertSent(params byte[][] expected)
        {
            var sent = _r.Rig.Client.Sent;
            Assert.AreEqual(expected.Length, sent.Count, "pacotes enviados");
            for (int i = 0; i < expected.Length; i++) CollectionAssert.AreEqual(expected[i], sent[i].Bytes);
        }

        byte[] UseItemBytes(int index) => Hex("3904" + Le16(index) + Le(_r.Own));

        static byte[] EquipBytes(int index, uint location) => Hex("9809" + Le16(index) + Le(location));

        [Test, Ignore("pending T6.2")]
        public void ItemSlot_ShowsTheTotalCarried_WornIncluded()
        {
            Open();
            Carry(Potions(2, 20), Potions(3, 5));
            CarryEquip(Dagger(5), OwnInventoryTests.Equip(6, Knife, WeaponType, Hand, Hand));
            Deliver(0, (0, Item()), (1, new HotkeyEntry(HotkeyEntry.TypeItem, Knife, 0)));

            AssertItemSlot(0, Potion, 25);   // o total, não o 3 gravado no atalho (D8)
            AssertItemSlot(1, Knife, 2);
        }

        [Test, Ignore("pending T6.2")]
        public void ItemSlot_IsMissingWithNone_AndComesBack()
        {
            Open();
            Deliver(0, (0, Item()));
            AssertItemSlot(0, Potion, 0);

            Carry(Potions(2, 1));
            Assert.IsTrue(Sync(), "o inventário mudou");
            AssertItemSlot(0, Potion, 1);

            Used(2, 0);
            Assert.IsTrue(Sync());
            AssertItemSlot(0, Potion, 0);

            Carry(Potions(4, 3));
            Assert.IsTrue(Sync());
            AssertItemSlot(0, Potion, 3);
            Assert.IsFalse(Sync(), "nada mudou");
        }

        [Test, Ignore("pending T6.2")]
        public void Use_OfAConsumable_UsesTheLowestIndex_WithTheBarsHidden()
        {
            Open();
            Carry(Potions(7, 2), Potions(3, 5));
            Deliver(0, (Q, Item()));
            _model.Close();

            Assert.AreEqual(SkillUseResult.NoData, _model.Use(Q), "nenhuma skill foi usada");

            AssertSent(UseItemBytes(3));
        }

        [Test, Ignore("pending T6.2")]
        public void Use_OfEquipment_WearsTheLowestIndexNotWorn()
        {
            Open();
            CarryEquip(Dagger(10), Dagger(5));
            Deliver(0, (0, new HotkeyEntry(HotkeyEntry.TypeItem, Knife, 0)));

            _model.Use(0);
            AssertSent(EquipBytes(5, Hand));

            Worn(5, Hand);
            _r.Rig.Client.ClearRecords();
            _model.Use(0);

            AssertSent(EquipBytes(10, Hand));
        }

        [Test, Ignore("pending T6.2")]
        public void Use_OfAmmo_WearsIt()
        {
            Open();
            Carry(OwnInventoryTests.Normal(4, Arrow, AmmoType, 100, Ammo));
            Deliver(0, (0, new HotkeyEntry(HotkeyEntry.TypeItem, Arrow, 0)));

            _model.Use(0);

            AssertSent(EquipBytes(4, Ammo));
        }

        [Test, Ignore("pending T6.2")]
        public void AcceptsItem_OnlyUsableOrEquippable()
        {
            Open();
            Carry(Potions(2, 1), OwnInventoryTests.Normal(3, Arrow, AmmoType, 1, Ammo),
                OwnInventoryTests.Normal(4, Card, CardType, 1));
            CarryEquip(Dagger(5));
            Deliver(0);

            Assert.IsTrue(_model.AcceptsItem(2), "consumível");
            Assert.IsTrue(_model.AcceptsItem(3), "munição");
            Assert.IsTrue(_model.AcceptsItem(5), "equipamento");
            Assert.IsFalse(_model.AcceptsItem(4), "carta");
            Assert.IsFalse(_model.AcceptsItem(9), "índice vazio");
        }

        [Test, Ignore("pending T6.2")]
        public void AssignItem_StoresTheId_OnTheCurrentTab()
        {
            Open(Bash);
            Carry(Potions(2, 4));
            Deliver(0);
            Deliver(1, (2, Skill(Bash, 10)));
            _model.SelectTab(1);
            Sync();

            _model.AssignItem(2, 2);
            Sync();

            AssertEntry(new HotkeyEntry(HotkeyEntry.TypeItem, Potion, 0), 1, 2);
            Assert.IsTrue(Hotkeys.Get(0, 2).IsEmpty);
            AssertItemSlot(2, Potion, 4);
            Assert.AreEqual(1, _r.Rig.Client.SentCount(PacketIds.HOTKEY_CHANGE));
        }

        [Test, Ignore("pending T6.2")]
        public void AssignItem_OfARefusedItem_ChangesNothing()
        {
            Open();
            Carry(OwnInventoryTests.Normal(4, Card, CardType, 1));
            Deliver(0);

            _model.AssignItem(0, 4);
            _model.AssignItem(1, 9);

            Assert.IsTrue(Hotkeys.Get(0, 0).IsEmpty);
            Assert.IsTrue(Hotkeys.Get(0, 1).IsEmpty);
            AssertSent();
        }

        // ---- estado ----

        // Bash no slot 0, Curar no 1, um item no 2 e uma skill não aprendida (Fire Bolt) no 3.
        void OpenState()
        {
            Open(Bash, Heal);
            Deliver(0, (0, Skill(Bash, 10)), (1, Skill(Heal, 10)), (2, Item()), (3, Skill(FireBolt, 3)));
        }

        void AssertVeils(int index, bool delay, bool cooldown)
        {
            var s = _model.Slot(index);
            Assert.AreEqual((delay, cooldown), (s.GlobalDelay, s.Cooldown), $"véus do slot {index}");
        }

        [Test]
        public void GlobalDelay_VeilsEverySkillSlot_UntilItPasses()
        {
            OpenState();
            AssertVeils(0, false, false);

            _r.Rig.Client.Deliver(PostDelay(_r.Own, 1000));
            Sync();

            AssertVeils(0, true, false);
            AssertVeils(1, true, false);
            AssertVeils(2, false, false);
            AssertVeils(3, false, false);

            int version = _model.Version;
            Assert.IsFalse(Advance(500), "nada mudou");
            Assert.AreEqual(version, _model.Version);

            Assert.IsTrue(Advance(600), "o prazo passou");
            Assert.AreNotEqual(version, _model.Version);
            AssertVeils(0, false, false);
            AssertVeils(1, false, false);
        }

        [Test]
        public void Cooldown_VeilsOnlyItsSkill()
        {
            OpenState();

            _r.Rig.Client.Deliver(Cooldown(Bash.Id, 1000));
            Sync();

            AssertVeils(0, false, true);
            AssertVeils(1, false, false);

            Assert.IsTrue(Advance(1100));
            AssertVeils(0, false, false);
        }

        [Test]
        public void CooldownLongerThanTheDelay_StaysAlone()
        {
            OpenState();
            _r.Rig.Client.Deliver(PostDelay(_r.Own, 500));
            _r.Rig.Client.Deliver(Cooldown(Bash.Id, 1000));
            Sync();

            AssertVeils(0, true, true);

            Assert.IsTrue(Advance(600));
            AssertVeils(0, false, true);
            AssertVeils(1, false, false);

            Assert.IsTrue(Advance(500));
            AssertVeils(0, false, false);
        }

        [Test]
        public void RemovedSkill_IsNotLearned_WithoutLevelNorVeils()
        {
            OpenState();
            Assert.AreEqual(HotbarSlotLook.NotLearned, _model.Slot(3).Look, "nunca aprendida");
            _r.Rig.Client.Deliver(PostDelay(_r.Own, 1000));
            _r.Rig.Client.Deliver(Cooldown(Bash.Id, 1000));

            _r.Rig.Client.Deliver(Remove(Bash.Id));
            Assert.IsTrue(Sync());

            var s = _model.Slot(0);
            Assert.AreEqual((HotbarSlotLook.NotLearned, Bash.Id, 0), (s.Look, s.SkillId, s.Level));
            AssertVeils(0, false, false);
        }

        [Test]
        public void Sp_ComesFromTheCatalogue_ForTheSlotLevel()
        {
            Open(Bash, Heal);
            Deliver(0, (0, Skill(Bash, 10)), (1, Skill(Heal, 5)));

            Assert.AreEqual(15, _model.Slot(0).Sp);
            Assert.AreEqual(25, _model.Slot(1).Sp);
        }

        [TestCase(10, 12), TestCase(3, -1)]
        public void Sp_WithoutCatalogueData_IsTheServerOne_OnlyAtTheLearnedLevel(int stored, int sp)
        {
            Open(FireBolt);
            Deliver(0, (0, Skill(FireBolt, stored)));

            Assert.AreEqual(sp, _model.Slot(0).Sp);
        }
    }
}
