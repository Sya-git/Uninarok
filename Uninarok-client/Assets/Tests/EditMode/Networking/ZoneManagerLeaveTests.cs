using NUnit.Framework;
using Unity.Collections;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0024 FR-3, FR-4, FR-5, FR-7 (plan 4.2): ZoneManager e a saída do jogo.
    public class ZoneManagerLeaveTests
    {
        private FakeNetworkClient _client;
        private SessionContext _ctx;
        private ZoneManager _zone;
        private int _selectGranted, _refused, _quitGranted;

        [SetUp]
        public void SetUp()
        {
            _client = new FakeNetworkClient();
            _ctx = new SessionContext();
            _zone = new ZoneManager(_client, _ctx, new FakeClock(), new NetworkSettings());
            _selectGranted = _refused = _quitGranted = 0;
            _zone.CharacterSelectGranted += () => _selectGranted++;
            _zone.LeaveRefused += () => _refused++;
            _zone.QuitGranted += () => _quitGranted++;
            _zone.Enter();
        }

        [Test]
        public void RestartAckTypeOne_RaisesCharacterSelectGranted()
        {
            _client.Deliver(new RESTART_ACK(new byte[] { 1 }));

            Assert.AreEqual((1, 0, 0), (_selectGranted, _refused, _quitGranted));
        }

        [Test]
        public void RestartAckOtherType_RaisesLeaveRefused()
        {
            _client.Deliver(new RESTART_ACK(new byte[] { 0 }));

            Assert.AreEqual((0, 1, 0), (_selectGranted, _refused, _quitGranted));
        }

        [Test]
        public void DisconnectAckZero_RaisesQuitGranted()
        {
            _client.Deliver(new DISCONNECT_ACK(new byte[] { 0, 0 }));

            Assert.AreEqual((0, 0, 1), (_selectGranted, _refused, _quitGranted));
        }

        [Test]
        public void DisconnectAckOne_RaisesLeaveRefused()
        {
            _client.Deliver(new DISCONNECT_ACK(new byte[] { 1, 0 }));

            Assert.AreEqual((0, 1, 0), (_selectGranted, _refused, _quitGranted));
        }

        [Test]
        public void Requests_SendTheThreePackets()
        {
            _client.Connect("10.0.0.2", 6122, ConnectionRole.Map);
            _client.RaiseConnected();

            Assert.IsTrue(_zone.RequestCharacterSelect());
            Assert.IsTrue(_zone.RequestQuit());
            Assert.IsTrue(_zone.RequestStandingResurrection());

            Assert.AreEqual(PacketIds.RESTART, _client.Sent[0].Id);
            Assert.AreEqual(new byte[] { 0xB2, 0x00, 0x01 }, _client.Sent[0].Bytes);
            Assert.AreEqual(PacketIds.QUIT_GAME, _client.Sent[1].Id);
            Assert.AreEqual(PacketIds.STANDING_RESURRECTION, _client.Sent[2].Id);
        }

        [Test]
        public void Exit_StopsListeningToTheAcks()
        {
            _zone.Exit();
            _client.Deliver(new DISCONNECT_ACK(new byte[] { 0, 0 }));

            Assert.AreEqual(0, _quitGranted);
        }

        [Test]
        public void SessionContextReset_ClearsCharacterServer()
        {
            _ctx.CharacterServer = new ServerEndpoint("10.0.0.1", 6121, new FixedString32Bytes("Char"), 0, 0, 0);

            _ctx.Reset();

            Assert.IsNull(_ctx.CharacterServer.Host);
            Assert.AreEqual(0, _ctx.CharacterServer.Port);
        }
    }
}
