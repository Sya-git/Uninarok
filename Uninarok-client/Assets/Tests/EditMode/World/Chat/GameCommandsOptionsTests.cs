using System.Linq;
using NUnit.Framework;
using Uninarok.Audio;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-14 (plano §4.7, §6): os comandos de opção escrevem em session.Options e devolvem o aviso. Valem em toda
    // build: a sessão do teste não tem nenhuma fonte de comandos de dev.
    public sealed class GameCommandsOptionsTests
    {
        Rig _rig;
        OwnChatKit _chat;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            _chat = new OwnChatKit(_rig.Session);
        }

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
        }

        GameOptions Options => _rig.Session.Options;

        string Run(string line)
        {
            _chat.Log.ClearLines();
            _chat.Submit(line);
            Assert.AreEqual(0, _rig.Client.Sent.Count, "nada vai ao servidor");
            return _chat.Only.Text;
        }

        // Liga e desliga duas vezes: cada resposta traz o novo estado, e o estado inicial volta no fim.
        void AssertToggle(string command, GameOption option, bool initial, string whenFlipped, string whenBack)
        {
            Assert.AreEqual(initial, Options.Get(option), "o estado inicial");
            Assert.AreEqual(whenFlipped, Run(command));
            Assert.AreEqual(!initial, Options.Get(option));
            Assert.AreEqual(whenBack, Run(command));
            Assert.AreEqual(initial, Options.Get(option));
        }

        [Test]
        public void Effect_AlternaEfeitosEAvisa() =>
            AssertToggle("/effect", GameOption.Effects, true, "Efeitos de skill desligados", "Efeitos de skill ligados");

        [Test]
        public void Quake_AlternaTremorEAvisa() =>
            AssertToggle("/quake", GameOption.Shake, true, "Tremor de tela desligado", "Tremor de tela ligado");

        [Test]
        public void Miss_AlternaMissEAvisa() =>
            AssertToggle("/miss", GameOption.Miss, true, "Texto de erro desligado", "Texto de erro ligado");

        [Test]
        public void MonsterHp_AlternaBarraEAvisa() =>
            AssertToggle("/monsterhp", GameOption.MonsterHp, true, "Barra de HP dos monstros desligada", "Barra de HP dos monstros ligada");

        [TestCase("/nc")]
        [TestCase("/noctrl")]
        public void NcENoctrl_AlternamNoCtrl(string command) =>
            AssertToggle(command, GameOption.NoCtrl, false, "Ataque contínuo ligado", "Ataque contínuo desligado");

        [TestCase("/ns")]
        [TestCase("/noshift")]
        public void NsENoshift_AlternamNoShiftEAvisa(string command) =>
            AssertToggle(command, GameOption.NoShift, false, "Curar monstros sem Shift ligado", "Curar monstros sem Shift desligado");

        [Test]
        public void Bgm_LigaEDesligaOCanalMusica()
        {
            Assert.IsTrue(Options.IsOn(SoundChannel.Music));
            Assert.AreEqual("Música desligada", Run("/bgm"));
            Assert.IsFalse(Options.IsOn(SoundChannel.Music));
            Assert.IsTrue(Options.IsOn(SoundChannel.Effects), "os outros canais não mudam");
            Assert.AreEqual("Música ligada", Run("/bgm"));
            Assert.IsTrue(Options.IsOn(SoundChannel.Music));
        }

        [Test]
        public void Bv_AjustaVolumeDaMusicaDe0A127()
        {
            foreach (int volume in new[] { 0, 127, 64 })
            {
                Assert.AreEqual("Volume da música: " + volume, Run("/bv " + volume));
                Assert.AreEqual(volume, Options.Volume(SoundChannel.Music));
            }
            Assert.AreEqual(127, Options.Volume(SoundChannel.Effects), "o volume dos efeitos não muda");
        }

        [TestCase("/bv", SoundChannel.Music)]
        [TestCase("/v", SoundChannel.Effects)]
        public void Volume_ForaDaFaixaOuSemNumero_ERecusado(string command, SoundChannel channel)
        {
            Run(command + " 64");
            foreach (string argument in new[] { "", " -1", " 128", " alto" })
            {
                string reply = Run(command + argument);
                Assert.AreEqual(64, Options.Volume(channel), $"'{argument}' não muda o volume");
                StringAssert.Contains("0-127", reply, "o aviso explica a faixa");
                StringAssert.Contains(command, reply);
            }
        }

        [Test]
        public void Bv_128ERecusado()
        {
            Run("/bv 64");
            string reply = Run("/bv 128");

            Assert.AreEqual(64, Options.Volume(SoundChannel.Music), "o volume não muda");
            Assert.AreEqual("Uso: /bv <0-127>", reply);
        }

        [Test]
        public void SoundEV_AgemSoNoCanalEfeitos()
        {
            Assert.AreEqual("Sons desligados", Run("/sound"));
            Assert.IsFalse(Options.IsOn(SoundChannel.Effects));
            Assert.AreEqual("Sons ligados", Run("/sound"));
            Assert.IsTrue(Options.IsOn(SoundChannel.Effects));

            Assert.AreEqual("Volume dos sons: 30", Run("/v 30"));

            Assert.AreEqual(30, Options.Volume(SoundChannel.Effects));
            foreach (var channel in new[] { SoundChannel.General, SoundChannel.Music, SoundChannel.Ambient, SoundChannel.Units, SoundChannel.Interface })
            {
                Assert.IsTrue(Options.IsOn(channel), channel + " segue ligado");
                Assert.AreEqual(127, Options.Volume(channel), channel + " mantém o volume");
            }
        }

        [Test]
        public void V_128ERecusado()
        {
            Run("/v 64");
            string reply = Run("/v 128");

            Assert.AreEqual(64, Options.Volume(SoundChannel.Effects), "o volume não muda");
            Assert.AreEqual("Uso: /v <0-127>", reply);
        }

        [Test]
        public void Comandos_FuncionamEmBuildDeRelease()
        {
            // Sem #if de dev: os comandos vêm do registro do jogo, sem nenhuma fonte de comandos de dev na sessão.
            var names = _rig.Session.Chat.Commands.All.Select(c => c.Name).ToArray();
            CollectionAssert.IsSubsetOf(new[]
            {
                "/effect", "/quake", "/miss", "/monsterhp", "/noctrl", "/noshift", "/bgm", "/bv", "/sound", "/v",
            }, names);

            _chat.Submit("/effect");
            Assert.IsFalse(Options.Get(GameOption.Effects));
        }

        [Test]
        public void Opcoes_AlcancamAsRegrasDoMundo()
        {
            // O Changed do GameOptions reaplica as regras da sessão (NoCtrl no OwnCombat).
            Run("/nc");
            Assert.IsTrue(_rig.Session.Combat.NoCtrl);
            Run("/nc");
            Assert.IsFalse(_rig.Session.Combat.NoCtrl);
        }
    }
}
