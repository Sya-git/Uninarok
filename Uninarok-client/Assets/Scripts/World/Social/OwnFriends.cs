using System;
using System.Collections.Generic;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.World.Chat;
using UnityEngine;

namespace Uninarok.World
{
    /// <summary>Um amigo da lista (SPEC-0031 FR-8; plano §4.3).</summary>
    public sealed class Friend
    {
        public uint AccountId, CharId;
        public string Name;
        public bool Online;
    }

    /// <summary>
    /// A lista de amigos do personagem próprio (SPEC-0031 FR-8, FR-10; plano §4.3). O estado só muda com a resposta do
    /// servidor. Sem cena. Thread principal.
    /// </summary>
    public sealed class OwnFriends
    {
        /// <summary>Constante de exibição: o limite é do servidor.</summary>
        public const int Max = 40;

        const int MaxNameLength = FRIEND_ADD.NameBytes - 1;

        // Ids da msgstringtable (linha a partir de 0).
        const int OwnListFullMessage = 819, OtherListFullMessage = 820, AcceptedMessage = 821, RefusedMessage = 822;

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly NetworkFlow _flow;
        readonly List<Friend> _list = new List<Friend>();

        readonly PacketHandler<FRIEND_LIST> _onList;
        readonly PacketHandler<FRIEND_STATE> _onState;
        readonly PacketHandler<FRIEND_REQUEST> _onRequest;
        readonly PacketHandler<FRIEND_REQUEST_RESULT> _onRequestResult;
        readonly PacketHandler<FRIEND_REMOVED> _onRemoved;

        internal OwnFriends(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));

            _onList = OnList;
            _onState = OnState;
            _onRequest = OnRequest;
            _onRequestResult = OnRequestResult;
            _onRemoved = OnRemoved;
        }

        /// <summary>Muda a cada mudança da lista ou de um amigo: a vista só redesenha então.</summary>
        public int Version { get; private set; }

        public IReadOnlyList<Friend> List => _list;

        /// <summary>Pedido de amizade recebido: AID, CID e nome.</summary>
        public event Action<uint, uint, string> Requested;

        // ---- pedidos ----

        public bool Add(string name)
        {
            name = name?.Trim() ?? string.Empty;
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);
            return name.Length > 0 && Send(new FRIEND_ADD(name));
        }

        public bool Remove(Friend friend) => friend != null && Send(new FRIEND_REMOVE(friend.AccountId, friend.CharId));

        public bool Reply(uint accountId, uint charId, bool accept) =>
            Send(new FRIEND_REPLY(accountId, charId, accept ? 1u : 0u));

        bool Send<T>(in T packet) where T : struct, IOutgoingPacket => _flow.State == FlowState.InGame && _client.Send(packet);

        // ---- ciclo de vida ----

        internal void Register(Subscriptions subscriptions)
        {
            subscriptions.Add(_onList);
            subscriptions.Add(_onState);
            subscriptions.Add(_onRequest);
            subscriptions.Add(_onRequestResult);
            subscriptions.Add(_onRemoved);
        }

        /// <summary>Outro personagem ou login. A troca de mapa não passa por aqui (plano §5).</summary>
        internal void Reset()
        {
            _list.Clear();
            Version++;
        }

        // ---- lista e estado (FR-8) ----

        // Substitui a lista: todos offline até o 0x0206.
        void OnList(in FRIEND_LIST p)
        {
            _list.Clear();
            foreach (var entry in p.Friends)
                _list.Add(new Friend { AccountId = entry.AccountId, CharId = entry.CharId, Name = entry.Name });
            Version++;
        }

        void OnState(in FRIEND_STATE p)
        {
            int index = IndexOf(p.AccountId, p.CharId);
            if (index < 0 || _list[index].Online == p.Online) return;
            _list[index].Online = p.Online;
            Version++;
        }

        void OnRemoved(in FRIEND_REMOVED p)
        {
            int index = IndexOf(p.AccountId, p.CharId);
            if (index < 0) return;
            _list.RemoveAt(index);
            Version++;
        }

        int IndexOf(uint accountId, uint charId)
        {
            for (int i = 0; i < _list.Count; i++)
                if (_list[i].AccountId == accountId && _list[i].CharId == charId) return i;
            return -1;
        }

        // ---- pedido e resposta (FR-10) ----

        void OnRequest(in FRIEND_REQUEST p) => Requested?.Invoke(p.AccountId, p.CharId, p.Name);

        void OnRequestResult(in FRIEND_REQUEST_RESULT p)
        {
            switch (p.Result)
            {
                case 0:
                    Insert(p.AccountId, p.CharId, p.Name);
                    AddLine(ChatKind.Notice, AcceptedMessage, p.Name);
                    break;
                case 1: AddLine(ChatKind.Error, RefusedMessage, p.Name); break;
                // Com a própria lista cheia o resto do pacote não vem preenchido.
                case 2: AddLine(ChatKind.Error, OwnListFullMessage); break;
                case 3: AddLine(ChatKind.Error, OtherListFullMessage, p.Name); break;
                default: Debug.LogWarning($"[World] 0x0209: unknown friend result {p.Result}, no chat line."); break;
            }
        }

        // Quem acabou de aceitar está no jogo.
        void Insert(uint accountId, uint charId, string name)
        {
            int index = IndexOf(accountId, charId);
            var friend = index < 0 ? new Friend { AccountId = accountId, CharId = charId } : _list[index];
            if (index < 0) _list.Add(friend);
            friend.Name = name;
            friend.Online = true;
            Version++;
        }

        // ---- chat ----

        void AddLine(ChatKind kind, int messageId, string argument = null) =>
            _session.Chat.AddSystemLine(kind, ClientText.Format(_session.Chat.TableText(messageId), argument));
    }
}
