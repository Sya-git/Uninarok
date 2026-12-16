using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.World.Chat;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0031 FR-12, FR-13 (plano §4.4, §6; T3.1): o canal do grupo e os comandos de grupo, com a conexão simulada e sem
    // cena. Escritos antes do código.
    public sealed class OwnChatPartyTests
    {
        const string OwnName = "One", BobName = "Bob", Party = "Grupo";
        const uint OwnCharId = 140593, BobId = 2000002, BobCharId = 150002;

        Rig _rig;
        OwnChatKit _chat;
        readonly List<(uint Id, string Text)> _spoke = new List<(uint, string)>();

        uint OwnId => _rig.Flow.Context.AccountId;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            _chat = new OwnChatKit(_rig.Session);
            _spoke.Clear();
            ChatKit.On(_chat.Chat, "Spoke", new Action<uint, string>((id, text) => _spoke.Add((id, text))));
        }

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
        }

        // ---- servidor ----

        // No fio: líder 0 = sim; offline 1 = sim.
        static string Entry(uint aid, uint cid, string name, bool leader) =>
            Le(aid) + Le(cid) + ChatKit.FixedChars(name, 24) + ChatKit.FixedChars("prontera.gat", 16) +
            (leader ? "00" : "01") + "00" + Le16(7) + Le16(50);

        void JoinParty()
        {
            _rig.Client.Deliver(new PARTY_LIST(Hex(ChatKit.FixedChars(Party, 24) + Entry(OwnId, OwnCharId, OwnName, true) +
                                                   Entry(BobId, BobCharId, BobName, false))));
            Assert.IsTrue(_rig.Session.Party.InParty);
            _chat.Log.ClearLines();
            _rig.Client.ClearRecords();
        }

        void HearParty(uint aid, string text) => _rig.Client.Deliver(new PARTY_MESSAGE(Hex(Le(aid) + ChatKit.Chars(text) + "00")));

        // ---- envios ----

        void AssertOnlySent(byte[] expected)
        {
            Assert.AreEqual(1, _rig.Client.Sent.Count, "envios");
            CollectionAssert.AreEqual(expected, _rig.Client.Sent[0].Bytes);
        }

        static byte[] Speech(string text) => ChatKit.Bytes(new GLOBAL_CHAT(OwnName, text));

        void Say(string line, string whisperTo = null) => _chat.Submit(line, whisperTo, ChatDestination.Party);

        // ---- roteamento (FR-12) ----

        [Test, Ignore("pending T3.2")]
        public void OwnChatParty_Text_ToTheParty_IsPartySpeech()
        {
            JoinParty();

            Say("olá grupo");

            AssertOnlySent(ChatKit.Bytes(new PARTY_SAY(OwnName, "olá grupo")));
            Assert.AreEqual(0, _chat.Lines.Length, "a linha vem do servidor (0x0109)");
        }

        [Test, Ignore("pending T3.2")]
        public void OwnChatParty_Text_ToTheParty_WithoutAParty_IsGeneralSpeech()
        {
            Say("oi");

            AssertOnlySent(Speech("oi"));
        }

        [Test, Ignore("pending T3.2")]
        public void OwnChatParty_Text_ToAll_InAParty_IsGeneralSpeech()
        {
            JoinParty();

            _chat.Submit("oi");

            AssertOnlySent(Speech("oi"));
        }

        [Ignore("pending T3.2")]
        [TestCase("@where")]
        [TestCase("#main oi")]
        public void OwnChatParty_AtAndHash_ToTheParty_GoToTheGeneralChat(string line)
        {
            JoinParty();

            Say(line);

            AssertOnlySent(Speech(line));
        }

        [Test, Ignore("pending T3.2")]
        public void OwnChatParty_Slash_ToTheParty_IsACommand()
        {
            JoinParty();

            Say("/naoexiste");

            Assert.AreEqual(0, _rig.Client.Sent.Count);
            StringAssert.Contains("/naoexiste", _chat.Only.Text);
        }

        [Test, Ignore("pending T3.2")]
        public void OwnChatParty_WhisperTarget_ComesBeforeTheParty()
        {
            JoinParty();

            Say("oi", "Ana");

            AssertOnlySent(ChatKit.Bytes(new WHISPER_SEND("Ana", "oi")));
        }

        // ---- fala recebida (FR-12) ----

        [Test, Ignore("pending T3.2")]
        public void OwnChatParty_Message_IsAPartyLine()
        {
            JoinParty();

            HearParty(BobId, BobName + " : oi");

            var line = _chat.Only;
            Assert.AreEqual(("Party", "Talk", BobName + " : oi"), (line.Kind, line.Category, line.Text));
            Assert.IsFalse(line.Markup, "texto de jogador nunca é marcação");
        }

        [Test, Ignore("pending T3.2")]
        public void OwnChatParty_Message_OfAUnitInTheWorld_RaisesSpoke()
        {
            JoinParty();
            _rig.Client.Deliver(Stand(BobId, 151, 200, type: 0));
            Assert.IsTrue(_rig.Has(BobId));

            HearParty(BobId, BobName + " : oi");

            CollectionAssert.AreEqual(new[] { (BobId, BobName + " : oi") }, _spoke);
        }

        // A própria fala volta pelo mesmo pacote.
        [Test, Ignore("pending T3.2")]
        public void OwnChatParty_OwnMessage_IsAPartyLine_WithABalloonOnSelf()
        {
            JoinParty();

            HearParty(OwnId, OwnName + " : oi");

            Assert.AreEqual("Party", _chat.Only.Kind);
            CollectionAssert.AreEqual(new[] { (OwnId, OwnName + " : oi") }, _spoke);
        }

        [Test, Ignore("pending T3.2")]
        public void OwnChatParty_Message_OfAUnitOutOfSight_HasNoBalloon()
        {
            JoinParty();
            Assert.IsFalse(_rig.Has(BobId));

            HearParty(BobId, BobName + " : oi");

            Assert.AreEqual("Party", _chat.Only.Kind);
            Assert.AreEqual(0, _spoke.Count);
        }

        // ---- comandos (FR-13) ----

        [Ignore("pending T3.3")]
        [TestCase("/organize Grupo", "Grupo")]
        [TestCase("/organize  Os Bons ", "Os Bons")]
        public void OwnChatParty_Organize_CreatesWithEachPickup_AndIndividualShare(string line, string name)
        {
            _chat.Submit(line);

            AssertOnlySent(ChatKit.Bytes(new PARTY_CREATE(name, 0, 0)));
            Assert.AreEqual(0, _chat.Lines.Length, "a resposta vem do servidor");
        }

        [Test, Ignore("pending T3.3")]
        public void OwnChatParty_Invite_InvitesByName()
        {
            JoinParty();

            _chat.Submit("/invite Ana Maria");

            AssertOnlySent(ChatKit.Bytes(new PARTY_INVITE_BY_NAME("Ana Maria")));
            Assert.AreEqual(0, _chat.Lines.Length);
        }

        [Test, Ignore("pending T3.3")]
        public void OwnChatParty_Leave_LeavesWithoutAsking()
        {
            JoinParty();

            _chat.Submit("/leave");

            AssertOnlySent(ChatKit.Bytes(new PARTY_LEAVE()));
            Assert.AreEqual(0, _chat.Lines.Length);
            Assert.IsTrue(_rig.Session.Party.InParty, "o grupo só muda com a resposta");
        }

        [Ignore("pending T3.3")]
        [TestCase("/organize")]
        [TestCase("/organize   ")]
        [TestCase("/invite")]
        [TestCase("/invite   ")]
        public void OwnChatParty_WithoutArgument_ShowsTheUsage(string line)
        {
            _chat.Submit(line);

            Assert.AreEqual(0, _rig.Client.Sent.Count);
            StringAssert.StartsWith("Uso: " + line.Trim(), _chat.Only.Text);
        }
    }
}
