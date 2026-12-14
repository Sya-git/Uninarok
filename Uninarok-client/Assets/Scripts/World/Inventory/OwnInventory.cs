using System;
using System.Collections.Generic;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using UnityEngine;

namespace Uninarok.World
{
    /// <summary>
    /// O inventário do personagem próprio (SPEC-0026; PLAN-0026 4.2), da sessão, mantido entre mapas. O estado só muda pelo
    /// que o servidor diz. Entre <c>0x0B08</c> e <c>0x0B0B</c> <see cref="Version"/> não sobe com as listas (D4). Sem alocação
    /// nos tratadores (as listas alocam ao decodificar). Thread principal.
    /// Stubs da T2.1 restantes: pedidos (T2.4) e identificação (T2.6).
    /// </summary>
    public sealed class OwnInventory
    {
        public const int FirstIndex = 2, Capacity = 200, BaseLimit = 100;
        const int MaxPercent = 100;
        const byte EquipSucceeded = 0, FavoriteTab = 0;

        /// <summary>Uma posição por índice do servidor, a partir de <see cref="FirstIndex"/>; nula: vazia.</summary>
        readonly InventoryItem?[] _entries = new InventoryItem?[Capacity];

        readonly NetworkFlow _flow;
        bool _listing; // entre 0x0B08 e 0x0B0B do inventário

        readonly PacketHandler<INVENTORY_START> _onListStart;
        readonly PacketHandler<INVENTORY_LIST_NORMAL> _onListNormal;
        readonly PacketHandler<INVENTORY_LIST_EQUIP> _onListEquip;
        readonly PacketHandler<INVENTORY_END> _onListEnd;
        readonly PacketHandler<ITEM_PICKUP_ACK> _onAdded;
        readonly PacketHandler<DROP_ITEM_ACK> _onDropped;
        readonly PacketHandler<ITEM_DELETE> _onDeleted;
        readonly PacketHandler<USE_ITEM_ACK> _onUsed;
        readonly PacketHandler<EQUIP_ITEM_ACK> _onEquipped;
        readonly PacketHandler<UNEQUIP_ITEM_ACK> _onUnequipped;
        readonly PacketHandler<ITEM_FAVORITE_ACK> _onFavorite;
        readonly PacketHandler<INVENTORY_EXPANSION_INFO> _onExpansion;
        readonly PacketHandler<OVERWEIGHT_PERCENT_INFO> _onOverweight;

        internal OwnInventory(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _onListStart = OnListStart;
            _onListNormal = OnListNormal;
            _onListEquip = OnListEquip;
            _onListEnd = OnListEnd;
            _onAdded = OnAdded;
            _onDropped = OnDropped;
            _onDeleted = OnDeleted;
            _onUsed = OnUsed;
            _onEquipped = OnEquipped;
            _onUnequipped = OnUnequipped;
            _onFavorite = OnFavorite;
            _onExpansion = OnExpansion;
            _onOverweight = OnOverweight;
        }

        /// <summary>Muda quando o que se mostra muda.</summary>
        public int Version { get; private set; }
        /// <summary>Entradas ocupadas, vestidas inclusive (FR-17).</summary>
        public int Count
        {
            get
            {
                int count = 0;
                foreach (var entry in _entries)
                    if (entry.HasValue) count++;
                return count;
            }
        }

        /// <summary><see cref="BaseLimit"/> + expansão.</summary>
        public int Limit { get; private set; } = BaseLimit;
        /// <summary>0: o servidor ainda não disse.</summary>
        public int OverweightPercent { get; private set; }

        public bool TryGet(ushort index, out InventoryItem item)
        {
            InventoryItem? entry = InRange(index) ? _entries[index - FirstIndex] : null;
            item = entry.GetValueOrDefault();
            return entry.HasValue;
        }

        /// <summary>Soma, vestidos inclusive (FR-19).</summary>
        public int CountOf(uint itemId)
        {
            int total = 0;
            foreach (var entry in _entries)
                if (entry.HasValue && entry.GetValueOrDefault().ItemId == itemId) total += entry.GetValueOrDefault().Amount;
            return total;
        }

        /// <summary>Grava a entrada no índice dela; fora da faixa: ignorada, um <c>LogWarning</c>, e devolve falso.</summary>
        internal bool Store(in InventoryItem item)
        {
            if (!InRange(item.Index))
            {
                Debug.LogWarning($"[Inventory] índice {item.Index} fora da faixa; item {item.ItemId} ignorado");
                return false;
            }
            _entries[item.Index - FirstIndex] = item;
            return true;
        }

        static bool InRange(ushort index) => index >= FirstIndex && index < FirstIndex + Capacity;

        /// <summary>Só de <c>ITEM_PICKUP_ACK</c> com sucesso (FR-7).</summary>
        public event Action<ushort> Added;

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
            subscriptions.Add(_onListStart);
            subscriptions.Add(_onListNormal);
            subscriptions.Add(_onListEquip);
            subscriptions.Add(_onListEnd);
            subscriptions.Add(_onAdded);
            subscriptions.Add(_onDropped);
            subscriptions.Add(_onDeleted);
            subscriptions.Add(_onUsed);
            subscriptions.Add(_onEquipped);
            subscriptions.Add(_onUnequipped);
            subscriptions.Add(_onFavorite);
            subscriptions.Add(_onExpansion);
            subscriptions.Add(_onOverweight);
        }

        internal void Reset()
        {
            Array.Clear(_entries, 0, _entries.Length);
            _listing = false;
            Limit = BaseLimit;
            OverweightPercent = 0;
            Version++;
        }

        // ---- listas (H1): só o inventário; carrinho e armazém usam os mesmos pacotes ----

        void OnListStart(in INVENTORY_START p)
        {
            if (p.InvType != INVENTORY_LIST_NORMAL.Inventory) return;
            Array.Clear(_entries, 0, _entries.Length);
            _listing = true;
        }

        void OnListNormal(in INVENTORY_LIST_NORMAL p)
        {
            if (p.ListType != INVENTORY_LIST_NORMAL.Inventory) return;
            foreach (var i in p.Items)
                Store(new InventoryItem(i.Index, i.ItemId, i.ItemType, i.Amount, i.Identified, favorite: i.Favorite, cards: i.Cards,
                    location: i.Location));
            if (!_listing) Version++;
        }

        void OnListEquip(in INVENTORY_LIST_EQUIP p)
        {
            if (p.ListType != INVENTORY_LIST_NORMAL.Inventory) return;
            foreach (var i in p.Items)
                Store(new InventoryItem(i.Index, i.ItemId, i.ItemType, 1, i.Identified, i.Damaged, i.Favorite, i.Refine, i.Cards,
                    i.Location, i.WornAt));
            if (!_listing) Version++;
        }

        void OnListEnd(in INVENTORY_END p)
        {
            if (p.InvType != INVENTORY_LIST_NORMAL.Inventory) return;
            _listing = false;
            Version++;
        }

        // ---- um item por vez: índice vazio ou fora da faixa não muda nada ----

        void OnAdded(in ITEM_PICKUP_ACK p)
        {
            if (p.Result != 0) return;
            int amount = p.Amount;
            uint wornAt = 0;
            if (TryGet(p.InventoryIndex, out var old) && old.ItemId == p.ItemId)
            {
                amount = Math.Min(old.Amount + amount, ushort.MaxValue);
                wornAt = old.WornAt; // mais flechas na aljava vestida
            }
            if (!Store(new InventoryItem(p.InventoryIndex, p.ItemId, p.ItemType, (ushort)amount, p.Identified, p.Damaged, p.Favorite,
                    p.Refine, p.Cards, p.Location, wornAt))) return;
            Version++;
            Added?.Invoke(p.InventoryIndex);
        }

        void OnDropped(in DROP_ITEM_ACK p) => Subtract(p.InventoryIndex, p.Amount);

        void OnDeleted(in ITEM_DELETE p) => Subtract(p.Index, p.Amount);

        // H3: o sucesso vai para a área, e traz a quantidade restante.
        void OnUsed(in USE_ITEM_ACK p)
        {
            if (p.Result == 0 || p.AccountId != _flow.Context.AccountId || !TryGet(p.Index, out var item)) return;
            if (p.Amount == 0) Remove(p.Index);
            else Change(item.With(amount: p.Amount));
        }

        void OnEquipped(in EQUIP_ITEM_ACK p)
        {
            if (p.Result == EquipSucceeded && TryGet(p.Index, out var item)) Change(item.With(wornAt: p.Location));
        }

        void OnUnequipped(in UNEQUIP_ITEM_ACK p)
        {
            if (p.Result == EquipSucceeded && TryGet(p.Index, out var item)) Change(item.With(wornAt: 0u));
        }

        void OnFavorite(in ITEM_FAVORITE_ACK p)
        {
            if (TryGet(p.Index, out var item)) Change(item.With(favorite: p.Type == FavoriteTab));
        }

        // ---- limites do servidor (H2) ----

        void OnExpansion(in INVENTORY_EXPANSION_INFO p)
        {
            Limit = BaseLimit + Math.Max(0, Math.Min((int)p.Expansion, Capacity - BaseLimit));
            Version++;
        }

        void OnOverweight(in OVERWEIGHT_PERCENT_INFO p)
        {
            OverweightPercent = (int)Math.Min(p.Percent, MaxPercent);
            Version++;
        }

        void Subtract(ushort index, ushort amount)
        {
            if (amount == 0 || !TryGet(index, out var item)) return; // 0: recusa do drop
            if (amount >= item.Amount) Remove(index);
            else Change(item.With(amount: (ushort)(item.Amount - amount)));
        }

        // Só para índice que TryGet achou.
        void Change(in InventoryItem item)
        {
            _entries[item.Index - FirstIndex] = item;
            Version++;
        }

        void Remove(ushort index)
        {
            _entries[index - FirstIndex] = null;
            Version++;
        }
    }
}
