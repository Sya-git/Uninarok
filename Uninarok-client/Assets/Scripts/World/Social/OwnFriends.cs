using System;
using System.Collections.Generic;
using Uninarok.Networking.Client;
using Uninarok.Networking.Flow;

namespace Uninarok.World
{
    /// <summary>Um amigo da lista (SPEC-0031 FR-8; plano §4.3).</summary>
    public sealed class Friend
    {
        public uint AccountId, CharId;
        public string Name;
        public bool Online;
    }

    /// <summary>A lista de amigos do personagem próprio (SPEC-0031 FR-8, FR-10; plano §4.3). Esqueleto: implementado em T2.4.</summary>
    public sealed class OwnFriends
    {
        /// <summary>Constante de exibição: o limite é do servidor.</summary>
        public const int Max = 40;

        internal OwnFriends(WorldSession session, INetworkClient client, NetworkFlow flow) => throw new NotImplementedException();

        public int Version => throw new NotImplementedException();
        public IReadOnlyList<Friend> List => throw new NotImplementedException();

        /// <summary>Pedido de amizade recebido: AID, CID e nome.</summary>
        public event Action<uint, uint, string> Requested
        {
            add => throw new NotImplementedException();
            remove => throw new NotImplementedException();
        }

        public bool Add(string name) => throw new NotImplementedException();
        public bool Remove(Friend friend) => throw new NotImplementedException();
        public bool Reply(uint accountId, uint charId, bool accept) => throw new NotImplementedException();

        internal void Register(Subscriptions subscriptions) => throw new NotImplementedException();
        internal void Reset() => throw new NotImplementedException();
    }
}
