using System;
using System.Collections.Generic;
using Uninarok.Networking.Client;
using Uninarok.Networking.Flow;

namespace Uninarok.World
{
    /// <summary>
    /// O inventário do personagem próprio (SPEC-0026; PLAN-0026 4.2). Stub da T2.1: T2.2, T2.3, T2.4 e T2.6 implementam.
    /// </summary>
    public sealed class OwnInventory
    {
        public const int FirstIndex = 2, Capacity = 200, BaseLimit = 100;

        internal OwnInventory(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
        }

        public int Version => 0;
        /// <summary>Entradas ocupadas, vestidas inclusive (FR-17).</summary>
        public int Count => 0;
        /// <summary><see cref="BaseLimit"/> + expansão.</summary>
        public int Limit => 0;
        /// <summary>0: o servidor ainda não disse.</summary>
        public int OverweightPercent => 0;

        public bool TryGet(ushort index, out InventoryItem item)
        {
            item = default;
            return false;
        }

        /// <summary>Soma, vestidos inclusive (FR-19).</summary>
        public int CountOf(uint itemId) => 0;

        /// <summary>Grava a entrada no índice dela; fora da faixa: ignorada, um <c>LogWarning</c>.</summary>
        internal void Store(in InventoryItem item)
        {
        }

        /// <summary>Só de <c>ITEM_PICKUP_ACK</c> com sucesso (FR-7).</summary>
        public event Action<ushort> Added { add { } remove { } }

        public bool Use(ushort index) => false;
        public bool Equip(ushort index) => false;
        /// <summary><see cref="Use"/> ou <see cref="Equip"/> conforme o tipo (FR-10).</summary>
        public bool Activate(ushort index) => false;
        /// <summary>Menor índice que serve (FR-20).</summary>
        public bool ActivateItem(uint itemId) => false;
        public bool Drop(ushort index, ushort amount) => false;
        public bool SetFavorite(ushort index, bool favorite) => false;
        /// <summary>Um clique, <c>0x0A35</c> (FR-15).</summary>
        public bool Identify(ushort index) => false;

        /// <summary>Nulo: nenhuma lista aberta (FR-16).</summary>
        public IReadOnlyList<ushort> IdentifyList => null;
        /// <summary>Lista recebida, trocada ou encerrada.</summary>
        public event Action IdentifyChanged { add { } remove { } }
        /// <summary><c>0x0178</c>; só índice da lista; encerra a lista.</summary>
        public bool ChooseIdentify(ushort index) => false;
        /// <summary>Encerra; em jogo, envia <c>0x0178</c> com -1.</summary>
        public void CancelIdentify()
        {
        }

        internal void Register(Subscriptions subscriptions)
        {
        }

        internal void Reset()
        {
        }
    }
}
