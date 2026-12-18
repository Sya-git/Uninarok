using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-3, FR-4, FR-5 (plan 4.2, 6): fluxo de saída do jogo, voltar à seleção, recusa e saída.
    public class NetworkFlowLeaveTests
    {
        private static readonly Regex Ignored = new Regex("ignored");

        private FakeNetworkClient _client;
        private FakeClock _clock;
        private NetworkFlow _flow;
        private readonly List<FlowState> _states = new List<FlowState>();

        [SetUp]
        public void SetUp()
        {
            _client = new FakeNetworkClient();
            _clock = new FakeClock { NowMs = 100_000 };
            _flow = new NetworkFlow(_client, _clock, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
            _states.Clear();
            _flow.StateChanged += s => _states.Add(s);
        }

        [TearDown]
        public void TearDown() => _flow.Dispose();

        private void ToCharSelection()
        {
            _flow.StartLogin("user", "pass");
            _client.RaiseConnected(ConnectionRole.Login);
            _client.Deliver(TestPackets.AcceptLoginWithOneServer("127.0.0.1", 6121));
            _flow.SelectServer(0);
            _client.RaiseConnected(ConnectionRole.Character);
            _client.Deliver(TestPackets.CharacterData(TestPackets.CharBytes(1, "One", 0)));
            _client.Deliver(TestPackets.PinLoginState(0));
        }

        private void ToInGame()
        {
            ToCharSelection();
            _flow.SelectCharacter(0);
            _client.Deliver(TestPackets.MapAccepted(140593, "prontera", new byte[] { 10, 0, 0, 2 }, 40000));
            _client.RaiseConnected(ConnectionRole.Map);
            _client.Deliver(TestPackets.AuthenticationAccepted());
            _flow.MapLoaded();
            Assert.AreEqual(FlowState.InGame, _flow.State);
            _client.ClearRecords();
            _states.Clear();
        }

        private static RESTART_ACK RestartAck(byte type) => new RESTART_ACK(new[] { type });
        private static DISCONNECT_ACK DisconnectAck(byte result) => new DISCONNECT_ACK(new byte[] { result, 0 });

        [Test]
        public void RequestCharacterSelect_OutsideInGame_IsRejectedAndNothingIsSent()
        {
            ToCharSelection();
            _client.ClearRecords();
            LogAssert.Expect(LogType.Warning, Ignored);

            Assert.IsFalse(_flow.RequestCharacterSelect());
            Assert.AreEqual(0, _client.SentCount(PacketIds.RESTART));
        }

        [Test]
        public void RequestQuit_OutsideInGame_IsRejectedAndNothingIsSent()
        {
            ToCharSelection();
            _client.ClearRecords();
            LogAssert.Expect(LogType.Warning, Ignored);

            Assert.IsFalse(_flow.RequestQuit());
            Assert.AreEqual(0, _client.SentCount(PacketIds.QUIT_GAME));
        }

        [Test]
        public void RequestStandingResurrection_OutsideInGame_IsRejected()
        {
            LogAssert.Expect(LogType.Warning, Ignored);
            Assert.IsFalse(_flow.RequestStandingResurrection());
            Assert.AreEqual(0, _client.SentCount(PacketIds.STANDING_RESURRECTION));
        }

        [Test]
        public void Requests_InGame_SendTheirPackets()
        {
            ToInGame();
            Assert.IsTrue(_flow.RequestCharacterSelect());
            Assert.IsTrue(_flow.RequestQuit());
            Assert.IsTrue(_flow.RequestStandingResurrection());
            Assert.AreEqual(1, _client.SentCount(PacketIds.RESTART));
            Assert.AreEqual(1, _client.SentCount(PacketIds.QUIT_GAME));
            Assert.AreEqual(1, _client.SentCount(PacketIds.STANDING_RESURRECTION));
        }

        [Test]
        public void RestartAckTypeOne_InGame_ReconnectsToCharServerAndReachesCharSelectionReturning()
        {
            ToInGame();

            _client.Deliver(RestartAck(1));

            Assert.AreEqual(FlowState.ConnectingToChar, _flow.State);
            Assert.IsTrue(_flow.ReturningToCharacters);
            Assert.AreEqual("Disconnect", _client.Actions[0]);
            Assert.AreEqual("Connect Character 127.0.0.1:6121", _client.Actions[_client.Actions.Count - 1]);

            _client.RaiseConnected(ConnectionRole.Character);
            _client.Deliver(TestPackets.CharacterData(TestPackets.CharBytes(1, "One", 0)));

            Assert.AreEqual(FlowState.CharSelection, _flow.State);
            Assert.IsFalse(_flow.ReturningToCharacters);
        }

        [Test]
        public void RestartAckTypeOne_Repeated_IsIgnored()
        {
            ToInGame();
            _client.Deliver(RestartAck(1));
            int connects = _client.Connects.Count;

            _client.Deliver(RestartAck(1));      // o manager do mapa já saiu; nada muda

            Assert.AreEqual(connects, _client.Connects.Count);
        }

        [Test]
        public void RestartAckOtherType_InGame_RaisesLeaveRefusedAndStaysInGame()
        {
            ToInGame();
            int refused = 0;
            _flow.LeaveRefused += () => refused++;

            _client.Deliver(RestartAck(0));

            Assert.AreEqual(1, refused);
            Assert.AreEqual(FlowState.InGame, _flow.State);
            Assert.IsFalse(_flow.ReturningToCharacters);
        }

        [Test]
        public void DisconnectAckResultOne_InGame_RaisesLeaveRefusedAndStaysInGame()
        {
            ToInGame();
            int refused = 0;
            int quits = 0;
            _flow.LeaveRefused += () => refused++;
            _flow.QuitAccepted += () => quits++;

            _client.Deliver(DisconnectAck(1));

            Assert.AreEqual(1, refused);
            Assert.AreEqual(0, quits);
            Assert.AreEqual(FlowState.InGame, _flow.State);
            Assert.AreEqual(0, _client.DisconnectCalls, "a recusa não fecha a conexão");
        }

        [Test]
        public void DisconnectAckResultZero_InGame_RaisesQuitAcceptedAfterDisconnect()
        {
            ToInGame();
            int before = _client.DisconnectCalls;
            int disconnectsAtEvent = -1;
            _flow.QuitAccepted += () => disconnectsAtEvent = _client.DisconnectCalls;

            _client.Deliver(DisconnectAck(0));

            Assert.AreEqual(before + 1, disconnectsAtEvent, "o Disconnect vem antes de QuitAccepted");
        }

        [Test]
        public void MapCloseFromServer_AfterOurDisconnect_IsDiscarded()
        {
            ToInGame();
            _client.Deliver(DisconnectAck(0));

            _client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "server closed"), ConnectionRole.Map);

            Assert.AreEqual(FlowState.InGame, _flow.State);
            Assert.IsNull(_flow.Failure);
        }

        [Test]
        public void MapCloseFromServer_AfterReturningToCharacters_IsDiscarded()
        {
            ToInGame();
            _client.Deliver(RestartAck(1));

            _client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "server closed"), ConnectionRole.Map);

            Assert.AreEqual(FlowState.ConnectingToChar, _flow.State);
            Assert.IsNull(_flow.Failure);
        }

        [Test]
        public void ReturningToCharacters_ClearsWhenTheCharConnectionFails()
        {
            ToInGame();
            _client.Deliver(RestartAck(1));

            _client.RaiseDisconnected(new CloseInfo(CloseReason.ConnectFailed, "refused"), ConnectionRole.Character);

            Assert.AreEqual(FlowState.Failed, _flow.State);
            Assert.IsFalse(_flow.ReturningToCharacters);
        }
    }
}
