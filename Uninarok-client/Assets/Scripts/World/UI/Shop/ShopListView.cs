using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // Qual das quatro janelas da loja a vista mostra.
    internal enum ShopListRole : byte { BuyList, BuyDeal, SellList, SellDeal }

    // SPEC-0029 FR-2 a FR-7, FR-12; PLAN-0029 4.4 e 4.6. Uma janela da loja (lista da loja, carrinho de compra, lista do jogador ou
    // carrinho de venda): moldura em ShopListWindow.uxml / ShopDealWindow.uxml, linhas clonadas de ShopRow.uxml e reaproveitadas
    // (pool, D4). Só exibe: as regras de quantidade e de zeny são do OwnNpcShop e do ShopCart. Refaz as linhas só quando uma
    // Version muda (loja, carrinho, inventário, zeny, ícones) ou a altura; parada, só compara inteiros e não aloca. A altura
    // (2 a 9 linhas) é individual por janela de lista (D9): vem do ShopWindowModel pelo id, e a vista a relê no Refresh. Os
    // carrinhos também têm alça e altura própria (T4.8) e, com menos itens que linhas, mostram slots vazios (só o fundo do
    // slot) até preencher a altura. O fundo listrado e o rodapé são os da UiSkin (rodapé) e a textura listrada do cliente
    // (corpo); a lista branca fica por cima do corpo e é a que rola. Thread principal.
    internal sealed class ShopListView
    {
        public const string BuyListId = "shop.buy.list", BuyDealId = "shop.buy.deal",
            SellListId = "shop.sell.list", SellDealId = "shop.sell.deal";

        // Altura de uma linha (Shop.uss .shop-row), o passo do UiResizer.
        internal const float RowHeight = 32f;
        // Uma linha do pool. Source: posição na lista de origem (oferta, oferta de venda ou linha do carrinho); Index: índice
        // do inventário na venda (os gestos de T4.5 usam os dois).
        internal sealed class Row
        {
            public VisualElement Root, Slot, Icon;
            public Label Name, Qty, Price, Subtotal;
            public int Source = -1;
            public uint ItemId;
            public ushort Index;
            public bool Identified = true;
            public bool Active;                           // linha com conteúdo (as escondidas e os slots vazios não reagem a gestos)
            public string Tip;                            // texto do tooltip, refeito só quando a linha é preenchida
            public readonly ShopDragPayload Payload = new ShopDragPayload();
        }

        readonly ShopListRole _role;
        readonly ShopWindowModel _model;
        readonly ItemDatabase _items;
        readonly ItemIconCache _icons;
        readonly VisualTreeAsset _rowTree;
        readonly VisualElement _body;
        readonly ScrollView _list;
        readonly Toggle _sellAll;
        readonly Label _total, _zeny;
        readonly List<Row> _rows = new List<Row>();
        readonly UiRoot _root;
        readonly ShopSide _side;
        readonly Sprite _slotSprite;   // fundo do slot: o mesmo do inventário e do equipamento (UiSkin.Slot)

        // O tooltip é o mesmo da barra de atalhos (HotbarTooltip); o binder o passa. Nulo: sem tooltip.
        HotbarTooltip _tooltip;
        Row _hovered;
        Vector2 _pointer;

        WorldSession _shownSession;
        int _shownShop = -1, _shownCart = -1, _shownInventory = -1, _shownStatus = -1, _shownIcons = -1, _shownRows = -1;
        int _active;

        // items e icons podem ser nulos (nome vira #id, sem ícone); skin e style, também.
        public ShopListView(UiRoot root, ShopListRole role, ShopWindowModel model, ShopSkin skin, StyleSheet style,
            VisualTreeAsset windowTree, VisualTreeAsset rowTree, ItemDatabase items, ItemIconCache icons)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (model == null) throw new ArgumentNullException(nameof(model));
            if (windowTree == null) throw new ArgumentNullException(nameof(windowTree));
            if (rowTree == null) throw new ArgumentNullException(nameof(rowTree));

            _root = root;
            _role = role;
            _side = IsDealRole(role) ? ShopSide.Cart : ShopSide.List;
            _model = model;
            _items = items;
            _icons = icons;
            _rowTree = rowTree;
            _slotSprite = root.Skin != null ? root.Skin.Slot : null;

            Window = new UiWindow(IdOf(role), TitleOf(role), root.Skin, TitleStyleOf(skin));
            Window.ShowMinimize = false;
            // T4.6: título azul do cliente, sem o X (Shop.uss .shop-frame); o rodapé listrado é o da UiSkin.
            Window.AddToClassList("shop-frame");
            // FR-4: a janela inteira recebe o arrasto da outra lista.
            Window.userData = new DropTarget(this);
            // O estilo das linhas e da moldura é aplicado na janela: o que vem do <Style> do UXML fica no contêiner clonado.
            if (style != null) Window.styleSheets.Add(style);

            TemplateContainer template = windowTree.CloneTree();
            _body = template.Q(IsDeal ? "shop-deal" : "shop-list");
            if (_body == null) throw new InvalidOperationException($"{WindowTreeName}: sem a raiz '{(IsDeal ? "shop-deal" : "shop-list")}'.");
            Window.Content.Add(_body);
            Window.Content.AddToClassList("shop-content");
            ShopStripes.Apply(Window.Content);
            // A moldura é dupla (cinza, branco, cinza), como nas peças do rodapé; a linha interna do corpo continua a do rodapé.
            foreach (string side in new[] { "left", "right" })
            {
                var inner = new VisualElement { name = "shop-border-" + side, pickingMode = PickingMode.Ignore };
                inner.AddToClassList("shop-border");
                inner.AddToClassList("shop-border--" + side);
                Window.Content.Add(inner);
            }
            VisualElement footer = _body.Q(IsDeal ? "shop-deal-footer" : "shop-list-footer");
            if (footer == null) throw new InvalidOperationException($"{WindowTreeName}: sem o rodapé.");
            // O rodapé da loja vai para dentro do da UiSkin (listrado), por cima das peças de imagem.
            footer.EnableInClassList("shop--buy", !IsSelling);
            Window.Footer.Add(footer);

            _list = _body.Q<ScrollView>("shop-items");
            _sellAll = footer.Q<Toggle>("sell-all");
            _total = footer.Q<Label>("total");
            _zeny = footer.Q<Label>("zeny");
            VisualElement resize = footer.Q("resize");
            if (_list == null || resize == null) throw new InvalidOperationException($"{WindowTreeName}: faltam 'shop-items' ou 'resize'.");
            ShopScrollSkin.Apply(_list, skin);

            // A caixa de vender tudo só existe na lista do jogador (FR-5); na compra a classe shop--buy a esconde.
            if (_sellAll != null)
            {
                _sellAll.focusable = false;
                _sellAll.SetValueWithoutNotify(model.SellWholeStack);
                _sellAll.RegisterValueChangedCallback(OnSellAllChanged);
            }

            if (IsDeal)
            {
                Button ok = footer.Q<Button>("shop-ok");
                Button cancel = footer.Q<Button>("shop-deal-cancel");
                if (ok == null || cancel == null) throw new InvalidOperationException($"{WindowTreeName}: faltam 'shop-ok' ou 'shop-deal-cancel'.");
                ok.focusable = false;
                cancel.focusable = false;
                ok.text = IsSelling ? "Vender" : "Comprar";
                ok.clicked += () => OkClicked?.Invoke();
                cancel.clicked += () => CancelClicked?.Invoke();
            }

            // As quatro janelas têm a alça de tamanho, cada uma com a sua altura (T4.8, D9). A imagem é a cinza do cliente.
            if (skin != null && skin.ResizeHandle != null)
            {
                resize.style.width = skin.ResizeHandle.rect.width;
                resize.style.height = skin.ResizeHandle.rect.height;
                resize.style.backgroundColor = Color.clear;
                resize.style.backgroundImage = new StyleBackground(skin.ResizeHandle);
            }
            else if (skin != null)
                Debug.LogWarning("[Shop] ShopSkin sem a alça de tamanho; usando o quadrado do Shop.uss.");
            else
                resize.style.backgroundColor = new Color(140f / 255f, 160f / 255f, 210f / 255f);

            // Só o eixo y varia: 2 a 9 linhas, só desta janela (D9, FR-12).
            resize.AddManipulator(new UiResizer(new Vector2(1f, RowHeight),
                new Vector2Int(1, ShopWindowModel.MinRows), new Vector2Int(1, ShopWindowModel.MaxRows),
                () => new Vector2Int(1, CurrentRows), size => _model.Resize(Window.Id, size.y)));

            ApplyRows();
        }

        public UiWindow Window { get; }

        // Linhas desta janela: a lembrada pelo id dela (as quatro são independentes).
        int CurrentRows => _model.RowsOf(Window.Id);
        public ShopListRole Role => _role;

        /// <summary>O botão OK do carrinho (só nas janelas de carrinho).</summary>
        public event Action OkClicked;
        /// <summary>O botão Cancelar do carrinho (só nas janelas de carrinho).</summary>
        public event Action CancelClicked;

        /// <summary>
        /// Duplo clique (alt = false) ou Alt + botão direito na lista do jogador (alt = true) numa linha: mover para a outra lista
        /// (FR-4, FR-5). source é a posição na lista de origem. Quem decide a quantidade (PlanAdd/PlanRemove, opção de vender
        /// tudo) é o binder; a vista só repassa o gesto.
        /// </summary>
        public event Action<int, bool> MoveRequested;
        /// <summary>Uma linha da outra janela foi solta aqui (FR-4): o lado de origem e a posição nela.</summary>
        public event Action<ShopSide, int> DropReceived;
        /// <summary>Botão direito numa linha (sem Alt na venda): o id do item e o índice do inventário (venda; 0 na compra) (FR-11).</summary>
        public event Action<uint, ushort> DescriptionRequested;

        /// <summary>O tooltip compartilhado com a barra de atalhos (o binder o cria na camada acima das janelas).</summary>
        internal void SetTooltip(HotbarTooltip tooltip)
        {
            _tooltip?.Hide();
            _tooltip = tooltip;
            _hovered = null;
        }

        internal ShopSide Side => _side;

        static bool IsDealRole(ShopListRole role) => role == ShopListRole.BuyDeal || role == ShopListRole.SellDeal;

        internal bool IsDeal => _role == ShopListRole.BuyDeal || _role == ShopListRole.SellDeal;
        internal bool IsSelling => _role == ShopListRole.SellList || _role == ShopListRole.SellDeal;
        internal int ActiveRows => _active;
        internal Row RowAt(int position) => _rows[position];
        internal ScrollView List => _list;
        internal Toggle SellAll => _sellAll;
        internal Label TotalLabel => _total;
        internal Label ZenyLabel => _zeny;

        string WindowTreeName => IsDeal ? "ShopDealWindow.uxml" : "ShopListWindow.uxml";

        static string IdOf(ShopListRole role)
        {
            switch (role)
            {
                case ShopListRole.BuyList: return BuyListId;
                case ShopListRole.BuyDeal: return BuyDealId;
                case ShopListRole.SellList: return SellListId;
                default: return SellDealId;
            }
        }

        // Títulos do cliente original (T4.6).
        internal static string TitleOf(ShopListRole role)
        {
            switch (role)
            {
                case ShopListRole.BuyList: return "Comprar Itens";
                case ShopListRole.BuyDeal: return "Comprando Itens";
                case ShopListRole.SellList: return "Itens para venda";
                default: return "Vendendo Itens";
            }
        }

        // O título azul do cliente; sem as três peças, a janela fica com o da UiSkin.
        static UiTitleStyle TitleStyleOf(ShopSkin skin) =>
            skin == null || skin.TitleLeft == null || skin.TitleMid == null || skin.TitleRight == null
                ? null : new UiTitleStyle(skin.TitleLeft, skin.TitleMid, skin.TitleRight, true);

        void OnSellAllChanged(ChangeEvent<bool> evt)
        {
            if (evt.newValue != _model.SellWholeStack) _model.ToggleSellWholeStack();
        }

        /// <summary>Refaz as linhas se algo mudou desde a última vez; parado, não faz nada (nem aloca).</summary>
        public void Refresh(WorldSession session)
        {
            if (session == null) return;

            OwnNpcShop shop = session.Shop;
            int inventory = session.Inventory.Version, status = session.Status.Version, icons = _icons != null ? _icons.Version : 0;
            if (ReferenceEquals(session, _shownSession) && shop.Version == _shownShop && shop.Cart.Version == _shownCart
                && inventory == _shownInventory && status == _shownStatus && icons == _shownIcons && CurrentRows == _shownRows)
                return;

            _shownSession = session;
            _shownShop = shop.Version;
            _shownCart = shop.Cart.Version;
            _shownInventory = inventory;
            _shownStatus = status;
            _shownIcons = icons;
            if (CurrentRows != _shownRows) ApplyRows();

            if (_sellAll != null && _sellAll.value != _model.SellWholeStack) _sellAll.SetValueWithoutNotify(_model.SellWholeStack);

            // A janela do outro modo não tem o que mostrar.
            int count = shop.IsOpen && shop.Selling == IsSelling ? Fill(session, shop) : 0;
            // Carrinho com menos itens que linhas: slots vazios até preencher a altura da janela (T4.8, FR-2). Não são do carrinho.
            int empty = IsDeal && count < _shownRows ? _shownRows - count : 0;
            for (int i = count; i < count + empty; i++) ShowEmpty(RowFor(i));
            for (int i = count + empty; i < _rows.Count; i++)
            {
                Row hidden = _rows[i];
                hidden.Root.style.display = DisplayStyle.None;
                hidden.Active = false;
                hidden.Source = -1;
            }
            _active = count;
            UpdateTooltip();

            if (IsDeal)
            {
                _total.text = ShopFormat.Total(shop.Cart.Total);
                _zeny.text = "Zeny: " + ShopFormat.Zeny(session.Status.Zeny);
            }
        }

        // Preenche as linhas do papel e devolve quantas ficaram visíveis.
        int Fill(WorldSession session, OwnNpcShop shop)
        {
            int shown = 0;
            switch (_role)
            {
                case ShopListRole.BuyList:
                    for (int i = 0; i < shop.Offers.Count; i++)
                    {
                        ShopOffer offer = shop.Offers[i];
                        Row row = RowFor(shown++);
                        Set(row, i, offer.ItemId, 0, FullName(offer.ItemId, true, 0), true, offer.Stackable, -1, offer.Price,
                            offer.FinalPrice, -1);
                    }
                    break;

                case ShopListRole.SellList:
                    for (int i = 0; i < shop.SellOffers.Count; i++)
                    {
                        ShopSellOffer offer = shop.SellOffers[i];
                        if (!shop.IsSellable(offer) || !session.Inventory.TryGet(offer.Index, out InventoryItem item)) continue;
                        // O que já está no carrinho sai da lista; zerou, a linha some.
                        int available = item.Amount - shop.Cart.AmountOf(offer.Index);
                        if (available <= 0) continue;
                        Row row = RowFor(shown++);
                        Set(row, i, item.ItemId, offer.Index, FullName(item.ItemId, item.Identified, item.Refine), item.Identified,
                            item.Type != 4 && item.Type != 5, available, offer.Price, offer.FinalPrice, -1);
                    }
                    break;

                default:
                    for (int i = 0; i < shop.Cart.Count; i++)
                    {
                        ShopLine line = shop.Cart[i];
                        Row row = RowFor(shown++);
                        ushort index = 0;
                        string name;
                        bool identified = true;
                        if (IsSelling && session.Inventory.TryGet((ushort)line.Key, out InventoryItem item))
                        {
                            index = (ushort)line.Key;
                            identified = item.Identified;
                            name = FullName(item.ItemId, item.Identified, item.Refine);
                        }
                        else name = FullName(line.ItemId, true, 0);
                        Set(row, i, line.ItemId, index, name, identified, line.Stackable, line.Amount, line.ListPrice,
                            line.FinalPrice, (long)line.FinalPrice * line.Amount);
                    }
                    break;
            }
            return shown;
        }

        // Slot vazio: só o fundo do slot; sem ícone, nome, preço, gestos nem tooltip.
        void ShowEmpty(Row row)
        {
            row.Source = -1;
            row.ItemId = 0;
            row.Index = 0;
            row.Active = false;
            row.Tip = null;
            row.Root.style.display = DisplayStyle.Flex;
            row.Icon.style.display = DisplayStyle.None;
            row.Name.style.display = DisplayStyle.None;
            row.Price.style.display = DisplayStyle.None;
            row.Qty.style.display = DisplayStyle.None;
            row.Subtotal.style.display = DisplayStyle.None;
        }

        // qty < 0 esconde a quantidade; subtotal < 0 esconde o subtotal (lista da loja não tem nenhum dos dois na compra).
        void Set(Row row, int source, uint itemId, ushort index, string name, bool identified, bool stackable, int qty,
            uint listPrice, uint finalPrice, long subtotal)
        {
            row.Source = source;
            row.ItemId = itemId;
            row.Index = index;
            row.Identified = identified;
            row.Active = true;
            // FR-11: tooltip com o nome; empilhável com quantidade mostra "nome: quantidade". Só refeito quando a linha muda.
            row.Tip = stackable && qty >= 0 ? name + ": " + qty : name;
            row.Root.style.display = DisplayStyle.Flex;
            row.Icon.style.display = DisplayStyle.Flex;
            row.Name.style.display = DisplayStyle.Flex;
            row.Name.text = name;
            row.Price.text = ShopFormat.Price(listPrice, finalPrice);

            // Quantidade: venda e carrinhos (FR-4). Nos carrinhos o preço à direita é o subtotal; nas listas, o preço (T4.6).
            row.Price.style.display = subtotal >= 0 ? DisplayStyle.None : DisplayStyle.Flex;
            row.Qty.style.display = qty >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (qty >= 0) row.Qty.text = qty.ToString();
            row.Subtotal.style.display = subtotal >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (subtotal >= 0) row.Subtotal.text = ShopFormat.Zeny(subtotal);

            if (_icons != null && _icons.TryGet(itemId, identified, out Sprite icon))
                row.Icon.style.backgroundImage = new StyleBackground(icon);
            else
                row.Icon.style.backgroundImage = StyleKeyword.None;
        }

        string FullName(uint itemId, bool identified, int refine) =>
            _items != null ? _items.FullName(itemId, identified, refine) : "#" + itemId;

        // A linha da posição, criada (clonada de ShopRow.uxml) só quando o pool ainda não chega lá.
        Row RowFor(int position)
        {
            while (_rows.Count <= position)
            {
                VisualElement root = _rowTree.CloneTree().Q(className: "shop-row");
                if (root == null) throw new InvalidOperationException("ShopRow.uxml sem a classe 'shop-row'.");
                var row = new Row
                {
                    Root = root,
                    Slot = root.Q("slot"),
                    Icon = root.Q("icon"),
                    Name = root.Q<Label>("item-name"),
                    Qty = root.Q<Label>("qty"),
                    Price = root.Q<Label>("price"),
                    Subtotal = root.Q<Label>("subtotal"),
                };
                // Nomes vêm dos dados do cliente: sem rich text.
                row.Name.enableRichText = false;
                // O mesmo fundo de slot do inventário; sem a imagem, o quadro simples do USS.
                if (_slotSprite != null && row.Slot != null)
                {
                    row.Slot.RemoveFromClassList("shop-row__slot--plain");
                    row.Slot.style.backgroundImage = new StyleBackground(_slotSprite);
                }
                WireGestures(row);
                _list.Add(root);
                _rows.Add(row);
            }
            return _rows[position];
        }

        // ---- gestos (FR-4, FR-5, FR-11): a vista só avisa; as regras de quantidade são do OwnNpcShop, via binder ----

        // Uma vez por linha do pool: os callbacks e o arrasto nascem com ela.
        void WireGestures(Row row)
        {
            row.Root.RegisterCallback<PointerEnterEvent>(evt => Hover(row, evt.position));
            row.Root.RegisterCallback<PointerMoveEvent>(evt => Hover(row, evt.position));
            row.Root.RegisterCallback<PointerLeaveEvent>(_ => Unhover(row));
            row.Root.RegisterCallback<PointerDownEvent>(evt => OnRowPress(row, evt));
            row.Root.RegisterCallback<ClickEvent>(evt => OnRowClick(row, evt));
            // Soltar fora da interface não faz nada (droppedOutside nulo).
            _root.Drag.MakeDraggable(row.Root, () => BeginDrag(row), null);
        }

        // Botão direito: com Alt na lista do jogador (venda) move a pilha inteira; sem Alt, abre a descrição.
        void OnRowPress(Row row, PointerDownEvent evt)
        {
            if (evt.button != 1 || !row.Active) return;
            if (evt.altKey && _role == ShopListRole.SellList) MoveRequested?.Invoke(row.Source, true);
            else DescriptionRequested?.Invoke(row.ItemId, row.Index);
        }

        void OnRowClick(Row row, ClickEvent evt)
        {
            if (evt.button != 0 || evt.clickCount != 2 || !row.Active) return;
            MoveRequested?.Invoke(row.Source, false);
        }

        (Sprite icon, object payload) BeginDrag(Row row)
        {
            if (!row.Active) return default;   // linha vazia: payload nulo, não arrasta
            _hovered = null;
            _tooltip?.Hide();
            row.Payload.Origin = _side;
            row.Payload.Index = row.Source;
            Sprite icon = null;
            _icons?.TryGet(row.ItemId, row.Identified, out icon);
            return (icon, row.Payload);
        }

        // Solta nesta janela: só vale o payload do outro lado (lista ↔ carrinho).
        bool AcceptsDrop(object payload) => payload is ShopDragPayload drag && drag.Origin != _side;

        void ReceiveDrop(object payload)
        {
            if (payload is ShopDragPayload drag) DropReceived?.Invoke(drag.Origin, drag.Index);
        }

        sealed class DropTarget : IUiDropTarget
        {
            readonly ShopListView _view;
            public DropTarget(ShopListView view) { _view = view; }
            public bool Accepts(object payload) => _view.AcceptsDrop(payload);
            public void Drop(object payload) => _view.ReceiveDrop(payload);
        }

        // ---- tooltip (FR-11) ----

        void Hover(Row row, Vector2 panelPosition)
        {
            if (!row.Active) return;
            _hovered = row;
            _pointer = panelPosition;
            _tooltip?.Show(row.Tip, _pointer);
        }

        void Unhover(Row row)
        {
            if (_hovered != row) return;
            _hovered = null;
            _tooltip?.Hide();
        }

        // A linha sob o ponteiro pode ter mudado de conteúdo ou sumido sem o ponteiro se mover.
        void UpdateTooltip()
        {
            if (_hovered == null || _tooltip == null) return;
            if (!_hovered.Active)
            {
                _hovered = null;
                _tooltip.Hide();
                return;
            }
            _tooltip.Show(_hovered.Tip, _pointer);
        }

        // A altura da lista é o número de linhas vezes a altura de uma linha; a barra de rolagem só aparece quando há o que rolar.
        void ApplyRows()
        {
            _shownRows = CurrentRows;
            float height = _shownRows * RowHeight;
            _list.style.height = height;
            _list.style.minHeight = height;
            _list.style.maxHeight = height;
        }
    }
}
