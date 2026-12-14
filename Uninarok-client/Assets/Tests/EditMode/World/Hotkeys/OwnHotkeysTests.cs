using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0020 FR-4, FR-6, FR-11 (PLAN-0020 4.2 e 6): os atalhos do personagem próprio.
    public class OwnHotkeysTests
    {
        const int Bash = 5, Heal = 28, Potion = 501;

        static readonly HotkeyEntry BashEntry = new HotkeyEntry(HotkeyEntry.TypeSkill, Bash, 10);
        static readonly HotkeyEntry HealEntry = new HotkeyEntry(HotkeyEntry.TypeSkill, Heal, 4);
        static readonly HotkeyEntry ItemEntry = new HotkeyEntry(HotkeyEntry.TypeItem, Potion, 3);

        Rig _rig;
        int _warnings;

        OwnHotkeys Hotkeys => _rig.Session.Hotkeys;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame();
            _warnings = 0;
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
            if (type == LogType.Warning) _warnings++;
        }

        static string Entry(in HotkeyEntry e) => $"{e.Type:X2}" + Le(e.Id) + Le16(e.Count);

        // 0x0B20 sem o id: rotação 0, a aba e 38 entradas, vazias fora as dadas.
        void Deliver(int tab, params (int Index, HotkeyEntry Entry)[] filled)
        {
            var entries = new HotkeyEntry[HOTKEY_LIST.Entries];
            foreach (var f in filled) entries[f.Index] = f.Entry;
            var b = new StringBuilder("00").Append(Le16(tab));
            foreach (var e in entries) b.Append(Entry(e));
            _rig.Client.Deliver(new HOTKEY_LIST(Hex(b.ToString())));
        }

        static byte[] Change(int tab, int index, in HotkeyEntry e) => Hex("210B" + Le16(tab) + Le16(index) + Entry(e));

        void AssertEntry(in HotkeyEntry expected, int tab, int index)
        {
            var e = Hotkeys.Get(tab, index);
            Assert.AreEqual((expected.Type, expected.Id, expected.Count), (e.Type, e.Id, e.Count), $"aba {tab}, índice {index}");
        }

        void AssertSent(params byte[][] expected)
        {
            var sent = new List<byte[]>();
            foreach (var s in _rig.Client.Sent)
                if (s.Id == PacketIds.HOTKEY_CHANGE) sent.Add(s.Bytes);
            Assert.AreEqual(expected.Length, sent.Count, "0x0B21 enviados");
            for (int i = 0; i < expected.Length; i++) CollectionAssert.AreEqual(expected[i], sent[i]);
        }

        // ---- recepção ----

        [Test]
        public void Tab0_FillsEntries_AndMarksReceived()
        {
            Assert.IsFalse(Hotkeys.Received);
            int version = Hotkeys.Version;

            Deliver(0, (0, BashEntry), (1, ItemEntry), (37, HealEntry));

            Assert.IsTrue(Hotkeys.Received);
            Assert.AreNotEqual(version, Hotkeys.Version);
            AssertEntry(BashEntry, 0, 0);
            AssertEntry(ItemEntry, 0, 1);
            AssertEntry(HealEntry, 0, 37);
            Assert.IsTrue(Hotkeys.Get(0, 2).IsEmpty);
        }

        [Test]
        public void Tab0_ClearsTab1()
        {
            Deliver(0);
            Deliver(1, (3, HealEntry));

            Deliver(0, (0, BashEntry));

            Assert.IsTrue(Hotkeys.Get(1, 3).IsEmpty);
            AssertEntry(BashEntry, 0, 0);
        }

        [Test]
        public void Tab1_ArrivingAfter_KeepsTab0()
        {
            Deliver(0, (0, BashEntry));
            Deliver(1, (0, HealEntry));

            AssertEntry(BashEntry, 0, 0);
            AssertEntry(HealEntry, 1, 0);
        }

        [TestCase(2)]
        [TestCase(0xFFFF)]
        public void InvalidTab_IsIgnored_WithOneWarning(int tab)
        {
            Deliver(0, (0, BashEntry));
            int version = Hotkeys.Version;
            _warnings = 0;

            Deliver(tab, (0, HealEntry));

            Assert.AreEqual(1, _warnings);
            Assert.AreEqual(version, Hotkeys.Version);
            AssertEntry(BashEntry, 0, 0);
        }

        // ---- sessão ----

        [Test]
        public void LeavingTheGame_ResetsEverything()
        {
            Deliver(0, (0, BashEntry));
            Deliver(1, (0, HealEntry));

            _rig.Client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "bye"));

            Assert.IsFalse(Hotkeys.Received);
            Assert.IsTrue(Hotkeys.Get(0, 0).IsEmpty);
            Assert.IsTrue(Hotkeys.Get(1, 0).IsEmpty);
        }

        [Test]
        public void MapChange_KeepsTheEntries_AndSendsOnlyInGame()
        {
            Deliver(0, (0, BashEntry));

            _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));

            Assert.IsTrue(Hotkeys.Received);
            AssertEntry(BashEntry, 0, 0);
            Assert.IsFalse(Hotkeys.SetSkill(0, 1, Heal, 4), "carregando o mapa");
            Assert.IsTrue(Hotkeys.Get(0, 1).IsEmpty);
            AssertSent();

            _rig.Session.BeginMap(_rig.Grid);
            _rig.Flow.MapLoaded();
            Assert.IsTrue(Hotkeys.SetSkill(0, 1, Heal, 4));
            AssertSent(Change(0, 1, HealEntry));
        }

        // ---- envio ----

        [TestCase(0, 0)]
        [TestCase(0, 37)]
        [TestCase(1, 36)]
        public void SetSkill_ChangesTheEntry_AndSendsOneChange(int tab, int index)
        {
            Deliver(0);
            int version = Hotkeys.Version;

            Assert.IsTrue(Hotkeys.SetSkill(tab, index, Bash, 10));

            AssertEntry(BashEntry, tab, index);
            Assert.AreNotEqual(version, Hotkeys.Version);
            AssertSent(Change(tab, index, BashEntry));
        }

        [Test]
        public void SetSkill_ReplacesAnItem()
        {
            Deliver(0, (0, ItemEntry));

            Assert.IsTrue(Hotkeys.SetSkill(0, 0, Bash, 10));

            AssertEntry(BashEntry, 0, 0);
            AssertSent(Change(0, 0, BashEntry));
        }

        [Test]
        public void SameEntry_SendsNothing()
        {
            Deliver(0, (0, BashEntry));
            int version = Hotkeys.Version;

            Hotkeys.SetSkill(0, 0, Bash, 10);
            Hotkeys.Clear(0, 1);
            Hotkeys.Swap(0, 1, 2);

            Assert.AreEqual(version, Hotkeys.Version);
            AssertSent();
        }

        [Test]
        public void BeforeReceived_NothingChangesNorIsSent()
        {
            int version = Hotkeys.Version;

            Assert.IsFalse(Hotkeys.SetSkill(0, 0, Bash, 10));
            Assert.IsFalse(Hotkeys.Clear(0, 0));
            Assert.IsFalse(Hotkeys.Swap(0, 0, 1));

            Assert.IsTrue(Hotkeys.Get(0, 0).IsEmpty);
            Assert.AreEqual(version, Hotkeys.Version);
            AssertSent();
        }

        [Test]
        public void Clear_OfASkill_EmptiesAndSends()
        {
            Deliver(0, (2, BashEntry));

            Assert.IsTrue(Hotkeys.Clear(0, 2));

            Assert.IsTrue(Hotkeys.Get(0, 2).IsEmpty);
            AssertSent(Change(0, 2, default));
        }

        // SPEC-0026 FR-18: o slot de item se esvazia como o de skill.
        [Test, Ignore("pending T6.2")]
        public void Clear_OfAnItem_EmptiesAndSends()
        {
            Deliver(0, (2, ItemEntry));

            Assert.IsTrue(Hotkeys.Clear(0, 2));

            Assert.IsTrue(Hotkeys.Get(0, 2).IsEmpty);
            Assert.IsFalse(Hotkeys.Clear(0, 2), "já vazio");
            AssertSent(Change(0, 2, default));
        }

        // ---- itens (SPEC-0026 FR-18; PLAN-0026 4.8, D8) ----

        [Ignore("pending T6.2")]
        [TestCase(0, 0)]
        [TestCase(0, 37)]
        [TestCase(1, 36)]
        public void SetItem_StoresTheIdWithCountZero_AndSendsOneChange(int tab, int index)
        {
            Deliver(0);
            int version = Hotkeys.Version;
            var expected = new HotkeyEntry(HotkeyEntry.TypeItem, Potion, 0);

            Assert.IsTrue(Hotkeys.SetItem(tab, index, Potion));
            Assert.IsTrue(Hotkeys.SetItem(tab, index, Potion), "igual: nada é enviado");

            AssertEntry(expected, tab, index);
            Assert.AreNotEqual(version, Hotkeys.Version);
            AssertSent(Change(tab, index, expected));
        }

        [Test, Ignore("pending T6.2")]
        public void SetItem_ReplacesASkill()
        {
            Deliver(0, (0, BashEntry));
            var expected = new HotkeyEntry(HotkeyEntry.TypeItem, Potion, 0);

            Assert.IsTrue(Hotkeys.SetItem(0, 0, Potion));

            AssertEntry(expected, 0, 0);
            AssertSent(Change(0, 0, expected));
        }

        [Test, Ignore("pending T6.2")]
        public void SetItem_BeforeReceivedOrOutOfRange_SendsNothing()
        {
            Assert.IsFalse(Hotkeys.SetItem(0, 0, Potion), "sem a aba 0");

            Deliver(0);
            Assert.IsFalse(Hotkeys.SetItem(0, OwnHotkeys.PerTab, Potion));
            Assert.IsFalse(Hotkeys.SetItem(OwnHotkeys.Tabs, 0, Potion));

            Assert.IsTrue(Hotkeys.Get(1, 0).IsEmpty);
            AssertSent();
        }

        [Test]
        public void Swap_ExchangesAndSendsTwoChanges()
        {
            Deliver(0, (0, BashEntry), (1, ItemEntry));

            Assert.IsTrue(Hotkeys.Swap(0, 0, 1));

            AssertEntry(ItemEntry, 0, 0);
            AssertEntry(BashEntry, 0, 1);
            AssertSent(Change(0, 0, ItemEntry), Change(0, 1, BashEntry));
        }

        // O pacote não valida (H2): índice 38 na aba 0 cairia na aba 1.
        [TestCase(-1, 0)]
        [TestCase(2, 0)]
        [TestCase(0, -1)]
        [TestCase(0, 38)]
        [TestCase(1, 38)]
        public void OutOfRange_ReturnsFalse_AndSendsNothing(int tab, int index)
        {
            Deliver(0, (0, BashEntry));
            int version = Hotkeys.Version;

            Assert.IsFalse(Hotkeys.SetSkill(tab, index, Heal, 4));
            Assert.IsFalse(Hotkeys.Clear(tab, index));
            Assert.IsFalse(Hotkeys.Swap(tab, 0, index));
            Assert.IsFalse(Hotkeys.Swap(tab, index, 0));

            AssertEntry(BashEntry, 0, 0);
            Assert.AreEqual(version, Hotkeys.Version);
            AssertSent();
        }
    }
}
