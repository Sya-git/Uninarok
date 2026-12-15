using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.Audio.Testing;
using Uninarok.World.Chat;
using Uninarok.World.UI;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0022 FR-12, FR-17 a FR-19 (plano §4.4, §6): o registro de comandos e os comandos de jogo, com a conexão simulada.
    // Os nomes registrados incluem a barra, como no DevCommandLine. Escritos antes do código (T2.1). Sem uma fonte de comandos
    // de dev (IChatCommandSource), o caso do release, nenhum comando desconhecido é atendido nem enviado.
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

        [Test]
        public void Where_ShowsMapAndCell_WithoutSending()
        {
            Run("/where");

            var text = Chat.Only.Text;
            StringAssert.Contains("prontera", text);
            StringAssert.Contains("150", text);
            StringAssert.Contains("200", text);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [TestCase("/who")]
        [TestCase("/w")]
        public void Who_AsksTheServer_AndShowsTheCount(string line)
        {
            Run(line);
            AssertOnlySent(ChatKit.Bytes(new USER_COUNT_REQUEST()));

            Chat.Log.ClearLines();
            _rig.Client.Deliver(new USER_COUNT(Hex(Le(1234))));

            StringAssert.Contains("1234", Chat.Only.Text);
        }

        [TestCase("/help")]
        [TestCase("/h")]
        public void Help_ListsTheCommands(string line)
        {
            Run(line);

            string shown = string.Join("\n", Chat.Lines.Select(l => l.Text));
            StringAssert.Contains("/where", shown);
            StringAssert.Contains("/who", shown);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [TestCase("/xyz")]
        [TestCase("/xyz com argumentos")]
        [TestCase("/stand")] // FR-17: não existe
        public void UnknownCommand_Warns_AndSendsNothing(string line)
        {
            Run(line);

            StringAssert.Contains(line.Split(' ')[0], Chat.Only.Text);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // ---- fonte de dev (FR-31, T3.7) ----

        sealed class FakeSource : IChatCommandSource
        {
            public readonly List<string> Lines = new List<string>();
            public event Action<string> Replied;

            public bool TryRun(string line, out string reply)
            {
                Lines.Add(line);
                bool known = line.StartsWith("/dev", StringComparison.Ordinal);
                reply = known ? "feito" : null;
                return known;
            }

            public void Reply(string message) => Replied?.Invoke(message);
        }

        [Test]
        public void UnknownCommand_GoesToTheSource_WithTheWholeLine_AndShowsItsReplies()
        {
            var source = new FakeSource();
            var chat = Chat;
            ((OwnChat)chat.Chat).UseCommandSources(() => new IChatCommandSource[] { source });

            Run("/dev um dois");
            Assert.AreEqual("feito", chat.Only.Text);

            chat.Log.ClearLines();
            Run("/dev");
            chat.Log.ClearLines();
            source.Reply("depois");
            Assert.AreEqual("depois", chat.Only.Text, "uma assinatura só, mesmo após dois comandos");
            CollectionAssert.AreEqual(new[] { "/dev um dois", "/dev" }, source.Lines);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [Test]
        public void GameCommand_NeverReachesTheSource_AndWhatTheSourceRefusesIsUnknown()
        {
            var source = new FakeSource();
            var chat = Chat;
            ((OwnChat)chat.Chat).UseCommandSources(() => new IChatCommandSource[] { source });

            Run("/where");
            Assert.AreEqual(0, source.Lines.Count);

            chat.Log.ClearLines();
            Run("/xyz");
            StringAssert.Contains("/xyz", chat.Only.Text);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // ---- ações (FR-17, T2.8) ----

        [Test]
        public void Sit_AsksToSit()
        {
            Run("/sit");

            AssertOnlySent(ChatKit.Bytes(new REQUEST_ACT(0, REQUEST_ACT.Sit)));
        }

        // O personagem começa virado para o sul, com a cabeça reta.
        [TestCase("/doridori", (ushort)HeadDirection.Left, UninarokDirection.South)]
        [TestCase("/bangbang", (ushort)HeadDirection.Straight, UninarokDirection.SouthWest)]
        [TestCase("/bingbing", (ushort)HeadDirection.Straight, UninarokDirection.SouthEast)]
        public void TurnCommands_SendTheNewDirection(string line, ushort head, UninarokDirection body)
        {
            Run(line);

            AssertOnlySent(ChatKit.Bytes(new CHANGE_DIRECTION(head, body)));
        }

        [Test]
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

        // ---- emotes (FR-21, T5.5) ----

        // A lista que o ChatBinder entrega a partir do ChatEmotes (OwnChat.UseEmotes): tipo, comando e apelidos.
        void UseEmotes(OwnChatKit chat = null)
        {
            var emotes = new (int Type, string Command, string[] Aliases)[]
            {
                (0, "/!", new string[0]),
                (2, "/ho", new[] { "/delight" }),
                (58, "/dice", new[] { "/e19" }),
            };
            ChatKit.Call((chat ?? Chat).Chat, "UseEmotes", new object[] { emotes });
        }

        [TestCase("/!", (byte)0)]
        [TestCase("/ho", (byte)2)]
        [TestCase("/delight", (byte)2)]
        [TestCase("/dice", (byte)58)] // o primeiro dado: o servidor sorteia
        [TestCase("/e19", (byte)58)]
        public void EmoteCommand_AndItsAliases_SendTheType(string line, byte type)
        {
            UseEmotes();

            Run(line);

            AssertOnlySent(ChatKit.Bytes(new EMOTION_REQUEST(type)));
            Assert.IsEmpty(Chat.Lines, "nada no chat até o servidor responder");
        }

        [Test]
        public void EmoteCommands_GivenAgain_SendOnce_AndTheUnknownStaysUnknown()
        {
            UseEmotes();
            UseEmotes(); // a sessão nova ou o ChatBinder refeito entregam a lista de novo

            Run("/ho");
            AssertOnlySent(ChatKit.Bytes(new EMOTION_REQUEST(2)));

            _rig.Client.ClearRecords();
            Run("/e2");
            StringAssert.Contains("/e2", Chat.Only.Text);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // H4: a recusa do servidor (habilidade básica ou intervalo) é a da skill 1 com BType 1: mensagem 160.
        [Test]
        public void Emote_RefusedByTheServer_ShowsMessage160()
        {
            // A recusa chega pelo SkillTimeline, que só o rig com os dados de skill configura.
            using var rig = new SkillRig(null, Bash);
            var chat = new OwnChatKit(rig.Session);
            UseEmotes(chat);
            chat.Submit("/dice");

            rig.Rig.Client.Deliver(new SKILL_REFUSED(Hex("0100" + Le(1u) + Le(0u) + "00" + "00")));

            Assert.AreEqual("m160", chat.Only.Text);
        }

        // ---- liga e desliga (FR-19, T7.3 e T7.4) ----

        // O estado é lido de OwnChat.Options; os nomes seguem as chaves do plano §4.9 (nm é PublicTalk).
        object Option(string name) => ChatKit.Get(ChatKit.Get(Chat.Chat, "Options"), name);

        bool Flag(string name) => (bool)Option(name);

        int Volume(string name) => Convert.ToInt32(Option(name));

        [TestCase("/noctrl", "NoCtrl", false)]
        [TestCase("/nc", "NoCtrl", false)]
        [TestCase("/bgm", "Bgm", true)]
        [TestCase("/sound", "Sound", true)]
        [TestCase("/effect", "Effect", true)]
        [TestCase("/miss", "Miss", true)]
        [TestCase("/skillfail", "SkillFail", true)]
        [TestCase("/nm", "PublicTalk", true)]
        public void Toggle_Flips_AndAnswersTheNewState(string line, string option, bool initial)
        {
            Assert.AreEqual(initial, Flag(option), "o estado inicial");

            Run(line);
            Assert.AreEqual(!initial, Flag(option));
            string first = Chat.Only.Text;
            Assert.IsNotEmpty(first);

            Chat.Log.ClearLines();
            Run(line);
            Assert.AreEqual(initial, Flag(option));
            Assert.AreNotEqual(first, Chat.Only.Text, "a resposta diz o novo estado");
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        [TestCase("/bv", "BgmVolume")]
        [TestCase("/v", "SfxVolume")]
        public void Volume_From0To127_IsKept_AndOutOfThatAnswersTheUsage(string command, string option)
        {
            foreach (int volume in new[] { 0, 127, 64 })
            {
                Chat.Log.ClearLines();
                Run($"{command} {volume}");
                Assert.AreEqual(volume, Volume(option));
                Assert.IsNotEmpty(Chat.Only.Text);
            }

            foreach (string argument in new[] { "", " -1", " 128", " alto" })
            {
                Chat.Log.ClearLines();
                Run(command + argument);
                Assert.AreEqual(64, Volume(option), $"'{argument}' não muda o volume");
                StringAssert.Contains(command, Chat.Only.Text, "o uso");
            }

            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        static readonly string[] PreferenceKeys =
        {
            "Uninarok.chat.noctrl", "Uninarok.chat.bgm", "Uninarok.chat.sound", "Uninarok.chat.effect", "Uninarok.chat.miss",
            "Uninarok.chat.skillfail", "Uninarok.chat.nm", "Uninarok.chat.bgmVolume", "Uninarok.chat.sfxVolume",
        };

        static void UsePlayerPrefs(object chat)
        {
            var type = typeof(UiWorldBinder).Assembly.GetType("Uninarok.World.UI.Chat.PlayerPrefsChatPrefs");
            ChatKit.Call(chat, "UsePrefs", Activator.CreateInstance(type, true));
        }

        [Test]
        public void Toggles_AndVolumes_AreRememberedOnThisComputer()
        {
            // O que o responsável tiver guardado volta no fim; cada chave guarda um tipo só.
            var saved = PreferenceKeys.Where(PlayerPrefs.HasKey).ToDictionary(k => k,
                k => (Int: PlayerPrefs.GetInt(k, int.MinValue), Float: PlayerPrefs.GetFloat(k, float.NaN), Text: PlayerPrefs.GetString(k)));
            foreach (string key in PreferenceKeys) PlayerPrefs.DeleteKey(key);
            try
            {
                UsePlayerPrefs(Chat.Chat);
                foreach (string line in new[] { "/noctrl", "/bgm", "/sound", "/effect", "/miss", "/skillfail", "/nm", "/bv 10", "/v 20" })
                    Run(line);
                foreach (string key in PreferenceKeys) Assert.IsTrue(PlayerPrefs.HasKey(key), key);

                using var reopened = new Rig().ToInGame(OwnCharacterTests.Character());
                var chat = new OwnChatKit(reopened.Session).Chat;
                UsePlayerPrefs(chat);
                var options = ChatKit.Get(chat, "Options");

                Assert.IsTrue((bool)ChatKit.Get(options, "NoCtrl"));
                foreach (string name in new[] { "Bgm", "Sound", "Effect", "Miss", "SkillFail", "PublicTalk" })
                    Assert.IsFalse((bool)ChatKit.Get(options, name), name);
                Assert.AreEqual(10, Convert.ToInt32(ChatKit.Get(options, "BgmVolume")));
                Assert.AreEqual(20, Convert.ToInt32(ChatKit.Get(options, "SfxVolume")));
            }
            finally
            {
                foreach (string key in PreferenceKeys)
                {
                    PlayerPrefs.DeleteKey(key);
                    if (!saved.TryGetValue(key, out var value)) continue;
                    if (value.Text.Length > 0) PlayerPrefs.SetString(key, value.Text);
                    else if (value.Int != int.MinValue) PlayerPrefs.SetInt(key, value.Int);
                    else PlayerPrefs.SetFloat(key, value.Float);
                }

                PlayerPrefs.Save();
            }
        }

        [Test]
        public void Nm_HidesThePublicSpeechLines_AndKeepsTheBalloons()
        {
            var spoke = new List<string>();
            var chat = Chat;
            ChatKit.On(chat.Chat, "Spoke", new Action<uint, string>((_, text) => spoke.Add(text)));

            void Speak()
            {
                chat.Log.ClearLines();
                _rig.Client.Deliver(new UNIT_MESSAGE(Hex(Le(2000u) + ChatKit.Chars("Outro : oi") + "00")));
                _rig.Client.Deliver(new OWN_MESSAGE(Hex(ChatKit.Chars("One : olá") + "00")));
            }

            Run("/nm");
            Speak();
            Assert.IsEmpty(chat.Lines, "sem Talk nem OwnTalk");
            CollectionAssert.AreEqual(new[] { "Outro : oi", "One : olá" }, spoke, "os balões continuam");

            Run("/nm");
            Speak();
            CollectionAssert.AreEqual(new[] { "Talk", "OwnTalk" }, chat.Lines.Select(l => l.Kind).ToArray());
        }

        [Test]
        public void Skillfail_HidesTheFailureLine_AndTheLabelOverTheCharacter()
        {
            using var rig = new SkillRig(null, Bash);
            var chat = new OwnChatKit(rig.Session);
            void Refuse() => rig.Rig.Client.Deliver(new SKILL_REFUSED(Hex(Le16(Bash.Id) + Le(0u) + Le(0u) + "00" + "01")));
            chat.Submit("/skillfail");
            chat.Log.ClearLines();

            Refuse();

            Assert.IsEmpty(chat.Lines);
            Assert.AreEqual(0, rig.Session.SkillTimeline.Labels.Length);

            chat.Submit("/skillfail");
            chat.Log.ClearLines();
            Refuse();

            Assert.AreEqual("SkillFail", chat.Only.Category);
            Assert.AreEqual(1, rig.Session.SkillTimeline.Labels.Length);
        }

        [Test]
        public void EffectAndMiss_ReachTheTimelines_AlsoTheOnesMadeAfter()
        {
            using var rig = new SkillRig(null, Bash);
            var chat = new OwnChatKit(rig.Session);
            var combat = ScriptableObject.CreateInstance<CombatSettings>();
            try
            {
                chat.Submit("/effect");
                chat.Submit("/miss");
                rig.Session.UseSkills(rig.Settings, rig.Db, new FakeSoundCentre());
                rig.Session.UseCombat(combat);

                Assert.IsFalse((bool)ChatKit.Get(rig.Session.SkillTimeline.Moments, "EffectsEnabled"));
                Assert.IsFalse((bool)ChatKit.Get(rig.Session.Timeline, "ShowMiss"));

                chat.Submit("/effect");
                chat.Submit("/miss");

                Assert.IsTrue((bool)ChatKit.Get(rig.Session.SkillTimeline.Moments, "EffectsEnabled"));
                Assert.IsTrue((bool)ChatKit.Get(rig.Session.Timeline, "ShowMiss"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(combat);
            }
        }

        [Test]
        public void Toggles_AreRegisteredGameCommands()
        {
            var names = All(ChatKit.Get(Chat.Chat, "Commands")).Select(c => c.Name).ToArray();

            CollectionAssert.IsSubsetOf(new[] { "/noctrl", "/bgm", "/sound", "/effect", "/miss", "/skillfail", "/nm", "/bv", "/v" }, names);
        }

        // ---- lista de jogo (T2.8 é o último grupo desta fase) ----

        [Test]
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
