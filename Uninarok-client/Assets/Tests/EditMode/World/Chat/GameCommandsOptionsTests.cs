using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-14 (plano §4.7, §6): os comandos de opção escrevem em session.Options e devolvem o aviso. Escritos antes
    // do código (T2.1); T2.5 troca os corpos pelos reais e retira o Ignore.
    public sealed class GameCommandsOptionsTests
    {
        [Test, Ignore("pending T2.5")]
        public void Effect_AlternaEfeitosEAvisa()
        {
            // "Efeitos de skill ligados/desligados"
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void Quake_AlternaTremorEAvisa()
        {
            // "Tremor de tela ligado/desligado"
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void Miss_AlternaMissEAvisa()
        {
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void MonsterHp_AlternaBarraEAvisa()
        {
            // "Barra de HP dos monstros ligada/desligada"
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void NcENoctrl_AlternamNoCtrl()
        {
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void NsENoshift_AlternamNoShiftEAvisa()
        {
            // "Curar monstros sem Shift ligado/desligado"
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void Bgm_LigaEDesligaOCanalMusica()
        {
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void Bv_AjustaVolumeDaMusicaDe0A127()
        {
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void Bv_128ERecusado()
        {
            // O volume não muda e o aviso explica a faixa.
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void SoundEV_AgemSoNoCanalEfeitos()
        {
            // /sound liga/desliga e /v 0-127 ajusta; o canal Música não muda.
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void V_128ERecusado()
        {
            Assert.Fail("pending T2.5");
        }

        [Test, Ignore("pending T2.5")]
        public void Comandos_FuncionamEmBuildDeRelease()
        {
            // Sem #if de dev: o comando vale fora do editor.
            Assert.Fail("pending T2.5");
        }
    }
}
