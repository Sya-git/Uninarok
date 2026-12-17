using System.Linq;
using NUnit.Framework;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.Networking.Tests;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0031 FR-2, FR-3, FR-4, FR-6, FR-7, FR-18, FR-19 (plano §4.2, §5, §6; T2.1, T9.3): o grupo do personagem
    // próprio, com a conexão simulada e sem cena. A tabela de mensagens é a do OwnChatKit: o id N é "mN".
    public sealed class OwnPartyTests
    {
        const string OwnName = "One", BobName = "Bob", CarolName = "Carol", Party = "Grupo";
        const uint OwnCharId = 140593, BobId = 2000002, BobCharId = 150002, CarolId = 2000003, CarolCharId = 150003;

        Rig _rig;
        OwnChatKit _chat;
        OwnParty _party;

        uint OwnId => _rig.Flow.Context.AccountId;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            _chat = new OwnChatKit(_rig.Session);
            _party = PartyOf(_rig);
        }

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
        }

        // Usa WorldSession.Party quando a sessão já o tiver (T2.5); antes disso, um grupo próprio inscrito à parte. Uma
        // segunda instância ao lado da da sessão duplicaria as linhas do chat.
        static OwnParty PartyOf(Rig rig)
        {
            var wired = typeof(WorldSession).GetProperty("Party");
            if (wired != null) return (OwnParty)wired.GetValue(rig.Session);
            var party = new OwnParty(rig.Session, rig.Client, rig.Flow);
            party.Register(new Subscriptions(rig.Client));
            return party;
        }

        // ---- servidor ----

        static string Text(string s, int bytes = 24) => ChatKit.FixedChars(s, bytes);

        // No fio: líder 0 = sim; offline 1 = sim.
        static string Entry(uint aid, uint cid, string name, string map = "prontera.gat", bool leader = false, bool online = true,
                            ushort job = 7, ushort level = 50) =>
            Le(aid) + Le(cid) + Text(name) + Text(map, 16) + (leader ? "00" : "01") + (online ? "00" : "01") + Le16(job) + Le16(level);

        void List(params string[] entries) => _rig.Client.Deliver(new PARTY_LIST(Hex(Text(Party) + string.Concat(entries))));

        void Member(uint aid, uint cid, string name, string map = "prontera.gat", bool leader = false, bool online = true,
                    bool pickup = false, bool loot = false, ushort job = 7, ushort level = 50) =>
            _rig.Client.Deliver(new PARTY_MEMBER(Hex(Le(aid) + Le(cid) + Le(leader ? 0u : 1u) + Le16(job) + Le16(level) + Le16(150) + Le16(200) +
                                                     (online ? "00" : "01") + Text(Party) + Text(name) + Text(map, 16) +
                                                     (pickup ? "01" : "00") + (loot ? "01" : "00"))));

        void Hp(uint aid, int hp, int maxHp) => _rig.Client.Deliver(new PARTY_HP(Hex(Le(aid) + Le((uint)hp) + Le((uint)maxHp))));

        void JobLevel(uint aid, ushort job, ushort level) =>
            _rig.Client.Deliver(new PARTY_MEMBER_JOB_LEVEL(Hex(Le(aid) + Le16(job) + Le16(level))));

        void Dead(uint aid, bool dead) => _rig.Client.Deliver(new PARTY_MEMBER_DEAD(Hex(Le(aid) + (dead ? "01" : "00"))));

        void Left(uint aid, string name, int result = 0) =>
            _rig.Client.Deliver(new PARTY_MEMBER_LEFT(Hex(Le(aid) + Text(name) + $"{result:X2}")));

        void Options(int exp, bool pickup = false, bool loot = false) =>
            _rig.Client.Deliver(new PARTY_OPTIONS(Hex(Le((uint)exp) + (pickup ? "01" : "00") + (loot ? "01" : "00"))));

        // O próprio e o Bob; o líder é quem se pede.
        void Pair(bool ownLeads = true) => List(Entry(OwnId, OwnCharId, OwnName, leader: ownLeads),
                                                Entry(BobId, BobCharId, BobName, "geffen.gat", leader: !ownLeads));

        PartyMember Of(uint aid)
        {
            Assert.IsTrue(_party.TryGetMember(aid, out var member), $"sem o membro {aid}");
            return member;
        }

        string[] Names => _party.Members.Select(m => m.Name).ToArray();
        string[] Lines => _chat.Lines.Select(l => l.Text).ToArray();

        void AssertOnlySent(IOutgoingPacket expected)
        {
            Assert.AreEqual(1, _rig.Client.Sent.Count, "envios");
            CollectionAssert.AreEqual(ChatKit.Bytes(expected), _rig.Client.Sent[0].Bytes);
            _rig.Client.ClearRecords();
        }

        // ---- lista e membros (FR-2, FR-3, FR-4) ----

        [Test]
        public void OwnParty_List_FillsNameAndMembers_WithoutGat()
        {
            Assert.IsFalse(_party.InParty);
            int version = _party.Version;

            Pair();

            Assert.AreNotEqual(version, _party.Version);
            Assert.IsTrue(_party.InParty);
            Assert.AreEqual(Party, _party.Name);
            CollectionAssert.AreEqual(new[] { OwnName, BobName }, Names);
            var bob = Of(BobId);
            Assert.AreEqual((BobCharId, "geffen", false, true), (bob.CharId, bob.Map, bob.Leader, bob.Online));
            Assert.IsTrue(_party.IsLeader);
        }

        [Test]
        public void OwnParty_List_Replaces_AndKeepsTheHp_ByAccountAndCharacter()
        {
            List(Entry(OwnId, OwnCharId, OwnName, leader: true), Entry(BobId, BobCharId, BobName), Entry(CarolId, CarolCharId, CarolName));
            int version = _party.Version;
            Hp(BobId, 30, 100);
            Hp(CarolId, 40, 90);
            Assert.AreNotEqual(version, _party.Version, "o HP muda a versão");

            // O Bob continua; a conta da Carol volta com outro personagem.
            List(Entry(BobId, BobCharId, BobName, leader: true), Entry(CarolId, CarolCharId + 1, "Dave"));

            CollectionAssert.AreEqual(new[] { BobName, "Dave" }, Names);
            Assert.AreEqual((30, 100), (Of(BobId).Hp, Of(BobId).MaxHp));
            Assert.AreEqual((0, 0), (Of(CarolId).Hp, Of(CarolId).MaxHp));
            Assert.IsFalse(_party.IsLeader);
        }

        // Na entrada em um grupo o 0x0AE4 pode chegar antes do primeiro 0x0AE5.
        [Test]
        public void OwnParty_Member_BeforeAnyList_IsInserted()
        {
            Member(OwnId, OwnCharId, OwnName);

            Assert.IsTrue(_party.InParty);
            Assert.AreEqual(Party, _party.Name);
            CollectionAssert.AreEqual(new[] { OwnName }, Names);
            Assert.AreEqual("prontera", Of(OwnId).Map);
        }

        // O Hercules manda o 0x0AE4 de um membro qualquer quando as regras de item mudam.
        [Test]
        public void OwnParty_Member_Updates_WithTheItemRules_AndKeepsTheHp()
        {
            Pair();
            Hp(BobId, 30, 100);
            int version = _party.Version;

            Member(BobId, BobCharId, BobName, "payon.gat", pickup: true, loot: true);

            Assert.AreNotEqual(version, _party.Version);
            CollectionAssert.AreEqual(new[] { OwnName, BobName }, Names);
            Assert.AreEqual(("payon", 30, 100), (Of(BobId).Map, Of(BobId).Hp, Of(BobId).MaxHp));
            Assert.IsTrue(_party.ItemPickupShared);
            Assert.IsTrue(_party.ItemShareShared);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OwnParty_OfflineMember_HasNoHp(bool fromList)
        {
            Pair();
            Hp(BobId, 30, 100);

            if (fromList) List(Entry(OwnId, OwnCharId, OwnName, leader: true), Entry(BobId, BobCharId, BobName, online: false));
            else Member(BobId, BobCharId, BobName, online: false);

            Assert.IsFalse(Of(BobId).Online);
            Assert.AreEqual(0, Of(BobId).Hp);
        }

        [Test]
        public void OwnParty_Hp_OfSomeoneOutside_IsIgnored()
        {
            Pair();

            Hp(CarolId, 30, 100);

            Assert.IsFalse(_party.TryGetMember(CarolId, out _));
            CollectionAssert.AreEqual(new[] { OwnName, BobName }, Names);
        }

        [Test]
        public void OwnParty_Invite_Received_RaisesInvited()
        {
            (uint Id, string Name) invite = default;
            _party.Invited += (id, name) => invite = (id, name);

            _rig.Client.Deliver(new PARTY_INVITE(Hex(Le(77) + Text(Party))));

            Assert.AreEqual((77u, Party), invite);
            Assert.IsFalse(_party.InParty, "o convite não entra no grupo");
        }

        // ---- classe, nível e morte (FR-4, FR-18, FR-19) ----

        [Test]
        [Ignore("pending T9.4")]
        public void OwnParty_JobLevel_UpdatesClassAndLevel()
        {
            Pair();
            Assert.AreEqual((7, 50), (Of(BobId).Job, Of(BobId).Level), "os da lista");
            int version = _party.Version;

            JobLevel(BobId, 4008, 99);
            JobLevel(CarolId, 4009, 10);

            Assert.AreNotEqual(version, _party.Version);
            Assert.AreEqual((4008, 99), (Of(BobId).Job, Of(BobId).Level));
            CollectionAssert.AreEqual(new[] { OwnName, BobName }, Names, "quem não é membro é ignorado");
        }

        // A classe do 0x0AE5 pode estar velha: só vale para quem ainda não estava na lista.
        [Test]
        [Ignore("pending T9.4")]
        public void OwnParty_List_KeepsTheClass_OfAListedMember_AndTakesTheLevel()
        {
            Pair();
            JobLevel(BobId, 4008, 99);

            List(Entry(OwnId, OwnCharId, OwnName, leader: true), Entry(BobId, BobCharId, BobName, job: 7, level: 60),
                 Entry(CarolId, CarolCharId, CarolName, job: 9, level: 20));

            Assert.AreEqual((4008, 60), (Of(BobId).Job, Of(BobId).Level));
            Assert.AreEqual((9, 20), (Of(CarolId).Job, Of(CarolId).Level));

            Member(BobId, BobCharId, BobName, job: 12, level: 61);

            Assert.AreEqual((12, 61), (Of(BobId).Job, Of(BobId).Level), "o 0x0AE4 sempre vale");
        }

        [Test]
        [Ignore("pending T9.4")]
        public void OwnParty_Dead_FollowsThePartyMemberDeadPacket()
        {
            Pair();
            int version = _party.Version;

            Dead(BobId, true);

            Assert.AreNotEqual(version, _party.Version);
            Assert.IsTrue(Of(BobId).Dead);
            version = _party.Version;

            Dead(BobId, false);

            Assert.AreNotEqual(version, _party.Version);
            Assert.IsFalse(Of(BobId).Dead);
        }

        [Test]
        [Ignore("pending T9.4")]
        public void OwnParty_Dead_FollowsTheHp()
        {
            Pair();
            Hp(BobId, 30, 100);

            Hp(BobId, 0, 100);
            Assert.IsTrue(Of(BobId).Dead);

            Hp(BobId, 1, 100);
            Assert.IsFalse(Of(BobId).Dead);
        }

        [TestCase(false)]
        [TestCase(true)]
        [Ignore("pending T9.4")]
        public void OwnParty_OfflineMember_IsNotDead(bool fromList)
        {
            Pair();
            Dead(BobId, true);

            if (fromList) List(Entry(OwnId, OwnCharId, OwnName, leader: true), Entry(BobId, BobCharId, BobName, online: false));
            else Member(BobId, BobCharId, BobName, online: false);

            Assert.IsFalse(Of(BobId).Dead);
        }

        // ---- criação e convite (FR-2, FR-3) ----

        [TestCase(0, "m77")]
        [TestCase(1, "m78")] // nome em uso
        [TestCase(2, "m79")]
        public void OwnParty_CreateAnswer_AddsTheLine(int result, string line)
        {
            _rig.Client.Deliver(new PARTY_CREATE_ACK(Hex($"{result:X2}")));

            CollectionAssert.AreEqual(new[] { line }, Lines);
            Assert.IsFalse(_party.InParty, "o grupo só vem pela lista ou pelo membro");
        }

        [TestCase(0, "m80")]
        [TestCase(1, "m81")]
        [TestCase(2, "m82")]
        [TestCase(3, "m83")]
        [TestCase(4, "m608")]
        [TestCase(5, "m1324")]
        [TestCase(7, "m71")]
        [TestCase(8, "m1388")]
        [TestCase(9, "m1871")]
        public void OwnParty_InviteAnswer_AddsTheLine(int result, string line)
        {
            _rig.Client.Deliver(new PARTY_INVITE_ACK(Hex(Text(BobName) + Le((uint)result))));

            CollectionAssert.AreEqual(new[] { line }, Lines);
        }

        [Test]
        public void OwnParty_InviteAnswer_UnknownCode_AddsNoLine()
        {
            _rig.Client.Deliver(new PARTY_INVITE_ACK(Hex(Text(BobName) + Le(6))));

            CollectionAssert.IsEmpty(Lines);
        }

        // ---- saída e liderança (FR-6) ----

        [TestCase(0)]
        [TestCase(1)]
        public void OwnParty_OtherMemberLeft_IsRemoved(int result)
        {
            Pair();
            int version = _party.Version;

            Left(BobId, BobName, result);

            Assert.AreNotEqual(version, _party.Version);
            Assert.IsTrue(_party.InParty);
            CollectionAssert.AreEqual(new[] { OwnName }, Names);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void OwnParty_OwnLeft_ClearsTheParty(int result)
        {
            Pair();
            int version = _party.Version;

            Left(OwnId, OwnName, result);

            Assert.AreNotEqual(version, _party.Version);
            Assert.IsFalse(_party.InParty);
            Assert.IsFalse(_party.IsLeader);
            CollectionAssert.IsEmpty(_party.Members);
            CollectionAssert.AreEqual(new[] { "m84" }, Lines);
        }

        [TestCase(2)]
        [TestCase(3)]
        public void OwnParty_LeaveRefused_OnlyAddsALine(int result)
        {
            Pair();

            Left(OwnId, OwnName, result);

            Assert.IsTrue(_party.InParty);
            CollectionAssert.AreEqual(new[] { OwnName, BobName }, Names);
            Assert.AreEqual(1, Lines.Length, "a linha de erro");
        }

        [Test]
        public void OwnParty_LeaderChange_MovesTheMark()
        {
            Pair();
            int version = _party.Version;

            _rig.Client.Deliver(new PARTY_LEADER(Hex(Le(OwnId) + Le(BobId))));

            Assert.AreNotEqual(version, _party.Version);
            Assert.IsTrue(Of(BobId).Leader);
            Assert.IsFalse(Of(OwnId).Leader);
            Assert.IsFalse(_party.IsLeader);
        }

        // ---- opções (FR-7) ----

        [Test]
        public void OwnParty_Options_ComeFromTheServer()
        {
            Pair();
            int version = _party.Version;

            Options(1, pickup: true, loot: true);

            Assert.AreNotEqual(version, _party.Version);
            Assert.AreEqual((PartyExp.Even, true, true), (_party.Exp, _party.ItemPickupShared, _party.ItemShareShared));

            _rig.Client.Deliver(new PARTY_EXP_OPTION(Hex(Le(0))));
            Assert.AreEqual(PartyExp.Each, _party.Exp);
            _rig.Client.Deliver(new PARTY_EXP_OPTION(Hex(Le(1))));
            Assert.AreEqual(PartyExp.Even, _party.Exp);
        }

        [Test]
        public void OwnParty_OptionsRefused_GoesBackToEach_WithTheLine()
        {
            Pair();
            Options(1);
            CollectionAssert.IsEmpty(Lines);

            Options(2);

            Assert.AreEqual(PartyExp.Each, _party.Exp);
            CollectionAssert.AreEqual(new[] { "m373" }, Lines);
        }

        // ---- pedidos (FR-2, FR-3, FR-6, FR-7) ----

        [Test]
        public void OwnParty_Requests_SendOnePacket_AndChangeNothing()
        {
            Pair();
            Options(0, pickup: true);
            _rig.Client.ClearRecords();
            var bob = Of(BobId);
            int version = _party.Version;

            Assert.IsTrue(_party.Create("Novo", true, false));
            AssertOnlySent(new PARTY_CREATE("Novo", 1, 0));
            Assert.IsTrue(_party.Invite(CarolName));
            AssertOnlySent(new PARTY_INVITE_BY_NAME(CarolName));
            Assert.IsTrue(_party.ReplyInvite(77, true));
            AssertOnlySent(new PARTY_INVITE_REPLY(77, 1));
            Assert.IsTrue(_party.ReplyInvite(77, false));
            AssertOnlySent(new PARTY_INVITE_REPLY(77, 0));
            Assert.IsTrue(_party.Leave());
            AssertOnlySent(new PARTY_LEAVE());
            Assert.IsTrue(_party.Expel(bob));
            AssertOnlySent(new PARTY_EXPEL(BobId, BobName));
            Assert.IsTrue(_party.PassLeadership(bob));
            AssertOnlySent(new PARTY_PASS_LEADERSHIP(BobId));
            Assert.IsTrue(_party.ChangeOptions(PartyExp.Even, true));
            AssertOnlySent(new PARTY_CHANGE_OPTIONS(1, 1, 1)); // a coleta vai como está

            Assert.AreEqual(version, _party.Version, "o estado só muda com a resposta");
            CollectionAssert.AreEqual(new[] { OwnName, BobName }, Names);
        }

        [Test]
        [Ignore("pending T9.4")]
        public void OwnParty_ChangeOptions_SendsThePickupRule_AndChangesNothing()
        {
            Pair();
            Options(0, pickup: true);
            _rig.Client.ClearRecords();
            int version = _party.Version;

            Assert.IsTrue(_party.ChangeOptions(PartyExp.Even, false, true));
            AssertOnlySent(new PARTY_CHANGE_OPTIONS(1, 0, 1));
            Assert.IsTrue(_party.ChangeOptions(PartyExp.Each, true, false));
            AssertOnlySent(new PARTY_CHANGE_OPTIONS(0, 1, 0));

            Assert.AreEqual(version, _party.Version, "o estado só muda com a resposta");
            Assert.IsTrue(_party.ItemPickupShared);
        }

        [Test]
        public void OwnParty_Names_AreTrimmed_AndCutAt23Bytes()
        {
            string name = new string('a', 30);

            Assert.IsTrue(_party.Create("  " + name + "  ", false, true));
            AssertOnlySent(new PARTY_CREATE(name.Substring(0, 23), 0, 1));
            Assert.IsTrue(_party.Invite("  " + CarolName + " "));
            AssertOnlySent(new PARTY_INVITE_BY_NAME(CarolName));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void OwnParty_EmptyName_SendsNothing(string name)
        {
            Assert.IsFalse(_party.Create(name, false, false));
            Assert.IsFalse(_party.Invite(name));
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OwnParty_Requests_OutOfTheWorld_ReturnFalse(bool loadingMap)
        {
            Pair();
            var bob = Of(BobId);
            if (loadingMap) _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            else _rig.Client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "gone"), ConnectionRole.Map);
            Assert.AreNotEqual(FlowState.InGame, _rig.Flow.State);
            _rig.Client.ClearRecords();

            Assert.IsFalse(_party.Create("Novo", false, false));
            Assert.IsFalse(_party.Invite(CarolName));
            Assert.IsFalse(_party.ReplyInvite(77, true));
            Assert.IsFalse(_party.Leave());
            Assert.IsFalse(_party.Expel(bob));
            Assert.IsFalse(_party.PassLeadership(bob));
            Assert.IsFalse(_party.ChangeOptions(PartyExp.Even, false));
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // ---- troca de mapa (plano §5) ----

        [TestCase(false)]
        [TestCase(true)]
        public void OwnParty_MapChange_KeepsTheParty(bool otherMapServer)
        {
            Pair();
            Options(1, loot: true);
            Hp(BobId, 30, 100);

            if (otherMapServer)
            {
                _rig.Client.Deliver(new MAP_SERVER_CHANGE(new byte[MAP_SERVER_CHANGE.Size - 2]));
                Assert.AreEqual(FlowState.ConnectingToMap, _rig.Flow.State);
                _rig.Client.RaiseConnected(ConnectionRole.Map);
                _rig.Client.Deliver(TestPackets.AuthenticationAccepted());
            }
            else _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            _rig.Session.BeginMap(_rig.Grid);
            _rig.Flow.MapLoaded();

            Assert.IsTrue(_party.InParty);
            Assert.AreEqual(Party, _party.Name);
            CollectionAssert.AreEqual(new[] { OwnName, BobName }, Names);
            Assert.AreEqual((30, 100), (Of(BobId).Hp, Of(BobId).MaxHp));
            Assert.AreEqual((PartyExp.Even, true), (_party.Exp, _party.ItemShareShared));
            Hp(BobId, 20, 100);
            Assert.AreEqual(20, Of(BobId).Hp, "continua a receber");
        }
    }
}
