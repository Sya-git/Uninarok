using System;
using System.Collections.Generic;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Core.Transport;

namespace Uninarok.Front.PlayTests
{
    // SPEC-0023; PLAN-0023 6. Conexão simulada dos testes das telas de entrada: não abre socket e guarda os bytes do
    // que foi enviado; o teste dispara a conexão e a queda e entrega os pacotes do servidor por um PacketDispatcher real. O dublê
    // de Uninarok.Networking.Tests é de um assembly só de editor, que o assembly em modo de jogo não referencia.
    internal sealed class FakeNetworkClient : INetworkClient
    {
        readonly PacketDispatcher _dispatcher;

        public FakeNetworkClient()
        {
            _dispatcher = new PacketDispatcher(HandlerErrors.Add);
        }

        // Exceções dos handlers, que o dispatcher engole.
        public List<Exception> HandlerErrors { get; } = new List<Exception>();

        public ConnectionStatus Status { get; private set; } = ConnectionStatus.Idle;
        public ConnectionRole Role { get; private set; }
        // Porta do último Connect.
        public ushort Port { get; private set; }
        // Quantas conexões foram pedidas.
        public int Connects { get; private set; }

        // Cada pacote enviado, como iria para o fio.
        public List<byte[]> Sent { get; } = new List<byte[]>();

        public event Action<ConnectionRole> Connected;
        public event Action<ConnectionRole, CloseInfo> Disconnected;

        public void Connect(string host, ushort port, ConnectionRole role)
        {
            Connects++;
            Role = role;
            Port = port;
            Status = ConnectionStatus.Connecting;
        }

        public void Disconnect() => Status = ConnectionStatus.Idle;

        public bool Send<T>(in T packet) where T : struct, IOutgoingPacket
        {
            if (Status != ConnectionStatus.Connected) return false;
            var bytes = new byte[packet.WireSize];
            packet.Serialize(bytes);
            Sent.Add(bytes);
            return true;
        }

        public void SkipNextBytes(int count) { }

        public void Subscribe<T>(PacketHandler<T> handler) where T : struct => _dispatcher.Subscribe(handler);
        public void Unsubscribe<T>(PacketHandler<T> handler) where T : struct => _dispatcher.Unsubscribe(handler);

        // A conexão pedida no último Connect se estabelece.
        public void RaiseConnected()
        {
            Status = ConnectionStatus.Connected;
            Connected?.Invoke(Role);
        }

        // O servidor fecha a conexão atual.
        public void RaiseDisconnected()
        {
            Status = ConnectionStatus.Idle;
            Disconnected?.Invoke(Role, new CloseInfo(CloseReason.RemoteClosed, null));
        }

        // Entrega um pacote do servidor, como o roteador faria.
        public void Deliver<T>(in T packet) where T : struct => _dispatcher.Dispatch(in packet);
    }
}
