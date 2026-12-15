using System;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Flow;

namespace Uninarok.World
{
    /// <summary>
    /// Os atributos do personagem próprio como o servidor disse por último, e a opção Exibir Equip (SPEC-0027 FR-8 a FR-10;
    /// PLAN-0027 4.3). Vive em <c>WorldSession</c> e é mantido entre mapas.
    /// </summary>
    public sealed class OwnAttributes
    {
        internal OwnAttributes(WorldSession session, INetworkClient client, NetworkFlow flow) => throw new NotImplementedException("T2.5");

        /// <summary>Muda quando algum valor muda.</summary>
        public int Version => throw new NotImplementedException("T2.5");

        public int Base(AttributeKind kind) => throw new NotImplementedException("T2.5");

        public int Bonus(AttributeKind kind) => throw new NotImplementedException("T2.5");

        /// <summary>Custo do próximo ponto; 0: o servidor ainda não disse.</summary>
        public int Cost(AttributeKind kind) => throw new NotImplementedException("T2.5");

        /// <summary>Há custo conhecido e pontos suficientes para ele.</summary>
        public bool CanRaise(AttributeKind kind) => throw new NotImplementedException("T2.5");

        /// <summary>Pede um ponto no atributo; o estado só muda na resposta. Falso: nada foi enviado.</summary>
        public bool Raise(AttributeKind kind) => throw new NotImplementedException("T2.5");

        /// <summary>Exibir Equip; começa falso (FR-10).</summary>
        public bool ShowEquip => throw new NotImplementedException("T2.5");

        /// <summary>Muda Exibir Equip no servidor. Falso: nada foi enviado.</summary>
        public bool SetShowEquip(bool value) => throw new NotImplementedException("T2.5");

        internal void Register(Subscriptions subscriptions) => throw new NotImplementedException("T2.5");

        internal void Reset() => throw new NotImplementedException("T2.5");
    }
}
