using System.Text;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.World.Chat;
using Uninarok.World.Dev;
using Uninarok.World.View;

namespace Uninarok.World.Tests
{
    // SPEC-0010 FR-13, FR-14, FR-19 (PLAN-0010 4.12).
    public class DevToolsTests
    {
        WorldSessionTests.Rig _rig;
        GameObject _go;

        [SetUp]
        public void SetUp()
        {
            _rig = new WorldSessionTests.Rig();
            _rig.ToInGame(OwnCharacterTests.Character());
            _go = new GameObject("Dev");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            _rig.Dispose();
        }

        // SPEC-0010 FR-20, SPEC-0026 FR-6, FR-11
        [Test]
        public void Drop_SendsTheSlotTheServerNamed()
        {
            var line = _go.AddComponent<DevCommandLine>();
            line.Register(null);
            Assert.AreEqual("no character", Run(line, "/drop 501"), "no inventory");
            line.Register(() => _rig.Session.Inventory);
            Assert.AreEqual("no items", Run(line, "/drop"));

            string rest = "00000000" + new string('0', 32) + "00000000" + "01";
            _rig.Client.Deliver(new INVENTORY_LIST_NORMAL(WorldSessionTests.Hex("00" + "0700" + "F5010000" + "00" + "0300" + rest)));
            _rig.Client.Deliver(new INVENTORY_LIST_NORMAL(WorldSessionTests.Hex("01" + "0200" + "F6010000" + "00" + "0300" + rest))); // the cart's
            string gear = new string('0', 2 * (INVENTORY_LIST_EQUIP.RecordSize - 15));
            _rig.Client.Deliver(new INVENTORY_LIST_EQUIP(WorldSessionTests.Hex("00" + "0800" + "B1040000" + "05" + "02000000" + "00000000" + gear + "0600" + "FD080000" + "04" + "10000000" + "10000000" + gear))); // the second is worn
            var added = new byte[ITEM_PICKUP_ACK.Size - 2];
            WorldSessionTests.Hex("0900" + "0200" + "8F030000" + "01").CopyTo(added, 0);
            _rig.Client.Deliver(new ITEM_PICKUP_ACK(added));
            added[31] = 2;
            _rig.Client.Deliver(new ITEM_PICKUP_ACK(added)); // refused
            Assert.AreEqual("501 x3, 1201 x1, 911 x2", Run(line, "/drop"));

            Assert.IsNull(Run(line, "/drop 501"));
            Assert.IsNull(Run(line, "/drop  911 2"));
            Assert.AreEqual(WorldSessionTests.Hex("630307000100"), _rig.Client.Sent[0].Bytes);
            Assert.AreEqual(WorldSessionTests.Hex("630309000200"), _rig.Client.Sent[1].Bytes);
            Assert.AreEqual("501 x3, 1201 x1, 911 x2", Run(line, "/drop"), "not before the server says so");
            _rig.Client.Deliver(new DROP_ITEM_ACK(WorldSessionTests.Hex("07000100")));
            _rig.Client.Deliver(new DROP_ITEM_ACK(WorldSessionTests.Hex("09000200")));
            Assert.AreEqual("501 x2, 1201 x1", Run(line, "/drop"));

            Assert.AreEqual("no item 911", Run(line, "/drop 911"));
            Assert.AreEqual("no item 2301", Run(line, "/drop 2301"), "worn");
            Assert.AreEqual("only 2 of item 501", Run(line, "/drop 501 3"));
            foreach (string wrong in new[] { "/drop potion", "/drop 501 0", "/drop 501 1 1", "/drop 501 x" }) Assert.AreEqual("/drop item [amount]", Run(line, wrong));
            Assert.AreEqual(2, _rig.Client.Sent.Count);

            _rig.Client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "bye"));
            Assert.AreEqual("no items", Run(line, "/drop"), "another session");
        }

        // SPEC-0022 FR-31: o que o chat não conhece vai à fonte de dev, achada no objeto.
        [Test]
        public void UnknownCommands_AndEmptyLines()
        {
            var line = _go.AddComponent<DevCommandLine>();
            foreach (string unknown in new[] { "/where", "", "  ", null })
            {
                Assert.IsFalse(line.TryRun(unknown, out string none));
                Assert.IsNull(none);
            }

            line.Add("/here", () => "here");
            Assert.AreEqual("here", Run(line, " /HERE "), "later specs add theirs");
            Assert.AreEqual("/here takes nothing", Run(line, "/here 1"));
        }

        // Os de jogo saíram daqui (SPEC-0022, plano §4.10).
        [Test]
        public void GameCommands_AreNotDevCommands()
        {
            var line = _go.AddComponent<DevCommandLine>();
            line.Register(() => _rig.Session.Inventory);
            foreach (string command in new[] { "/sit", "/doridori", "/bangbang", "/noctrl", "@item 501" })
                Assert.IsFalse(line.TryRun(command, out _), command);
        }

        [Test]
        public void TheChat_RunsTheDevCommandsOfTheObject_AndShowsWhatComesLater()
        {
            var line = _go.AddComponent<DevCommandLine>();
            line.Register(() => _rig.Session.Inventory);
            var chat = _rig.Session.Chat;
            chat.UseCommandSources(() => _go.GetComponents<IChatCommandSource>());

            chat.Submit("/drop", null);
            line.Show("loaded");

            var shown = chat.Log.Tabs[0].Lines;
            Assert.AreEqual("no items", shown[shown.Count - 2].Text);
            Assert.AreEqual("loaded", shown[shown.Count - 1].Text);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        static string Run(DevCommandLine line, string command)
        {
            Assert.IsTrue(line.TryRun(command, out string reply), command);
            return reply;
        }

        [Test]
        public void TheReadout_HoldsClockMapOwnCellAndEntities()
        {
            _rig.Client.Deliver(WorldSessionTests.Stand(77, 10, 11));
            _rig.Client.Deliver(WorldSessionTests.Move(77, 10, 11, 15, 11, _rig.Clock.Now));
            var b = new StringBuilder();
            WorldDebugView.Write(b, _rig.Session, "prontera");
            string text = b.ToString();
            StringAssert.Contains("server time " + _rig.Clock.Now, text);
            StringAssert.Contains("map prontera  entities 2", text);
            StringAssert.Contains("own cell 150 200", text);
            StringAssert.Contains("77  Monster 1002  10 11  Standing walking", text);
        }
    }
}
