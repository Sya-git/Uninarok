using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0022 FR-23 a FR-28, FR-37 (plano §4.3, §6; T6.1): as salas de chat (WorldSession.Rooms), com a conexão simulada e
    // sem cena. Escritos antes do código: o que ainda não existe é achado por nome, por reflexão.
    public sealed class OwnChatRoomsTests
    {
        const string OwnName = "One";
        const uint Owner = 2000003;
        const uint ChatId = 501;
        const byte Private = 0, Public = 1;

        Rig _rig;
        OwnChatKit _chat;
        object _rooms;
        int _entered;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            _chat = null; // o NUnit reaproveita a instância do fixture
            _rooms = null;
            _entered = 0;
        }

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
        }

        OwnChatKit Chat => _chat ??= new OwnChatKit(_rig.Session);

        object Rooms
        {
            get
            {
                if (_rooms != null) return _rooms;
                _rooms = ChatKit.Get(_rig.Session, "Rooms");
                ChatKit.On(_rooms, "MemberEntered", new Action(() => _entered++));
                return _rooms;
            }
        }

        // ---- pedidos ----

        bool Create(string title, int limit, bool isPublic, string password) =>
            (bool)ChatKit.Call(Rooms, "Create", title, limit, isPublic, password);

        bool Join(string password = "") => (bool)ChatKit.Call(Rooms, "Join", ChatId, password);

        bool Change(string title, int limit, bool isPublic, string password) =>
            (bool)ChatKit.Call(Rooms, "Change", title, limit, isPublic, password);

        bool PassOwner(string name) => (bool)ChatKit.Call(Rooms, "PassOwner", name);
        bool Kick(string name) => (bool)ChatKit.Call(Rooms, "Kick", name);
        bool Leave() => (bool)ChatKit.Call(Rooms, "Leave");

        // ---- estado ----

        object Current => ChatKit.Get(Rooms, "Current");
        object CurrentInfo => ChatKit.Get(Current, "Info");
        bool IsOwner => (bool)ChatKit.Get(Current, "IsOwner");
        bool Locked => _rig.Session.Own.Locked;
        int Version => (int)ChatKit.Get(Rooms, "Version");

        (string Name, bool Owner)[] Members => ((IEnumerable)ChatKit.Get(Current, "Members")).Cast<object>()
            .Select(m => ((string)ChatKit.Get(m, "Item1"), (bool)ChatKit.Get(m, "Item2"))).ToArray();

        Dictionary<uint, object> Plates => ((IEnumerable)ChatKit.Get(Rooms, "Plates")).Cast<object>()
            .ToDictionary(p => (uint)ChatKit.Get(p, "Key"), p => ChatKit.Get(p, "Value"));

        static (uint ChatId, uint OwnerId, int Limit, int Users, int Type, string Title) Info(object info) =>
            ((uint)ChatKit.Get(info, "ChatId"), (uint)ChatKit.Get(info, "OwnerId"), (ushort)ChatKit.Get(info, "Limit"),
                (ushort)ChatKit.Get(info, "Users"), (byte)ChatKit.Get(info, "Type"), (string)ChatKit.Get(info, "Title"));

        // ---- servidor ----

        static string Name24(string name) => ChatKit.FixedChars(name, 24);

        static byte[] Room(uint owner, uint chatId, int limit, int users, byte type, string title) =>
            Hex(Le(owner) + Le(chatId) + Le16(limit) + Le16(users) + $"{type:X2}" + ChatKit.Chars(title));

        void Plate(int users = 1, int limit = 20, byte type = Public, string title = "Sala") =>
            _rig.Client.Deliver(new ROOM_ENTRY(Room(Owner, ChatId, limit, users, type, title)));

        void Changed(uint owner, int users, int limit, byte type, string title) =>
            _rig.Client.Deliver(new ROOM_CHANGE(Room(owner, ChatId, limit, users, type, title)));

        void Removed() => _rig.Client.Deliver(new ROOM_REMOVE(Hex(Le(ChatId))));
        void Created(byte result) => _rig.Client.Deliver(new ROOM_CREATE_ACK(Hex($"{result:X2}")));
        void Refused(byte result) => _rig.Client.Deliver(new ROOM_JOIN_REFUSED(Hex($"{result:X2}")));

        // Papel 0 é o dono.
        void Joined(params (string Name, bool Owner)[] members) => _rig.Client.Deliver(new ROOM_JOINED(Hex(
            Le(ChatId) + string.Concat(members.Select(m => Le(m.Owner ? 0u : 1u) + Name24(m.Name))))));

        void Entry(string name, int users) => _rig.Client.Deliver(new ROOM_MEMBER_ENTRY(Hex(Le16(users) + Name24(name))));

        void Exit(string name, int users, bool kicked = false) =>
            _rig.Client.Deliver(new ROOM_MEMBER_EXIT(Hex(Le16(users) + Name24(name) + (kicked ? "01" : "00"))));

        void Role(string name, bool owner) =>
            _rig.Client.Deliver(new ROOM_ROLE_CHANGE(Hex(Le(owner ? 0u : 1u) + Name24(name))));

        // Dono: cria a sala e recebe o ack (H3: o 0x00D7 dela não chega).
        void InOwnRoom()
        {
            Assert.IsTrue(Create("Minha sala", 20, true, ""));
            Created(0);
        }

        // Membro da sala do Bob.
        void InBobsRoom()
        {
            Plate();
            Assert.IsTrue(Join());
            Joined(("Bob", true), (OwnName, false));
        }

        void AssertOnlySent(IOutgoingPacket expected)
        {
            Assert.AreEqual(1, _rig.Client.Sent.Count, "envios");
            CollectionAssert.AreEqual(ChatKit.Bytes(expected), _rig.Client.Sent[0].Bytes);
        }

        // ---- criar (FR-23) ----

        [Test]
        public void Create_PublicRoom_SendsTheRequest_AndTheRoomOnlyExistsAfterTheAck()
        {
            Assert.IsTrue(Create("Sala ção", 20, true, ""));

            AssertOnlySent(new ROOM_CREATE(20, Public, "", "Sala ção"));
            Assert.IsNull(Current);
            Assert.IsFalse(Locked);
        }

        [Test]
        public void Create_PrivateRoomWithPassword_AfterTheAck_IAmTheOwnerAndTheOnlyMember()
        {
            Assert.IsTrue(Create("Segredo", 5, false, "abc12345"));
            AssertOnlySent(new ROOM_CREATE(5, Private, "abc12345", "Segredo"));
            int version = Version;

            Created(0);

            var info = Info(CurrentInfo);
            Assert.AreEqual((_rig.Flow.Context.AccountId, 5, 1, (int)Private, "Segredo"),
                (info.OwnerId, info.Limit, info.Users, info.Type, info.Title));
            Assert.IsTrue(IsOwner);
            CollectionAssert.AreEqual(new[] { (OwnName, true) }, Members);
            Assert.Greater(Version, version);
        }

        [TestCase("", 20, "")]
        [TestCase("1234567890123456789012345678901234567", 20, "")]
        [TestCase("Sala", 1, "")]
        [TestCase("Sala", 21, "")]
        [TestCase("Sala", 20, "123456789")]
        public void Create_OutOfTheLimits_SendsNothing(string title, int limit, string password)
        {
            Assert.IsFalse(Create(title, limit, false, password));
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [TestCase("1", 2)]
        [TestCase("123456789012345678901234567890123456", 20)]
        public void Create_AtTheLimits_IsSent(string title, int limit) => Assert.IsTrue(Create(title, limit, true, ""));

        [TestCase(1)]
        [TestCase(2)]
        public void Create_RefusedByTheAck_IsAnErrorLine_AndThereIsNoRoom(int result)
        {
            var chat = Chat;
            Assert.IsTrue(Create("Sala", 20, true, ""));

            Created((byte)result);

            Assert.AreEqual("Error", chat.Only.Kind);
            Assert.IsNull(Current);
            Assert.IsFalse(Locked);
        }

        // ---- placas (FR-24) ----

        [Test]
        public void Plates_FollowTheServer_ByChatId()
        {
            Assert.AreEqual(0, Plates.Count);
            int version = Version;

            Plate(users: 1, limit: 20, type: Private, title: "Sala ção");
            Assert.AreEqual((ChatId, Owner, 20, 1, (int)Private, "Sala ção"), Info(Plates[ChatId]));
            Assert.Greater(Version, version);

            // Quem entra ou sai faz o servidor mandar o 0x00D7 de novo.
            Plate(users: 2);
            Assert.AreEqual(1, Plates.Count);
            Assert.AreEqual(2, Info(Plates[ChatId]).Users);

            version = Version;
            Changed(Owner, 3, 10, Public, "Outra");
            Assert.AreEqual((ChatId, Owner, 10, 3, (int)Public, "Outra"), Info(Plates[ChatId]));
            Assert.Greater(Version, version);

            version = Version;
            Removed();
            Assert.AreEqual(0, Plates.Count);
            Assert.Greater(Version, version);
        }

        // ---- placas velhas (FR-24, D16) ----

        void PlayerOwnerInSight() => _rig.Client.Deliver(Stand(Owner, 150, 151, type: 0, gid: 5, job: 7));

        [TestCase((byte)0)] // fora da vista
        [TestCase((byte)2)] // desconectou
        [TestCase((byte)3)] // teleportou
        public void Plate_OfAnOwnerWhoLeavesTheView_IsDropped(byte reason)
        {
            PlayerOwnerInSight();
            Plate();
            Assert.AreEqual(1, Plates.Count);
            int version = Version;

            _rig.Client.Deliver(VanishPacket(Owner, reason));

            Assert.AreEqual(0, Plates.Count);
            Assert.Greater(Version, version);
        }

        [TestCase((byte)1)] // morreu
        [TestCase((byte)4)] // fingiu de morto
        public void Plate_OfAnOwnerWhoStaysInView_Remains(byte reason)
        {
            PlayerOwnerInSight();
            Plate();

            _rig.Client.Deliver(VanishPacket(Owner, reason));

            Assert.AreEqual(1, Plates.Count);
        }

        // O Hercules reenvia o 0x00D7 logo depois de o dono sair da vista; se a sala fecha longe, o 0x00D8 não chega.
        [Test]
        public void Plate_ResentAfterThePlayerLeft_IsDroppedWhenThePlayerComesBack()
        {
            PlayerOwnerInSight();
            Plate();
            _rig.Client.Deliver(VanishPacket(Owner, 0));
            Plate();

            PlayerOwnerInSight();

            Assert.AreEqual(0, Plates.Count);
        }

        [Test]
        public void Plate_OfAnNpc_ArrivingBeforeItsEntry_Remains()
        {
            Plate();

            _rig.Client.Deliver(Stand(Owner, 150, 151, type: 6));

            Assert.AreEqual(1, Plates.Count);
        }

        // ---- entrar (FR-25) ----

        [Test]
        public void Join_SendsTheRequest_AndTheMemberListMountsTheRoomWithThePlateData()
        {
            Plate(users: 2, limit: 8, type: Private, title: "Segredo");

            Assert.IsTrue(Join("abc"));
            AssertOnlySent(new ROOM_JOIN(ChatId, "abc"));
            Assert.IsNull(Current);
            Assert.IsFalse(Locked);

            Joined(("Bob", true), (OwnName, false));

            var info = Info(CurrentInfo);
            Assert.AreEqual((ChatId, Owner, 8, 2, (int)Private, "Segredo"),
                (info.ChatId, info.OwnerId, info.Limit, info.Users, info.Type, info.Title));
            CollectionAssert.AreEqual(new[] { ("Bob", true), (OwnName, false) }, Members);
            Assert.IsFalse(IsOwner);
            Assert.IsTrue(Locked);
            Assert.AreEqual(0, _entered, "FR-37: a lista recebida ao entrar não é entrada de ninguém");
        }

        // FR-25: cheia, senha errada, expulso, zeny, nível baixo, nível alto e classe.
        [Test]
        public void Join_Refused_SaysWhy_ADifferentReasonForEachResult()
        {
            var chat = Chat;
            Plate();
            var reasons = new List<string>();

            foreach (byte result in new byte[] { 0, 1, 2, 4, 5, 6, 7 })
            {
                chat.Log.ClearLines();
                Assert.IsTrue(Join());
                Refused(result);

                var line = chat.Only;
                Assert.AreEqual("Error", line.Kind, $"resultado {result}");
                reasons.Add(line.Text);
                Assert.IsNull(Current, $"resultado {result}");
                Assert.IsFalse(Locked);
            }

            CollectionAssert.AllItemsAreUnique(reasons);
        }

        // ---- membros (FR-26, FR-37) ----

        [Test]
        public void Members_EnterAndLeave_AndOnlyAnotherPersonsEntryIsRaised()
        {
            InOwnRoom();
            int version = Version;

            Entry("Bob", 2);
            CollectionAssert.AreEqual(new[] { (OwnName, true), ("Bob", false) }, Members);
            Assert.AreEqual(2, Info(CurrentInfo).Users);
            Assert.AreEqual(1, _entered, "FR-37");
            Assert.Greater(Version, version);

            Entry("Ana", 3);
            Assert.AreEqual(2, _entered);

            version = Version;
            Exit("Bob", 2);
            CollectionAssert.AreEqual(new[] { (OwnName, true), ("Ana", false) }, Members);
            Assert.AreEqual(2, Info(CurrentInfo).Users);
            Assert.AreEqual(2, _entered, "a saída não é entrada");
            Assert.Greater(Version, version);
        }

        [Test]
        public void RoomChange_WhileInside_UpdatesTheRoom()
        {
            InBobsRoom();

            Changed(Owner, 2, 10, Private, "Novo título");

            var info = Info(CurrentInfo);
            Assert.AreEqual((10, 2, (int)Private, "Novo título"), (info.Limit, info.Users, info.Type, info.Title));
        }

        // ---- dono (FR-27) ----

        [Test]
        public void Change_OfTheOwner_SendsTheRequest_AndTheAnswerUpdatesTheRoom()
        {
            InOwnRoom();
            _rig.Client.ClearRecords();

            Assert.IsTrue(Change("Outra", 4, false, "xyz"));
            AssertOnlySent(new ROOM_CHANGE_REQUEST(4, Private, "xyz", "Outra"));

            Changed(_rig.Flow.Context.AccountId, 1, 4, Private, "Outra");
            var info = Info(CurrentInfo);
            Assert.AreEqual((4, (int)Private, "Outra"), (info.Limit, info.Type, info.Title));
            Assert.IsTrue(IsOwner);
        }

        // O servidor manda o 0x00E1 em pares: o antigo dono vira membro e o novo vira dono.
        [Test]
        public void PassOwner_SendsTheRequest_AndTheRolesChangeWithTheAnswer()
        {
            InOwnRoom();
            Entry("Bob", 2);
            _rig.Client.ClearRecords();

            Assert.IsTrue(PassOwner("Bob"));
            AssertOnlySent(new ROOM_OWNER_REQUEST("Bob"));

            Role(OwnName, false);
            Role("Bob", true);

            CollectionAssert.AreEquivalent(new[] { (OwnName, false), ("Bob", true) }, Members);
            Assert.IsFalse(IsOwner);
            Assert.IsTrue(Locked, "continua na sala");
        }

        [Test]
        public void TheOwnerLeaving_PassesTheRoomToMe()
        {
            InBobsRoom();

            Role("Bob", false);
            Role(OwnName, true);
            Exit("Bob", 1);

            CollectionAssert.AreEqual(new[] { (OwnName, true) }, Members);
            Assert.IsTrue(IsOwner);
        }

        [Test]
        public void Kick_SendsTheRequest_AndTheMemberGoesWithTheAnswer()
        {
            InOwnRoom();
            Entry("Bob", 2);
            _rig.Client.ClearRecords();

            Assert.IsTrue(Kick("Bob"));
            AssertOnlySent(new ROOM_KICK("Bob"));

            Exit("Bob", 1, kicked: true);
            CollectionAssert.AreEqual(new[] { (OwnName, true) }, Members);
            Assert.IsTrue(Locked);
        }

        // FR-27: quem é expulso não volta àquela sala (o servidor recusa com o resultado 2).
        [Test]
        public void Kicked_IAmToldAndOut_AndComingBackIsRefused()
        {
            var chat = Chat;
            InBobsRoom();
            chat.Log.ClearLines();

            Exit(OwnName, 1, kicked: true);

            Assert.IsNull(Current);
            Assert.IsFalse(Locked);
            Assert.IsNotEmpty(chat.Lines, "a expulsão é avisada");
            chat.Log.ClearLines();

            Plate();
            Assert.IsTrue(Join());
            Refused(2);

            Assert.IsNull(Current);
            Assert.IsFalse(Locked);
            Assert.AreEqual("Error", chat.Only.Kind);
        }

        // Numa sala, o servidor ignora criar e entrar; expulsar a si mesmo baniria o dono.
        [Test]
        public void Requests_TheServerWouldIgnoreOrThatHurtTheOwner_SendNothing()
        {
            InOwnRoom();
            Entry("Bob", 2);
            _rig.Client.ClearRecords();

            Assert.IsFalse(Create("Outra", 20, true, ""));
            Assert.IsFalse(Join());
            Assert.IsFalse(Kick(OwnName));
            Assert.IsFalse(PassOwner("Ninguém"));
            Role("Bob", true);
            Assert.IsFalse(Kick("Bob"), "já não é o dono");
            Assert.IsFalse(Change("Outra", 4, true, ""));
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // H3: o criador não recebe o ChatId; o 0x00DF é o primeiro pacote a trazê-lo.
        [Test]
        public void RoomChange_OfTheRoomICreated_BringsItsChatId()
        {
            InOwnRoom();
            Assert.AreEqual(0u, Info(CurrentInfo).ChatId);

            Changed(_rig.Flow.Context.AccountId, 1, 4, Public, "Outra");

            Assert.AreEqual(ChatId, Info(CurrentInfo).ChatId);
        }

        // ---- trava e saída (FR-28) ----

        [Test]
        public void Lock_GoesOnWithTheRoom_AndOffWhenIAmOut_WithoutTouchingTheOtherReasons()
        {
            InOwnRoom();
            Assert.IsTrue(Locked);
            _rig.Session.Own.SetLock(ActionLock.NpcDialog, false);
            Assert.IsTrue(Locked, "a trava é a da sala");
            _rig.Client.ClearRecords();

            Assert.IsTrue(Leave());
            AssertOnlySent(new ROOM_LEAVE());
            Exit(OwnName, 0);

            Assert.IsNull(Current);
            Assert.IsFalse(Locked);
        }

        [Test]
        public void ClearMap_DropsThePlatesAndTheRoom_AndUnlocks()
        {
            InBobsRoom();

            ChatKit.Call(Rooms, "ClearMap");

            Assert.AreEqual(0, Plates.Count);
            Assert.IsNull(Current);
            Assert.IsFalse(Locked);
        }

        [Test]
        public void Disconnect_DropsThePlatesAndTheRoom_AndUnlocks()
        {
            InBobsRoom();

            _rig.Client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "gone"), ConnectionRole.Map);

            Assert.AreEqual(0, Plates.Count);
            Assert.IsNull(Current);
            Assert.IsFalse(Locked);
        }
    }
}
