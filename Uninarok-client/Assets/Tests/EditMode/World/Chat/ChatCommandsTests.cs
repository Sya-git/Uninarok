using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0022 FR-12, FR-17 a FR-19 (plano §4.4, §6): o registro de comandos e os comandos de jogo, com a conexão simulada.
    // Os nomes registrados incluem a barra, como no DevCommandLine. Escritos antes do código (T2.1). A fonte de comandos de
    // dev (IChatCommandSource) fica ausente em todos os casos: nenhum comando desconhecido é atendido nem enviado.
    public sealed class ChatCommandsTests
    {
        Rig _rig;
        OwnChatKit _chat;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            _chat = null; // o NUnit reaproveita a instância: cada teste monta o chat da própria sessão
        }

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
        }

        // Só os testes que passam pelo OwnChat o montam: os de registro (T2.3) vêm antes dele.
        OwnChatKit Chat => _chat ??= new OwnChatKit(_rig.Session);

        void Run(string line) => Chat.Submit(line);

        void AssertOnlySent(byte[] expected)
        {
            Assert.AreEqual(1, _rig.Client.Sent.Count, "envios");
            CollectionAssert.AreEqual(expected, _rig.Client.Sent[0].Bytes);
        }

        (string Name, string Help)[] All(object commands) =>
            ((IEnumerable)ChatKit.Get(commands, "All")).Cast<(string, string)>().ToArray();

        static (bool Found, string Reply) TryRun(object commands, string name, string arguments)
        {
            var args = new object[] { name, arguments, null };
            bool found = (bool)ChatKit.Call(commands, "TryRun", args);
            return (found, (string)args[2]);
        }

        // ---- registro (T2.3) ----

        [Test]
        public void Add_RunsByNameAndByAlias_WithTheArguments()
        {
            var commands = ChatKit.New("ChatCommands");
            var seen = new List<string>();
            Func<string, string> run = arguments => { seen.Add(arguments); return "feito"; };
            ChatKit.Call(commands, "Add", "/eco", "repete", run, new[] { "/e", "/ec" });

            Assert.AreEqual((true, "feito"), TryRun(commands, "/eco", "um dois"));
            Assert.AreEqual((true, "feito"), TryRun(commands, "/e", ""));
            Assert.AreEqual((true, "feito"), TryRun(commands, "/ec", "três"));

            CollectionAssert.AreEqual(new[] { "um dois", "", "três" }, seen);
            CollectionAssert.AreEqual(new[] { ("/eco", "repete") }, All(commands), "o apelido não repete o comando na lista");
        }

        [Test]
        public void TryRun_UnknownName_IsFalseAndHasNoReply()
        {
            var commands = ChatKit.New("ChatCommands");

            Assert.AreEqual((false, (string)null), TryRun(commands, "/xyz", ""));
        }

        // ---- ignorados (FR-12, T2.6) ----

        [Test]
        public void Ex_AndIn_WithAName_SendTheName()
        {
            Run("/ex Fulano de Tal");
            AssertOnlySent(ChatKit.Bytes(new WHISPER_IGNORE("Fulano de Tal", 0)));

            _rig.Client.ClearRecords();
            Run("/in Fulano de Tal");
            AssertOnlySent(ChatKit.Bytes(new WHISPER_IGNORE("Fulano de Tal", 1)));
        }

        [TestCase("/exall", (byte)0)]
        [TestCase("/inall", (byte)1)]
        public void ExAll_AndInAll_SendTheState(string line, byte type)
        {
            Run(line);

            AssertOnlySent(ChatKit.Bytes(new WHISPER_IGNORE_ALL(type)));
        }

        [Test]
        public void Ex_Alone_AsksForTheList_AndShowsTheAnswer()
        {
            Run("/ex");
            AssertOnlySent(ChatKit.Bytes(new WHISPER_IGNORE_LIST_REQUEST()));

            Chat.Log.ClearLines();
            _rig.Client.Deliver(new WHISPER_IGNORE_LIST(Hex(ChatKit.FixedChars("Fulano", 24) + ChatKit.FixedChars("José", 24))));

            string shown = string.Join("\n", Chat.Lines.Select(l => l.Text));
            StringAssert.Contains("Fulano", shown);
            StringAssert.Contains("José", shown);
        }

        [Test]
        public void Ignore_ServerAnswers_AreShown_SuccessAndFailureDiffer()
        {
            var chat = Chat;
            _rig.Client.Deliver(new WHISPER_IGNORE_ACK(Hex("0000")));
            string ok = chat.Only.Text;
            chat.Log.ClearLines();
            _rig.Client.Deliver(new WHISPER_IGNORE_ACK(Hex("0001")));
            Assert.AreNotEqual(ok, chat.Only.Text);
            chat.Log.ClearLines();
            _rig.Client.Deliver(new WHISPER_IGNORE_ALL_ACK(Hex("0000")));
            Assert.IsNotEmpty(chat.Only.Text);
        }

        [Test]
        public void Ignore_AnswerToAName_ShowsTheName_InTheOrderSent()
        {
            Run("/ex Fulano");
            Run("/in Beltrano");

            _rig.Client.Deliver(new WHISPER_IGNORE_ACK(Hex("0000")));
            _rig.Client.Deliver(new WHISPER_IGNORE_ACK(Hex("0101")));

            CollectionAssert.AreEqual(new[] { "Fulano m193", "Beltrano m197" }, Chat.Lines.Select(l => l.Text).ToArray());
        }

        [Test]
        public void Ex_EmptyList_SaysSo()
        {
            var chat = Chat;

            _rig.Client.Deliver(new WHISPER_IGNORE_LIST(Hex("")));

            Assert.AreEqual("m192", chat.Only.Text);
        }

        // ---- informação (FR-18, T2.7) ----

        [Test, Ignore("pending T2.7")]
        public void Where_ShowsMapAndCell_WithoutSending()
        {
            Run("/where");

            var text = Chat.Only.Text;
            StringAssert.Contains("prontera", text);
            StringAssert.Contains("150", text);
            StringAssert.Contains("200", text);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [TestCase("/who", Ignore = "pending T2.7")]
        [TestCase("/w", Ignore = "pending T2.7")]
        public void Who_AsksTheServer_AndShowsTheCount(string line)
        {
            Run(line);
            AssertOnlySent(ChatKit.Bytes(new USER_COUNT_REQUEST()));

            Chat.Log.ClearLines();
            _rig.Client.Deliver(new USER_COUNT(Hex(Le(1234))));

            StringAssert.Contains("1234", Chat.Only.Text);
        }

        [TestCase("/help", Ignore = "pending T2.7")]
        [TestCase("/h", Ignore = "pending T2.7")]
        public void Help_ListsTheCommands(string line)
        {
            Run(line);

            string shown = string.Join("\n", Chat.Lines.Select(l => l.Text));
            StringAssert.Contains("/where", shown);
            StringAssert.Contains("/who", shown);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [TestCase("/xyz", Ignore = "pending T2.7")]
        [TestCase("/xyz com argumentos", Ignore = "pending T2.7")]
        [TestCase("/stand", Ignore = "pending T2.7")] // FR-17: não existe
        public void UnknownCommand_Warns_AndSendsNothing(string line)
        {
            Run(line);

            StringAssert.Contains(line.Split(' ')[0], Chat.Only.Text);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // ---- ações (FR-17, T2.8) ----

        [Test, Ignore("pending T2.8")]
        public void Sit_AsksToSit()
        {
            Run("/sit");

            AssertOnlySent(ChatKit.Bytes(new REQUEST_ACT(0, REQUEST_ACT.Sit)));
        }

        // O personagem começa virado para o sul, com a cabeça reta.
        [TestCase("/doridori", (ushort)HeadDirection.Left, UninarokDirection.South, Ignore = "pending T2.8")]
        [TestCase("/bangbang", (ushort)HeadDirection.Straight, UninarokDirection.SouthWest, Ignore = "pending T2.8")]
        [TestCase("/bingbing", (ushort)HeadDirection.Straight, UninarokDirection.SouthEast, Ignore = "pending T2.8")]
        public void TurnCommands_SendTheNewDirection(string line, ushort head, UninarokDirection body)
        {
            Run(line);

            AssertOnlySent(ChatKit.Bytes(new CHANGE_DIRECTION(head, body)));
        }

        [Test, Ignore("pending T2.8")]
        public void Bingbing_TurnsTheOppositeWayOfBangbang()
        {
            var own = _rig.Session.Own;
            var seen = new List<UninarokDirection>();
            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue((bool)ChatKit.Call(own, "Bingbing"));
                seen.Add(_rig.Get(_rig.Model.OwnId).Facing);
            }

            CollectionAssert.AreEqual(new[]
            {
                UninarokDirection.SouthEast, UninarokDirection.East, UninarokDirection.NorthEast, UninarokDirection.North,
                UninarokDirection.NorthWest, UninarokDirection.West, UninarokDirection.SouthWest, UninarokDirection.South,
            }, seen);
            Assert.AreEqual(HeadDirection.Straight, _rig.Get(_rig.Model.OwnId).Head);
        }

        // ---- lista de jogo (T2.8 é o último grupo desta fase) ----

        [Test, Ignore("pending T2.8")]
        public void GameCommands_AreRegistered_AndThereIsNoStand()
        {
            var names = All(ChatKit.Get(Chat.Chat, "Commands")).Select(c => c.Name).ToArray();

            CollectionAssert.IsSubsetOf(new[]
            {
                "/ex", "/in", "/exall", "/inall", "/sit", "/doridori", "/bangbang", "/bingbing", "/where", "/who", "/help",
            }, names);
            CollectionAssert.DoesNotContain(names, "/stand");
        }
    }
}
