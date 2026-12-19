using System;
using System.Collections.Generic;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.World
{
    public enum ShopStage : byte { Closed, Choosing, Buying, Selling, Waiting }

    /// <summary>
    /// A loja de NPC (<c>WorldSession.Shop</c>; SPEC-0029; PLAN-0029 4.2): guarda o estágio, as ofertas e o carrinho, envia a
    /// escolha e o pedido e trava o personagem enquanto está aberta. Os pedidos só saem em jogo (antes do <c>MAP_LOADED</c> o
    /// servidor os ignora, H4). Cancelar com a lista aberta envia o pedido vazio (<c>0x00C8</c>/<c>0x00C9</c>) para o servidor
    /// soltar o personagem e descarta o resultado dessa resposta (FR-9, H8, D13). Os demais resultados (<c>0x00CA</c>/<c>0x00CB</c>)
    /// sempre fecham e escrevem no chat, mesmo com a loja já fechada (H7, D10, D11). Thread principal.
    /// </summary>
    public sealed class OwnNpcShop
    {
        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly NetworkFlow _flow;
        readonly PacketHandler<NPC_SHOP_SELECT> _onSelect;
        readonly PacketHandler<NPC_BUY_LIST> _onBuyList;
        readonly PacketHandler<NPC_SELL_LIST> _onSellList;
        readonly PacketHandler<NPC_BUY_RESULT> _onBuyResult;
        readonly PacketHandler<NPC_SELL_RESULT> _onSellResult;

        readonly List<ShopOffer> _offers = new List<ShopOffer>();
        readonly List<ShopSellOffer> _sellOffers = new List<ShopSellOffer>();
        ShopCart _cart = new ShopCart(false);
        uint _npcId;
        // A lista aberta é de venda (vale também em Waiting).
        bool _sellMode;
        int _version;
        // Resultados 0x00CA/0x00CB ainda por vir que respondem a um cancelamento (D13).
        int _discardBuy;
        int _discardSell;

        // Pedidos vazios do cancelamento: um array estático por tipo, sem alocar a cada envio.
        static readonly NPC_BUY_REQUEST.Entry[] EmptyBuy = new NPC_BUY_REQUEST.Entry[0];
        static readonly NPC_SELL_REQUEST.Entry[] EmptySell = new NPC_SELL_REQUEST.Entry[0];

        internal OwnNpcShop(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _onSelect = OnSelect;
            _onBuyList = OnBuyList;
            _onSellList = OnSellList;
            _onBuyResult = OnBuyResult;
            _onSellResult = OnSellResult;
        }

        public ShopStage Stage { get; private set; }
        public bool IsOpen => Stage != ShopStage.Closed;
        public bool Selling => Stage == ShopStage.Selling || (Stage == ShopStage.Waiting && _sellMode);
        public IReadOnlyList<ShopOffer> Offers => _offers;
        public IReadOnlyList<ShopSellOffer> SellOffers => _sellOffers;
        public ShopCart Cart => _cart;
        /// <summary>Sobe a cada mudança de estágio, de ofertas ou do carrinho.</summary>
        public int Version => _version;
        public event Action Changed;

        /// <summary>O item existe no inventário, não está vestido e não é favorito (D14).</summary>
        public bool IsSellable(in ShopSellOffer offer) =>
            _session.Inventory.TryGet(offer.Index, out var item) && item.WornAt == 0 && !item.Favorite;

        // ---- gestos ----

        public bool ChooseBuy() => Choose(NPC_SHOP_CHOICE.Buy);

        public bool ChooseSell() => Choose(NPC_SHOP_CHOICE.Sell);

        /// <summary>
        /// Fecha a loja (FR-9, H8, D13). Com a lista aberta (compra ou venda) e em jogo, envia antes o pedido vazio para o
        /// servidor soltar o personagem e passa a descartar o resultado dessa resposta; na escolha só fecha.
        /// Ignorado em <see cref="ShopStage.Waiting"/>: o resultado é que fecha.
        /// </summary>
        public void Cancel()
        {
            if (Stage == ShopStage.Closed || Stage == ShopStage.Waiting) return;
            if (Stage == ShopStage.Buying)
            {
                if (InGame && _client.Send(new NPC_BUY_REQUEST(EmptyBuy))) _discardBuy++;
            }
            else if (Stage == ShopStage.Selling)
            {
                if (InGame && _client.Send(new NPC_SELL_REQUEST(EmptySell))) _discardSell++;
            }
            CloseShop();
        }

        /// <summary>Envia o carrinho (FR-8). Só com lista aberta, carrinho não vazio e em jogo; não revalida o carrinho (D8).</summary>
        public bool Confirm()
        {
            if ((Stage != ShopStage.Buying && Stage != ShopStage.Selling) || _cart.Count == 0 || !InGame) return false;
            bool sent = Stage == ShopStage.Buying ? _client.Send(new NPC_BUY_REQUEST(BuyEntries())) : _client.Send(new NPC_SELL_REQUEST(SellEntries()));
            if (!sent) return false;
            Stage = ShopStage.Waiting;
            Touch();
            return true;
        }

        public ShopMove PlanAdd(int source, bool wholeStack)
        {
            if (!TryUnit(source, out var unit, out int limit)) return default;
            if (Stage == ShopStage.Buying)
            {
                // Compra: empilhável sempre pergunta (mesmo com room 1); equipamento vai de 1 em 1. wholeStack não vale aqui.
                int room = _cart.Room(unit, limit, _session.Status.Zeny);
                if (room <= 0) return default;
                return unit.Stackable ? new ShopMove(ShopMoveKind.Ask, room, 1) : new ShopMove(ShopMoveKind.Direct, 1, 1);
            }
            int available = limit - _cart.AmountOf(unit.Key);
            if (available <= 0) return default;
            if (!unit.Stackable || available == 1) return new ShopMove(ShopMoveKind.Direct, 1, 1);
            return wholeStack
                ? new ShopMove(ShopMoveKind.Direct, available, available)
                : new ShopMove(ShopMoveKind.Ask, available, available);
        }

        public bool Add(int source, int amount)
        {
            if (amount <= 0 || !TryUnit(source, out var unit, out int limit)) return false;
            if (!_cart.TryAdd(unit, amount, limit, _session.Status.Zeny)) return false;
            Touch();
            return true;
        }

        public ShopMove PlanRemove(int line, bool wholeStack)
        {
            if (!Editable || (uint)line >= (uint)_cart.Count) return default;
            var l = _cart[line];
            if (l.Amount <= 1 || !l.Stackable) return new ShopMove(ShopMoveKind.Direct, 1, 1);
            if (Stage == ShopStage.Selling && wholeStack) return new ShopMove(ShopMoveKind.Direct, l.Amount, l.Amount);
            return new ShopMove(ShopMoveKind.Ask, l.Amount, l.Amount);
        }

        public bool Remove(int line, int amount)
        {
            if (!Editable || !_cart.Remove(line, amount)) return false;
            Touch();
            return true;
        }

        // ---- ciclo de vida ----

        internal void Register(Subscriptions subscriptions)
        {
            subscriptions.Add(_onSelect);
            subscriptions.Add(_onBuyList);
            subscriptions.Add(_onSellList);
            subscriptions.Add(_onBuyResult);
            subscriptions.Add(_onSellResult);
        }

        /// <summary>
        /// Fim da loja por fora (mapa, morte, saída do servidor): limpa ofertas e carrinho, solta a trava, zera os descartes
        /// pendentes (o servidor pode nunca responder) e não envia nada. <c>Changed</c> só se estava aberta.
        /// </summary>
        internal void Close()
        {
            _discardBuy = 0;
            _discardSell = 0;
            CloseShop();
        }

        // Fecha sem mexer nos descartes (Cancel e Result).
        void CloseShop()
        {
            bool wasOpen = IsOpen;
            Stage = ShopStage.Closed;
            _sellMode = false;
            _offers.Clear();
            _sellOffers.Clear();
            _cart.Clear();
            _session.Own.SetLock(ActionLock.Shop, false);
            _version++;
            if (wasOpen) Changed?.Invoke();
        }

        internal void Reset() => Close();

        // ---- pacotes ----

        // A conversa também trata este pacote (fecha-se); aqui só se abre a escolha.
        void OnSelect(in NPC_SHOP_SELECT p)
        {
            if (Stage == ShopStage.Waiting) return;
            _npcId = p.NpcId;
            _offers.Clear();
            _sellOffers.Clear();
            _cart.Clear();
            Stage = ShopStage.Choosing;
            Opened();
        }

        void OnBuyList(in NPC_BUY_LIST p)
        {
            if (Stage == ShopStage.Waiting) return;
            StartList(false);
            foreach (var item in p.Items)
                _offers.Add(new ShopOffer(item.ItemId, item.Price, item.DiscountPrice, item.ItemType));
            Stage = ShopStage.Buying;
            Opened();
        }

        void OnSellList(in NPC_SELL_LIST p)
        {
            if (Stage == ShopStage.Waiting) return;
            StartList(true);
            foreach (var item in p.Items)
            {
                var offer = new ShopSellOffer(item.Index, item.Price, item.OverchargePrice);
                if (IsSellable(offer)) _sellOffers.Add(offer);
            }
            Stage = ShopStage.Selling;
            Opened();
        }

        void OnBuyResult(in NPC_BUY_RESULT p)
        {
            // Resposta de um cancelamento: descarta sem fechar a loja (talvez reaberta) nem escrever (D13).
            if (_discardBuy > 0) { _discardBuy--; return; }
            Result(false, p.Result);
        }

        void OnSellResult(in NPC_SELL_RESULT p)
        {
            if (_discardSell > 0) { _discardSell--; return; }
            Result(true, p.Result);
        }

        // Em qualquer estágio, inclusive fechada (H7, D10): fecha e escreve o motivo.
        void Result(bool selling, byte result)
        {
            CloseShop();
            var kind = result == 0 ? Chat.ChatKind.Notice : Chat.ChatKind.Error;
            _session.Chat.AddSystemLine(kind, _session.Chat.TableText(ShopResultMessage.Id(selling, result)));
        }

        // ---- interno ----

        bool InGame => _flow.State == FlowState.InGame;

        bool Editable => Stage == ShopStage.Buying || Stage == ShopStage.Selling;

        bool Choose(byte type) =>
            Stage == ShopStage.Choosing && InGame && _client.Send(new NPC_SHOP_CHOICE(_npcId, type));

        // Lista nova substitui as ofertas e esvazia o carrinho; troca o carrinho se o modo mudou.
        void StartList(bool selling)
        {
            _offers.Clear();
            _sellOffers.Clear();
            if (_sellMode != selling || _cart == null) _cart = new ShopCart(selling);
            else _cart.Clear();
            _sellMode = selling;
        }

        void Opened()
        {
            _session.Own.SetLock(ActionLock.Shop, true);
            Touch();
        }

        void Touch()
        {
            _version++;
            Changed?.Invoke();
        }

        // A linha de origem como unidade do carrinho e o limite por linha (compra: 30000; venda: a posse).
        bool TryUnit(int source, out ShopLine unit, out int limit)
        {
            unit = default;
            limit = 0;
            if (Stage == ShopStage.Buying)
            {
                if ((uint)source >= (uint)_offers.Count) return false;
                var o = _offers[source];
                unit = new ShopLine(o.ItemId, o.ItemId, o.Price, o.FinalPrice, o.Type, 1);
                limit = ShopCart.MaxAmount;
                return true;
            }
            if (Stage != ShopStage.Selling || (uint)source >= (uint)_sellOffers.Count) return false;
            var s = _sellOffers[source];
            if (!_session.Inventory.TryGet(s.Index, out var item) || item.WornAt != 0 || item.Favorite) return false;
            unit = new ShopLine(s.Index, item.ItemId, s.Price, s.FinalPrice, item.Type, 1);
            limit = item.Amount;
            return true;
        }

        // Uma entrada por linha empilhável; N entradas de 1 por linha de equipamento (H5).
        NPC_BUY_REQUEST.Entry[] BuyEntries()
        {
            int n = 0;
            for (int i = 0; i < _cart.Count; i++) n += _cart[i].Stackable ? 1 : _cart[i].Amount;
            var entries = new NPC_BUY_REQUEST.Entry[n];
            int k = 0;
            for (int i = 0; i < _cart.Count; i++)
            {
                var l = _cart[i];
                if (l.Stackable) entries[k++] = new NPC_BUY_REQUEST.Entry((ushort)l.Amount, l.ItemId);
                else
                    for (int j = 0; j < l.Amount; j++) entries[k++] = new NPC_BUY_REQUEST.Entry(1, l.ItemId);
            }
            return entries;
        }

        // Uma entrada por índice (H6).
        NPC_SELL_REQUEST.Entry[] SellEntries()
        {
            var entries = new NPC_SELL_REQUEST.Entry[_cart.Count];
            for (int i = 0; i < entries.Length; i++)
                entries[i] = new NPC_SELL_REQUEST.Entry((ushort)_cart[i].Key, (ushort)_cart[i].Amount);
            return entries;
        }
    }
}
