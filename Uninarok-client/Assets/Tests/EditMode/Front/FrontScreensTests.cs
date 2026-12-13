using NUnit.Framework;
using Uninarok.Networking.Flow;

namespace Uninarok.Front.Tests
{
    // SPEC-0023 FR-1, FR-18; PLAN-0023 2 e 4.8: a tela visível é função pura do estado do fluxo.
    public class FrontScreensTests
    {
        [Ignore("pending T3.3")]
        [TestCase(FlowState.Idle, FrontScreen.Login)]
        [TestCase(FlowState.LoggingIn, FrontScreen.Login)]
        [TestCase(FlowState.Failed, FrontScreen.Login)]
        [TestCase(FlowState.Disconnected, FrontScreen.Login)]
        [TestCase(FlowState.ServerSelection, FrontScreen.ServerList)]
        [TestCase(FlowState.ConnectingToChar, FrontScreen.ServerList)]
        [TestCase(FlowState.CharSelection, FrontScreen.Characters)]
        [TestCase(FlowState.CreatingCharacter, FrontScreen.Characters)]
        [TestCase(FlowState.SelectingCharacter, FrontScreen.Characters)]
        [TestCase(FlowState.ConnectingToMap, FrontScreen.Loading)]
        [TestCase(FlowState.LoadingMap, FrontScreen.Loading)]
        [TestCase(FlowState.InGame, FrontScreen.Loading)]
        public void For_MapNotReady_FollowsFlowState(FlowState state, FrontScreen expected)
        {
            Assert.AreEqual(expected, FrontScreens.For(state, false));
        }

        [Ignore("pending T3.3")]
        [TestCase(FlowState.InGame, FrontScreen.None)]
        [TestCase(FlowState.Idle, FrontScreen.Login)]
        [TestCase(FlowState.Disconnected, FrontScreen.Login)]
        [TestCase(FlowState.CharSelection, FrontScreen.Characters)]
        [TestCase(FlowState.LoadingMap, FrontScreen.Loading)]
        public void For_MapReady_HidesScreensOnlyInGame(FlowState state, FrontScreen expected)
        {
            Assert.AreEqual(expected, FrontScreens.For(state, true));
        }
    }
}
