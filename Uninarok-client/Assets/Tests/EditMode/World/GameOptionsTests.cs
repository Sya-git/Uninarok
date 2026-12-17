using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-8 a FR-10, FR-12, FR-13 (plano §4.3, §6): as opções de jogo e de áudio. Escritos antes do código (T2.1);
    // T2.3 troca os corpos pelos reais e retira o Ignore.
    public sealed class GameOptionsTests
    {
        [Test, Ignore("pending T2.3")]
        public void Padroes_EfeitosTremorMissEHpLigados_RestoDesligado()
        {
            // FR-8 e FR-9/FR-10: Effects, Shake, Miss e MonsterHp ligados; NoCtrl, NoShift, ConfineMouse e FarZoom desligados.
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void Padroes_AudioComCanaisLigadosEVolume127()
        {
            // Todos os canais ligados e volume 127; MuteUnfocused desligado.
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void Toggle_InverteEDevolveONovoEstado()
        {
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void Set_AvisaChangedSoQuandoMuda()
        {
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void Volume_PrendeNaFaixaDe0A127()
        {
            // SetVolume(-5) vale 0; SetVolume(300) vale 127.
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void Persistencia_SetGravaNasPrefsNaHora()
        {
            // Prefs falsa recebe o valor a cada Set/SetOn/SetVolume.
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void Load_LeValoresGravadosEPrendeAFaixa()
        {
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void Load_ValorIlegivelVoltaAoPadrao()
        {
            // Prefs falsa devolve valor fora do esperado; a opção volta ao padrão.
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void Migracao_ChavesAntigasDoChatViramAsNovas()
        {
            // Uninarok.chat.noctrl, effect, miss, bgm, sound, bgmVolume e sfxVolume viram NoCtrl, Effects, Miss, Música ligada, Efeitos ligado e os dois volumes.
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void Migracao_ChaveNovaPresenteTemPrioridade()
        {
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void ResetGame_VoltaAoPadraoSoDoJogo()
        {
            // Não toca no áudio.
            Assert.Fail("pending T2.3");
        }

        [Test, Ignore("pending T2.3")]
        public void ResetAudio_VoltaCanaisVolumeEMuteUnfocusedAoPadrao()
        {
            // Não toca nas opções de jogo.
            Assert.Fail("pending T2.3");
        }
    }
}
