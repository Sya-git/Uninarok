using System;
using System.Collections.Generic;
using Uninarok.Networking.Client;
using Uninarok.Networking.Flow;

namespace Uninarok.World
{
    public enum ShopStage : byte { Closed, Choosing, Buying, Selling, Waiting }

    /// <summary>
    /// A loja de NPC (<c>WorldSession.Shop</c>; SPEC-0029; PLAN-0029 4.2). Esqueleto da T2.6: só as assinaturas do plano, para os
    /// testes compilarem; o corpo vem na T2.7.
    /// </summary>
    public sealed class OwnNpcShop
    {
        const string Pending = "pending T2.7";

        internal OwnNpcShop(WorldSession session, INetworkClient client, NetworkFlow flow) { }

        public ShopStage Stage => throw new NotImplementedException(Pending);
        public bool IsOpen => throw new NotImplementedException(Pending);
        public bool Selling => throw new NotImplementedException(Pending);
        public IReadOnlyList<ShopOffer> Offers => throw new NotImplementedException(Pending);
        public IReadOnlyList<ShopSellOffer> SellOffers => throw new NotImplementedException(Pending);
        public ShopCart Cart => throw new NotImplementedException(Pending);
        public int Version => throw new NotImplementedException(Pending);
        public event Action Changed { add { } remove { } }

        public bool IsSellable(in ShopSellOffer offer) => throw new NotImplementedException(Pending);

        public bool ChooseBuy() => throw new NotImplementedException(Pending);
        public bool ChooseSell() => throw new NotImplementedException(Pending);
        public void Cancel() => throw new NotImplementedException(Pending);
        public bool Confirm() => throw new NotImplementedException(Pending);

        public ShopMove PlanAdd(int source, bool wholeStack) => throw new NotImplementedException(Pending);
        public bool Add(int source, int amount) => throw new NotImplementedException(Pending);
        public ShopMove PlanRemove(int line, bool wholeStack) => throw new NotImplementedException(Pending);
        public bool Remove(int line, int amount) => throw new NotImplementedException(Pending);

        internal void Register(Subscriptions subscriptions) => throw new NotImplementedException(Pending);
        internal void Close() => throw new NotImplementedException(Pending);
        internal void Reset() => throw new NotImplementedException(Pending);
    }
}
