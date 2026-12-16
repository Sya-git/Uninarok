using System;
using System.Collections.Generic;
using Uninarok.Networking.Client;
using Uninarok.Networking.Flow;

namespace Uninarok.World
{
    /// <summary>O grupo do personagem próprio (SPEC-0031 FR-2 a FR-7; plano §4.2). Esqueleto: implementado em T2.2.</summary>
    public sealed class OwnParty
    {
        internal OwnParty(WorldSession session, INetworkClient client, NetworkFlow flow) => throw new NotImplementedException();

        public int Version => throw new NotImplementedException();
        public bool InParty => throw new NotImplementedException();
        public string Name => throw new NotImplementedException();
        public IReadOnlyList<PartyMember> Members => throw new NotImplementedException();
        public bool IsLeader => throw new NotImplementedException();
        public PartyExp Exp => throw new NotImplementedException();
        public bool ItemPickupShared => throw new NotImplementedException();
        public bool ItemShareShared => throw new NotImplementedException();

        /// <summary>Convite recebido: id e nome do grupo.</summary>
        public event Action<uint, string> Invited
        {
            add => throw new NotImplementedException();
            remove => throw new NotImplementedException();
        }

        public bool Create(string name, bool pickupShared, bool shareShared) => throw new NotImplementedException();
        public bool Invite(string name) => throw new NotImplementedException();
        public bool ReplyInvite(uint partyId, bool accept) => throw new NotImplementedException();
        public bool Leave() => throw new NotImplementedException();
        public bool Expel(PartyMember member) => throw new NotImplementedException();
        public bool PassLeadership(PartyMember member) => throw new NotImplementedException();
        /// <summary>A coleta de itens vai como está.</summary>
        public bool ChangeOptions(PartyExp exp, bool shareShared) => throw new NotImplementedException();
        public bool TryGetMember(uint accountId, out PartyMember member) => throw new NotImplementedException();

        internal void Register(Subscriptions subscriptions) => throw new NotImplementedException();
        internal void Reset() => throw new NotImplementedException();
    }
}
