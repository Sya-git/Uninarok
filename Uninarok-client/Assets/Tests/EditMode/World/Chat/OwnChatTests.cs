using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0022 FR-8 a FR-10, FR-12 a FR-14, FR-16 (plano §4.2, §6): o roteamento do que se digita, a fala recebida, as
    // mensagens de tabela e o sussurro, com a conexão simulada e sem cena. Escritos antes do código (T2.1).
    public sealed class OwnChatTests
    {
        const uint Other = 2000003;
        const string OwnName = "One";
        // Cor RGB FF8000, como o servidor a manda em BGR.
        const string ColorBgr = "FF800000";
        const string ColorRgb = "0080FF00";
        const uint Orange = 0xFF8000;

        Rig _rig;
        OwnChatKit _chat;
        readonly List<(uint Id, string Text)> _spoke = new List<(uint, string)>();

        uint OwnId => _rig.Flow.Context.AccountId;

        [SetUp]
        public void SetUp() => _rig = new Rig().ToInGame(OwnCharacterTests.Character());

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
            _spoke.Clear();
            _chat = null;
        }

        OwnChatKit Chat
        {
            get
            {
                if (_chat != null) return _chat;
                _chat = new OwnChatKit(_rig.Session);
                ChatKit.On(_chat.Chat, "Spoke", new Action<uint, string>((id, text) => _spoke.Add((id, text))));
                return _chat;
            }
        }

        // ---- pacotes de entrada ----

        void Hear(uint unit, string text) => _rig.Client.Deliver(new UNIT_MESSAGE(Hex(Le(unit) + ChatKit.Chars(text) + "00")));
        void Own(string text) => _rig.Client.Deliver(new OWN_MESSAGE(Hex(ChatKit.Chars(text) + "00")));
        void Colored(uint unit, string text) => _rig.Client.Deliver(new COLOR_MESSAGE(Hex(Le(unit) + ColorBgr + ChatKit.Chars(text) + "00")));
        void Whisper(string name, string text) =>
            _rig.Client.Deliver(new WHISPER(Hex(Le(150001) + ChatKit.FixedChars(name, 24) + "00" + ChatKit.Chars(text) + "00")));
        void Ack(byte result) => _rig.Client.Deliver(new WHISPER_ACK(Hex($"{result:X2}" + Le(OwnId))));

        // ---- envios ----

        void AssertOnlySent(byte[] expected)
        {
            Assert.AreEqual(1, _rig.Client.Sent.Count, "envios");
            CollectionAssert.AreEqual(expected, _rig.Client.Sent[0].Bytes);
        }

        static byte[] Speech(string text) => ChatKit.Bytes(new GLOBAL_CHAT(OwnName, text));

        // ---- emotes (FR-20, T5.4) ----

        [Test]
        public void RequestEmote_AsksTheServer_AndAReceivedEmoteIsRaised()
        {
            var raised = new System.Collections.Generic.List<(uint, int)>();
            _rig.Session.Chat.Emoted += (unit, type) => raised.Add((unit, type));

            _rig.Session.Chat.RequestEmote(3);
            _rig.Client.Deliver(new EMOTION(Hex(Le(Other) + "03")));

            AssertOnlySent(ChatKit.Bytes(new EMOTION_REQUEST(3)));
            CollectionAssert.AreEqual(new[] { (Other, 3) }, raised);
        }

        // ---- roteamento (FR-8, FR-16, T2.4) ----

        [Test]
        public void Submit_Empty_DoesNothing()
        {
            Chat.Submit("");

            Assert.AreEqual(0, _rig.Client.Sent.Count);
            Assert.AreEqual(0, Chat.Lines.Length);
        }

        [Test]
        public void Submit_Text_IsSpeechWithTheOwnName()
        {
            Chat.Submit("olá a todos");

            AssertOnlySent(Speech("olá a todos"));
            Assert.AreEqual(0, Chat.Lines.Length, "a linha vem do servidor (0x008E)");
        }

        [TestCase("@where")]
        [TestCase("#main oi")]
        public void Submit_AtAndHash_GoToTheServer(string line)
        {
            Chat.Submit(line);

            AssertOnlySent(Speech(line));
        }

        [TestCase(12, 12)]
        [TestCase(13, 12)]
        [TestCase(40, 12)]
        public void Submit_LongRunsOfSpaces_AreCutTo12(int typed, int sent) // H1
        {
            Chat.Submit("a" + new string(' ', typed) + "b");

            AssertOnlySent(Speech("a" + new string(' ', sent) + "b"));
        }

        // ---- fala recebida (FR-9, FR-13, T2.4) ----

        [Test]
        public void UnitMessage_IsTalk_WithABalloon()
        {
            var chat = Chat;

            Hear(Other, "Fulano : oi");

            var line = chat.Only;
            Assert.AreEqual(("Talk", "Talk", "Fulano : oi"), (line.Kind, line.Category, line.Text));
            Assert.IsFalse(line.Markup, "texto de jogador nunca é marcação");
            CollectionAssert.AreEqual(new[] { (Other, "Fulano : oi") }, _spoke);
        }

        [Test]
        public void OwnMessage_WithTheOwnName_IsOwnTalk_WithABalloonOnSelf()
        {
            var chat = Chat;

            Own(OwnName + " : oi");

            var line = chat.Only;
            Assert.AreEqual(("OwnTalk", "Talk"), (line.Kind, line.Category));
            StringAssert.Contains("oi", line.Text);
            Assert.AreEqual(1, _spoke.Count);
            Assert.AreEqual(OwnId, _spoke[0].Id);
            StringAssert.Contains("oi", _spoke[0].Text);
        }

        [TestCase("Bem-vindo ao servidor")]
        [TestCase("Onete : oi")] // nome que só começa como o próprio
        public void OwnMessage_WithoutTheOwnName_IsANotice_WithoutBalloon(string text)
        {
            var chat = Chat;

            Own(text);

            var line = chat.Only;
            Assert.AreEqual(("Notice", "Notice", text), (line.Kind, line.Category, line.Text));
            Assert.AreEqual(0, _spoke.Count);
        }

        [TestCase(Other, 1)]
        [TestCase(0u, 0)]
        public void ColorMessage_KeepsTheColor_AndHasABalloonOnlyWithAUnit(uint unit, int balloons)
        {
            var chat = Chat;

            Colored(unit, "texto colorido");

            var line = chat.Only;
            Assert.AreEqual(((uint?)Orange, "texto colorido"), (line.Color, line.Text));
            Assert.AreEqual(balloons, _spoke.Count);
        }

        [Test]
        public void ServiceMessage_IsANotice_WithItsColor()
        {
            var chat = Chat;

            _rig.Client.Deliver(new SERVICE_MESSAGE(Hex(ColorBgr + ChatKit.Chars("serviço") + "00")));

            var line = chat.Only;
            Assert.AreEqual(("Notice", (uint?)Orange, "serviço"), (line.Category, line.Color, line.Text));
        }

        // ---- mensagens de tabela (FR-13, T2.4) ----

        [Test]
        public void TableMessage_IsTheTextOfTheTable()
        {
            var chat = Chat;

            _rig.Client.Deliver(new TABLE_MESSAGE(Hex(Le16(52))));

            var line = chat.Only;
            Assert.AreEqual(("Notice", "Notice", "m52"), (line.Kind, line.Category, line.Text));
        }

        [Test]
        public void TableMessage_FillsTheNumberAndTheText()
        {
            var chat = Chat;

            _rig.Client.Deliver(new TABLE_MESSAGE_VALUE(Hex(Le16(OwnChatKit.ValueMessage) + Le(7))));
            Assert.AreEqual("valor 7", chat.Only.Text);
            chat.Log.ClearLines();
            _rig.Client.Deliver(new TABLE_MESSAGE_TEXT(Hex(Le16(OwnChatKit.TextMessage) + ChatKit.Chars("ação") + "0000")));
            Assert.AreEqual("texto ação", chat.Only.Text);
        }

        [Test]
        public void TableMessage_ColorVariants_KeepTheColor()
        {
            var chat = Chat;

            _rig.Client.Deliver(new TABLE_MESSAGE_COLOR(Hex(Le16(52) + ColorBgr)));
            Assert.AreEqual(((uint?)Orange, "m52"), (chat.Only.Color, chat.Only.Text));
            chat.Log.ClearLines();
            _rig.Client.Deliver(new TABLE_MESSAGE_TEXT_COLOR(Hex(Le16(OwnChatKit.TextMessage) + ColorBgr + ChatKit.Chars("x") + "0000")));
            Assert.AreEqual(((uint?)Orange, "texto x"), (chat.Only.Color, chat.Only.Text));
        }

        [Test]
        public void TableMessage_OfASkill_WithoutTheCatalog_IsTheText_InItsColor()
        {
            var chat = Chat;

            _rig.Client.Deliver(new TABLE_MESSAGE_SKILL(Hex(Le16(5) + Le(52))));

            Assert.AreEqual(((uint?)0xCDCDFF, "m52"), (chat.Only.Color, chat.Only.Text));
        }

        [Test]
        public void TableMessage_IdOutOfTheTable_ShowsTheNumber()
        {
            var chat = Chat;

            _rig.Client.Deliver(new TABLE_MESSAGE(Hex(Le16(60000))));

            Assert.AreEqual("[msg 60000]", chat.Only.Text);
        }

        // ---- ciclo de vida (FR-1 pelo plano §4.2, T2.4) ----

        [Test]
        public void Lines_AreKeptAcrossMaps_AndClearedByReset()
        {
            var chat = Chat;
            Hear(Other, "Fulano : oi");

            _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));
            _rig.Session.BeginMap(_rig.Grid);
            _rig.Flow.MapLoaded();
            Assert.AreEqual(1, chat.Lines.Length, "a troca de mapa mantém o histórico");

            ChatKit.Call(chat.Chat, "Reset");

            Assert.AreEqual(0, chat.Lines.Length);
        }

        // ---- sussurro (FR-10, T2.5) ----

        [Test]
        public void Whisper_Received_IsAWhisperLine_AndRaisesWhispered()
        {
            var chat = Chat;
            var raised = new List<(string, string, bool)>();
            ChatKit.OnAny(chat.Chat, "Whispered", a => raised.Add(((string)a[0], new Line(a[1]).Text, (bool)a[2])));

            Whisper("José", "ação");

            var line = chat.Only;
            Assert.AreEqual(("Whisper", "Whisper"), (line.Kind, line.Category));
            StringAssert.Contains("José", line.Text);
            StringAssert.Contains("ação", line.Text);
            CollectionAssert.AreEqual(new[] { ("José", line.Text, true) }, raised);
            Assert.AreEqual(0, _spoke.Count, "sussurro não tem balão");
        }

        [Test]
        public void Whisper_Send_ShowsTheLineOnlyWhenTheServerAccepts()
        {
            var chat = Chat;
            var raised = new List<(string, string, bool)>();
            ChatKit.OnAny(chat.Chat, "Whispered", a => raised.Add(((string)a[0], new Line(a[1]).Text, (bool)a[2])));

            chat.Submit("oi", "Bob");
            AssertOnlySent(ChatKit.Bytes(new WHISPER_SEND("Bob", "oi")));
            Assert.AreEqual(0, chat.Lines.Length);

            Ack(0);

            var line = chat.Only;
            Assert.AreEqual(("Whisper", "Whisper", "( Para Bob ) : oi"), (line.Kind, line.Category, line.Text));
            CollectionAssert.AreEqual(new[] { ("Bob", line.Text, false) }, raised);
        }

        [Test]
        public void Whisper_Refusals_HaveTheirOwnWarnings()
        {
            var chat = Chat;
            var warnings = new List<string>();
            foreach (byte result in new byte[] { 1, 2, 3 }) // offline, ignora você, bloqueia todos
            {
                chat.Log.ClearLines();
                chat.Submit("oi", "Bob");
                Ack(result);
                warnings.Add(chat.Only.Text);
            }

            CollectionAssert.AreEqual(new[] { "m148", "m149", "m150" }, warnings);
        }

        [Test]
        public void Whisper_Refusal_WithTheIdOutOfTheTable_ShowsTheNumber()
        {
            var chat = Chat;
            ChatKit.Call(chat.Chat, "UseTexts", new Func<int, string>(id => null), null);
            chat.Submit("oi", "Bob");

            Ack(1);

            Assert.AreEqual("[msg 148]", chat.Only.Text);
        }

        [Test]
        public void Whisper_AckWithoutAPendingSend_IsIgnored()
        {
            var chat = Chat;
            chat.Submit("oi", "Bob");
            ChatKit.Call(chat.Chat, "Reset");

            Ack(0);

            Assert.AreEqual(0, chat.Lines.Length);
            CollectionAssert.IsEmpty(RecentTargets(), "o Reset também esquece os destinatários");
        }

        [Test]
        public void Whisper_Acks_FollowTheOrderOfTheSends()
        {
            var chat = Chat;
            chat.Submit("um", "Ana");
            chat.Submit("dois", "Bob");

            Ack(0);
            Ack(0);

            CollectionAssert.AreEqual(new[] { "( Para Ana ) : um", "( Para Bob ) : dois" }, chat.Lines.Select(l => l.Text).ToArray());
        }

        [Test]
        public void Whisper_OlderThan5Seconds_IsDroppedFromTheQueue()
        {
            var chat = Chat;
            chat.Submit("sem resposta", "Autotrade");
            _rig.Local.AdvanceMs(6000);
            chat.Submit("oi", "Bob");

            Ack(0);

            Assert.AreEqual("( Para Bob ) : oi", chat.Only.Text);
        }

        [TestCase("#canal")]
        [TestCase("NPC:Loja")]
        public void Whisper_ToChannelsAndNpcs_DoesNotEnterTheQueue(string target)
        {
            var chat = Chat;
            chat.Submit("x", target);
            AssertOnlySent(ChatKit.Bytes(new WHISPER_SEND(target, "x")));
            chat.Submit("oi", "Bob");

            Ack(0);

            Assert.AreEqual("( Para Bob ) : oi", chat.Only.Text);
            CollectionAssert.DoesNotContain(RecentTargets(), target);
        }

        [Test]
        public void RecentTargets_KeepsTheLast10()
        {
            for (int i = 1; i <= 11; i++)
            {
                Chat.Submit("oi", "Nome" + i);
                Ack(0);
            }
            Chat.Submit("de novo", "Nome11");
            Ack(0);

            var targets = RecentTargets();
            CollectionAssert.AreEquivalent(Enumerable.Range(2, 10).Select(i => "Nome" + i).ToArray(), targets);
        }

        string[] RecentTargets() => ((IEnumerable)ChatKit.Get(Chat.Chat, "RecentTargets")).Cast<string>().ToArray();

        [Test]
        public void SentLines_KeepsTheLast50_AndResetForgetsThem()
        {
            for (int i = 1; i <= 51; i++) Chat.Submit("fala" + i, null);

            var lines = ((IEnumerable)ChatKit.Get(Chat.Chat, "SentLines")).Cast<string>().ToArray();
            CollectionAssert.AreEqual(Enumerable.Range(2, 50).Select(i => "fala" + i).ToArray(), lines, "FR-3");

            ChatKit.Call(Chat.Chat, "Reset");
            CollectionAssert.IsEmpty((IEnumerable)ChatKit.Get(Chat.Chat, "SentLines"));
        }

        // ---- anúncio (FR-14, T4.11) ----

        [TestCase(0x009A)]
        [TestCase(0x01C3)]
        public void Broadcast_IsANotice_AndIsAnnouncedWithItsColor(int packet)
        {
            var chat = Chat;
            var announced = new List<(string, uint)>();
            ChatKit.On(chat.Chat, "Announced", new Action<string, uint>((text, color) => announced.Add((text, color))));
            uint color = Orange;

            if (packet == 0x01C3)
                _rig.Client.Deliver(new BROADCAST_COLOR(Hex(ColorRgb + "9001" + "0C00" + "0000" + "0000" + ChatKit.Chars("teste") + "00")));
            else
            {
                var broadcast = new BROADCAST(Hex(ChatKit.Chars("teste") + "00"));
                color = broadcast.Color;
                _rig.Client.Deliver(broadcast);
            }

            var line = chat.Only;
            Assert.AreEqual(("Notice", (uint?)color, "teste"), (line.Category, line.Color, line.Text));
            CollectionAssert.AreEqual(new[] { ("teste", color) }, announced);
        }
    }
}
