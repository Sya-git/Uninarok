using NUnit.Framework;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-3, FR-4, FR-5 (plan 4.2, 6): fluxo de saída do jogo, voltar à seleção, recusa e saída.
    // Os corpos só trazem dados literais (os métodos de NetworkFlow ainda não existem); T1.5 os substitui por testes reais.
    public class NetworkFlowLeaveTests
    {
        private const string Pending = "pending T1.5";

        [Test, Ignore(Pending)]
        public void RequestCharacterSelect_OutsideInGame_IsRejectedAndNothingIsSent()
        {
            // esperado: false, nada enviado, aviso no log (plan 4.2)
            Assert.Fail(Pending);
        }

        [Test, Ignore(Pending)]
        public void RequestQuit_OutsideInGame_IsRejectedAndNothingIsSent()
        {
            Assert.Fail(Pending);
        }

        [Test, Ignore(Pending)]
        public void RestartAckTypeOne_InGame_ReconnectsToCharServerAndReachesCharSelectionReturning()
        {
            // 0x00B3 tipo 1: Disconnect, ConnectingToChar com ReturningToCharacters, Connect no CharacterServer,
            // lista de personagens chega a CharSelection e ReturningToCharacters volta a falso
            Assert.Fail(Pending);
        }

        [Test, Ignore(Pending)]
        public void DisconnectAckResultOne_InGame_RaisesLeaveRefusedAndStaysInGame()
        {
            // 0x018B resultado 1: recusa (FR-5), o estado segue InGame
            Assert.Fail(Pending);
        }

        [Test, Ignore(Pending)]
        public void DisconnectAckResultZero_InGame_RaisesQuitAcceptedAfterDisconnect()
        {
            // 0x018B resultado 0: Disconnect e depois QuitAccepted (FR-4)
            Assert.Fail(Pending);
        }

        [Test, Ignore(Pending)]
        public void MapCloseFromServer_AfterOurDisconnect_IsDiscarded()
        {
            // fechamento do mapa vindo do servidor depois do nosso Disconnect não leva a erro de conexão
            Assert.Fail(Pending);
        }
    }
}
