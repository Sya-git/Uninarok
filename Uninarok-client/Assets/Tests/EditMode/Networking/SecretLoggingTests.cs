using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.Out.Character;
using Uninarok.Networking.Packets.Out.Login;

namespace Uninarok.Networking.Tests
{
    // SPEC-0023 FR-3: senha, PIN e data de nascimento não aparecem em log nem em dump de pacote,
    // e o conteúdo enviado ao servidor continua o mesmo.
    [Ignore("pending T1.14")]
    public class SecretLoggingTests
    {
        private const string Password = "S3nh4Secreta!";
        private const string Pin = "7391";
        private const string NewPin = "8642";
        private const string BirthDate = "870523";

        private readonly object _lock = new object();
        private readonly List<string> _logs = new List<string>();
        private GameObject _go;
        private NetworkClient _client;
        private LoopbackServer _server;

        [SetUp]
        public void SetUp()
        {
            _logs.Clear();
            Application.logMessageReceivedThreaded += OnLog;   // inclui as threads de socket
            _server = new LoopbackServer();
            _go = new GameObject("SecretLoggingTests");
            _client = _go.AddComponent<NetworkClient>();
            _client.TracePackets = true;                       // o caminho que mais escreve sobre pacotes
        }

        [TearDown]
        public void TearDown()
        {
            _client.Disconnect();
            UnityEngine.Object.DestroyImmediate(_go);
            _server.Dispose();
            Application.logMessageReceivedThreaded -= OnLog;
        }

        [Test]
        public void Login_DoesNotLogThePassword()
        {
            using (Socket socket = Connect(ConnectionRole.Login))
                SendAndCheck(socket, Login(), Password);
        }

        [Test]
        public void PinPackets_DoNotLogThePin()
        {
            using (Socket socket = Connect(ConnectionRole.Character))
            {
                SendAndCheck(socket, new PINCODE_CHECK(2000001, Text(Pin)), Pin);
                SendAndCheck(socket, new PINCODE_SETNEW(2000001, Text(Pin)), Pin);
                SendAndCheck(socket, new PINCODE_CHANGE(2000001, Text(Pin), Text(NewPin)), Pin, NewPin);
            }
        }

        [Test]
        public void CharacterDelete_DoesNotLogTheBirthDate()
        {
            using (Socket socket = Connect(ConnectionRole.Character))
                SendAndCheck(socket, new CHARACTER_DELETE_ACCEPT(150000, Text(BirthDate)), BirthDate);
        }

        // Sem conexão o envio falha e é registrado por outro caminho.
        [Test]
        public void SendsThatFail_DoNotLogSecrets()
        {
            Assert.IsFalse(_client.Send(Login()));
            Assert.IsFalse(_client.Send(new PINCODE_CHANGE(2000001, Text(Pin), Text(NewPin))));
            Assert.IsFalse(_client.Send(new CHARACTER_DELETE_ACCEPT(150000, Text(BirthDate))));

            AssertLogged(nameof(REQUEST_LOGIN));
            AssertNotLogged(Password, Pin, NewPin, BirthDate);
        }

        [Test]
        public void PacketDumps_AsText_DoNotContainSecrets()
        {
            var dumps = new[]
            {
                Login().ToString(),
                new PINCODE_CHECK(2000001, Text(Pin)).ToString(),
                new PINCODE_SETNEW(2000001, Text(Pin)).ToString(),
                new PINCODE_CHANGE(2000001, Text(Pin), Text(NewPin)).ToString(),
                new CHARACTER_DELETE_ACCEPT(150000, Text(BirthDate)).ToString(),
            };

            foreach (string dump in dumps)
                foreach (string secret in new[] { Password, Pin, NewPin, BirthDate })
                    Assert.IsFalse(Leaks(dump, secret), "segredo no dump: " + dump);
        }

        // O fluxo registra mudanças de estado e falhas; nenhuma dessas linhas pode carregar a senha.
        [Test]
        public void LoginFlow_ThatFails_DoesNotLogThePassword()
        {
            var fake = new FakeNetworkClient();
            using (var flow = new NetworkFlow(fake, new FakeClock(), new NetworkSettings(),
                                              new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0)))
            {
                flow.StartLogin("conta", Password);
                fake.RaiseConnected();
                Assert.AreEqual(1, fake.SentCount(PacketIds.REQUEST_LOGIN), "o login precisa ter sido enviado");
                fake.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "fechado"));
            }

            AssertLogged("Flow ");
            AssertNotLogged(Password);
        }

        // ---- helpers ----

        private static FixedString32Bytes Text(string value) => new FixedString32Bytes(value);

        private static REQUEST_LOGIN Login() => new REQUEST_LOGIN(20220406, Text("conta"), Text(Password));

        private Socket Connect(ConnectionRole role)
        {
            _client.Connect("127.0.0.1", _server.Port, role);
            Assert.IsTrue(LoopbackServer.WaitUntil(() => { _client.Pump(); return _client.Status == ConnectionStatus.Connected; }),
                          "deveria conectar");
            return _server.Accept();
        }

        private void SendAndCheck<T>(Socket socket, T packet, params string[] secrets) where T : struct, IOutgoingPacket
        {
            Assert.IsTrue(_client.Send(in packet));

            string wire = Encoding.ASCII.GetString(LoopbackServer.ReadExactly(socket, packet.WireSize));
            foreach (string secret in secrets)
                StringAssert.Contains(secret, wire, "o conteúdo enviado não pode mudar");

            AssertLogged(typeof(T).Name);      // sem o registro do pacote a ausência do segredo não provaria nada
            AssertNotLogged(secrets);
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            lock (_lock) _logs.Add(message);
        }

        private void AssertLogged(string fragment)
        {
            lock (_lock)
                Assert.IsTrue(_logs.Exists(m => m.Contains(fragment)), "nenhuma linha de log com " + fragment);
        }

        private void AssertNotLogged(params string[] secrets)
        {
            lock (_lock)
                foreach (string message in _logs)
                    foreach (string secret in secrets)
                        Assert.IsFalse(Leaks(message, secret), "segredo no log: " + message);
        }

        // Procura o segredo em texto e em dump hexadecimal (com ou sem separadores).
        private static bool Leaks(string text, string secret)
        {
            string hex = BitConverter.ToString(Encoding.ASCII.GetBytes(secret)).Replace("-", "");
            string compact = text.Replace(" ", "").Replace("-", "").ToUpperInvariant();
            return text.Contains(secret) || compact.Contains(hex);
        }
    }
}
