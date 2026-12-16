using System;
using System.Linq;
using NUnit.Framework;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0031 FR-8, FR-10 (plano §4.3, §5, §6; T2.3): a lista de amigos do personagem próprio, com a conexão simulada e
    // sem cena. A tabela de mensagens é "mN %s", menos a 819, que não leva nome.
    [Ignore("pending T2.4")]
    public sealed class OwnFriendsTests
    {
        const string BobName = "Bob", CarolName = "Carol";
        const uint BobId = 2000002, BobCharId = 150002, CarolId = 2000003, CarolCharId = 150003;

        Rig _rig;
        OwnChatKit _chat;
        OwnFriends _friends;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            _chat = new OwnChatKit(_rig.Session);
            Func<int, string> message = id => id == 819 ? "m819" : $"m{id} %s";
            Func<uint, bool, string> itemName = (id, identified) => $"item{id}";
            ChatKit.Call(_chat.Chat, "UseTexts", message, itemName);
            _friends = FriendsOf(_rig);
        }

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
        }

        // Usa WorldSession.Friends quando a sessão já o tiver (T2.5); antes disso, uma lista própria inscrita à parte. Uma
        // segunda instância ao lado da da sessão duplicaria as linhas do chat.
        static OwnFriends FriendsOf(Rig rig)
        {
            var wired = typeof(WorldSession).GetProperty("Friends");
            if (wired != null) return (OwnFriends)wired.GetValue(rig.Session);
            var friends = new OwnFriends(rig.Session, rig.Client, rig.Flow);
            friends.Register(new Subscriptions(rig.Client));
            return friends;
        }

        // ---- servidor ----

        static string Text(string s) => ChatKit.FixedChars(s, 24);

        static string Entry(uint aid, uint cid, string name) => Le(aid) + Le(cid) + Text(name);

        void List(params string[] entries) => _rig.Client.Deliver(new FRIEND_LIST(Hex(string.Concat(entries))));

        // No fio: offline 1 = sim.
        void State(uint aid, uint cid, string name, bool online) =>
            _rig.Client.Deliver(new FRIEND_STATE(Hex(Le(aid) + Le(cid) + (online ? "00" : "01") + Text(name))));

        void Result(int result, uint aid, uint cid, string name) =>
            _rig.Client.Deliver(new FRIEND_REQUEST_RESULT(Hex(Le16((ushort)result) + Entry(aid, cid, name))));

        void Removed(uint aid, uint cid) => _rig.Client.Deliver(new FRIEND_REMOVED(Hex(Le(aid) + Le(cid))));

        void Two() => List(Entry(BobId, BobCharId, BobName), Entry(CarolId, CarolCharId, CarolName));

        string[] Names => _friends.List.Select(f => f.Name).ToArray();
        bool[] Online => _friends.List.Select(f => f.Online).ToArray();
        string[] Lines => _chat.Lines.Select(l => l.Text).ToArray();

        void AssertOnlySent(IOutgoingPacket expected)
        {
            Assert.AreEqual(1, _rig.Client.Sent.Count, "envios");
            CollectionAssert.AreEqual(ChatKit.Bytes(expected), _rig.Client.Sent[0].Bytes);
            _rig.Client.ClearRecords();
        }

        // ---- lista e estado (FR-8) ----

        [Test]
        public void OwnFriends_List_IsAllOffline()
        {
            Assert.AreEqual(40, OwnFriends.Max);
            CollectionAssert.IsEmpty(_friends.List);
            int version = _friends.Version;

            Two();

            Assert.AreNotEqual(version, _friends.Version);
            CollectionAssert.AreEqual(new[] { BobName, CarolName }, Names);
            CollectionAssert.AreEqual(new[] { false, false }, Online);
            Assert.AreEqual((BobId, BobCharId), (_friends.List[0].AccountId, _friends.List[0].CharId));
        }

        [Test]
        public void OwnFriends_List_Replaces()
        {
            Two();
            State(BobId, BobCharId, BobName, true);

            List(Entry(BobId, BobCharId, BobName));

            CollectionAssert.AreEqual(new[] { BobName }, Names);
            CollectionAssert.AreEqual(new[] { false }, Online);
        }

        [Test]
        public void OwnFriends_State_TurnsOnlineOnAndOff()
        {
            Two();
            int version = _friends.Version;

            State(CarolId, CarolCharId, CarolName, true);

            Assert.AreNotEqual(version, _friends.Version);
            CollectionAssert.AreEqual(new[] { false, true }, Online);

            version = _friends.Version;
            State(CarolId, CarolCharId, CarolName, false);

            Assert.AreNotEqual(version, _friends.Version);
            CollectionAssert.AreEqual(new[] { false, false }, Online);
        }

        [Test]
        public void OwnFriends_State_OfSomeoneOutside_IsIgnored()
        {
            Two();

            State(CarolId, CarolCharId + 1, "Dave", true);

            CollectionAssert.AreEqual(new[] { BobName, CarolName }, Names);
            CollectionAssert.AreEqual(new[] { false, false }, Online);
        }

        // ---- pedido e resposta (FR-10) ----

        [Test]
        public void OwnFriends_Request_RaisesRequested_AndChangesNothing()
        {
            (uint Aid, uint Cid, string Name) request = default;
            _friends.Requested += (aid, cid, name) => request = (aid, cid, name);

            _rig.Client.Deliver(new FRIEND_REQUEST(Hex(Entry(BobId, BobCharId, BobName))));

            Assert.AreEqual((BobId, BobCharId, BobName), request);
            CollectionAssert.IsEmpty(_friends.List);
        }

        [Test]
        public void OwnFriends_Accepted_InsertsOnline_WithTheLine()
        {
            List(Entry(CarolId, CarolCharId, CarolName));
            int version = _friends.Version;

            Result(0, BobId, BobCharId, BobName);

            Assert.AreNotEqual(version, _friends.Version);
            CollectionAssert.AreEqual(new[] { CarolName, BobName }, Names);
            CollectionAssert.AreEqual(new[] { false, true }, Online);
            Assert.AreEqual((BobId, BobCharId), (_friends.List[1].AccountId, _friends.List[1].CharId));
            CollectionAssert.AreEqual(new[] { "m821 Bob" }, Lines);
        }

        [TestCase(1, "m822 Bob")] // recusado
        [TestCase(3, "m820 Bob")] // a lista do outro está cheia
        public void OwnFriends_Refused_OnlyAddsTheLine(int result, string line)
        {
            Result(result, BobId, BobCharId, BobName);

            CollectionAssert.IsEmpty(_friends.List);
            CollectionAssert.AreEqual(new[] { line }, Lines);
        }

        // Com a própria lista cheia o Hercules não preenche o que vem depois do result.
        [Test]
        public void OwnFriends_OwnListFull_IgnoresTheOtherFields()
        {
            Result(2, 0xCDCDCDCD, 0xCDCDCDCD, "lixo");

            CollectionAssert.IsEmpty(_friends.List);
            CollectionAssert.AreEqual(new[] { "m819" }, Lines);
        }

        [Test]
        public void OwnFriends_UnknownResult_AddsNoLine()
        {
            Result(4, BobId, BobCharId, BobName);

            CollectionAssert.IsEmpty(_friends.List);
            CollectionAssert.IsEmpty(Lines);
        }

        // ---- remoção (FR-8) ----

        [Test]
        public void OwnFriends_Removed_LeavesTheOthers()
        {
            Two();
            int version = _friends.Version;

            Removed(BobId, BobCharId);

            Assert.AreNotEqual(version, _friends.Version);
            CollectionAssert.AreEqual(new[] { CarolName }, Names);
        }

        [Test]
        public void OwnFriends_Removed_OfAnotherCharacter_IsIgnored()
        {
            Two();

            Removed(BobId, BobCharId + 1);

            CollectionAssert.AreEqual(new[] { BobName, CarolName }, Names);
        }

        [Test]
        public void OwnFriends_Reset_ClearsTheList()
        {
            Two();
            int version = _friends.Version;

            _friends.Reset();

            Assert.AreNotEqual(version, _friends.Version);
            CollectionAssert.IsEmpty(_friends.List);
        }

        // ---- pedidos (FR-8, FR-10) ----

        [Test]
        public void OwnFriends_Requests_SendOnePacket_AndChangeNothing()
        {
            Two();
            var bob = _friends.List[0];
            int version = _friends.Version;
            _rig.Client.ClearRecords();

            Assert.IsTrue(_friends.Add("Dave"));
            AssertOnlySent(new FRIEND_ADD("Dave"));
            Assert.IsTrue(_friends.Remove(bob));
            AssertOnlySent(new FRIEND_REMOVE(BobId, BobCharId));
            Assert.IsTrue(_friends.Reply(77, 88, true));
            AssertOnlySent(new FRIEND_REPLY(77, 88, 1));
            Assert.IsTrue(_friends.Reply(77, 88, false));
            AssertOnlySent(new FRIEND_REPLY(77, 88, 0));

            Assert.AreEqual(version, _friends.Version, "o estado só muda com a resposta");
            CollectionAssert.AreEqual(new[] { BobName, CarolName }, Names);
        }

        [Test]
        public void OwnFriends_Name_IsTrimmed_AndCutAt23Bytes()
        {
            string name = new string('a', 30);

            Assert.IsTrue(_friends.Add("  " + name + "  "));
            AssertOnlySent(new FRIEND_ADD(name.Substring(0, 23)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void OwnFriends_EmptyName_SendsNothing(string name)
        {
            Assert.IsFalse(_friends.Add(name));
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OwnFriends_Requests_OutOfTheWorld_ReturnFalse(bool loadingMap)
        {
            Two();
            var bob = _friends.List[0];
            if (loadingMap) _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            else _rig.Client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "gone"), ConnectionRole.Map);
            Assert.AreNotEqual(FlowState.InGame, _rig.Flow.State);
            _rig.Client.ClearRecords();

            Assert.IsFalse(_friends.Add("Dave"));
            Assert.IsFalse(_friends.Remove(bob));
            Assert.IsFalse(_friends.Reply(77, 88, true));
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }
    }
}
