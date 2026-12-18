using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0029 FR-1, FR-2, FR-9, FR-12; PLAN-0029 4.8. Liga a loja de NPC à tela (objeto da cena Bootstrap): o Changed do
    // OwnNpcShop abre e fecha a escolha e as quatro janelas conforme o Stage, e os botões da escolha voltam ao modelo. Nenhuma
    // regra de quantidade ou de envio mora aqui. As vistas nascem na primeira vez: HudLayer, Windows, Skin e Positions só valem
    // depois do Awake do UiRoot; as janelas esperam também os dados de item (nomes e ícones). Thread principal.
    [DefaultExecutionOrder(973)]
    [DisallowMultipleComponent]
    public sealed class ShopBinder : MonoBehaviour
    {
        // Esc: depois dos diálogos (5) e antes das janelas (10), como o da conversa de NPC (PLAN-0029 4.8).
        const int EscapePriority = 9;
        // Posição padrão das janelas em fração da tela; a lembrada vale mais.
        const float ListXRatio = 0.05f, DealXRatio = 0.35f, WindowYRatio = 0.2f;

        public WorldBootstrap World;
        public UiWorldBinder Ui;
        public UiRoot Root;
        /// <summary>Descrição dos itens (FR-11), usada pelas ações da tarefa seguinte.</summary>
        public InventoryBinder Inventory;
        public ShopSkin Skin;
        /// <summary><c>UI/Shop/Shop.uss</c>.</summary>
        public StyleSheet Style;
        /// <summary><c>UI/Shop/ShopChoice.uxml</c>.</summary>
        public VisualTreeAsset ChoiceTree;
        /// <summary><c>UI/Shop/ShopListWindow.uxml</c>.</summary>
        public VisualTreeAsset ListTree;
        /// <summary><c>UI/Shop/ShopDealWindow.uxml</c>.</summary>
        public VisualTreeAsset DealTree;
        /// <summary><c>UI/Shop/ShopRow.uxml</c>.</summary>
        public VisualTreeAsset RowTree;

        // O que está na tela: nada, a escolha ou o par de janelas de compra ou de venda.
        enum Mode : byte { None, Choice, Buy, Sell }

        WorldSession _listened;
        UiWindowManager _subscribedTo;
        AsyncOperationHandle<ItemDatabase> _itemLoad;
        ItemDatabase _items;
        ItemIconCache _icons;
        bool _itemsDone;   // a carga terminou, com sucesso ou não: as janelas podem nascer
        ShopWindowModel _model;
        ShopChoiceView _choice;
        ShopListView _buyList, _buyDeal, _sellList, _sellDeal;
        HotbarTooltip _tooltip;
        Mode _mode;
        bool _applying;    // as aberturas e fechamentos daqui não são do jogador: Closed não cancela
        bool _destroyed;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Só para os testes, antes de ativar o componente: troca a sessão, os dados de item e as preferências do jogo.
        bool _testSources;
        WorldSession _testSession;
        ItemDatabase _testItems;
        IShopPrefs _testPrefs;

        internal void UseSources(WorldSession session, ItemDatabase items, IShopPrefs prefs)
        {
            _testSources = true;
            _testSession = session;
            _testItems = items;
            _testPrefs = prefs;
        }
#endif

        WorldSession CurrentSession
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (_testSources) return _testSession;
#endif
                return World != null ? World.Session : null;
            }
        }

        OwnNpcShop Shop => _listened?.Shop;

        internal ShopChoiceView Choice => _choice;
        internal ShopListView BuyList => _buyList;
        internal ShopListView BuyDeal => _buyDeal;
        internal ShopListView SellList => _sellList;
        internal ShopListView SellDeal => _sellDeal;
        internal ShopWindowModel Model => _model;

        void Start()
        {
            bool test = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            test = _testSources;
#endif
            if ((World == null && !test) || Root == null)
            {
                Debug.LogWarning("[Shop] binder da loja sem mundo ou sem raiz de UI: a loja não é mostrada");
                enabled = false;
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_testSources)
            {
                _items = _testItems;
                if (_items != null) _icons = new ItemIconCache(_items);
                _itemsDone = true;
                if (Ui != null) Ui.Escape.Register(EscapePriority, OnEscape);
                return;
            }
#endif
            _itemLoad = ItemDatabase.LoadAsync();
            _itemLoad.Completed += OnItemsLoaded;
            // A pilha não tem remoção: o registro é um só, e o tratador consulta o estado.
            if (Ui != null) Ui.Escape.Register(EscapePriority, OnEscape);
        }

        void Update()
        {
            WorldSession session = CurrentSession;
            if (session != _listened) Listen(session);
        }

        // As listas abertas se refazem só quando uma versão muda (ShopListView.Refresh); a janela que espera os dados de
        // item nasce aqui também, quando eles chegam.
        void LateUpdate()
        {
            Apply();
            if (_mode == Mode.None || _mode == Mode.Choice || _listened == null) return;

            Refresh(_buyList);
            Refresh(_buyDeal);
            Refresh(_sellList);
            Refresh(_sellDeal);
        }

        void Refresh(ShopListView view)
        {
            if (view != null && view.Window.IsOpen) view.Refresh(_listened);
        }

        void Listen(WorldSession session)
        {
            Unlisten();
            _listened = session;
            if (session == null) return;
            session.Shop.Changed += OnChanged;
            Apply();
        }

        void Unlisten()
        {
            if (_listened != null) _listened.Shop.Changed -= OnChanged;
            _listened = null;
        }

        void OnChanged() => Apply();

        // ---- modelo para as vistas ----

        Mode Desired()
        {
            OwnNpcShop shop = Shop;
            if (shop == null) return Mode.None;
            switch (shop.Stage)
            {
                case ShopStage.Choosing: return Mode.Choice;
                case ShopStage.Buying:
                case ShopStage.Selling:
                case ShopStage.Waiting: return shop.Selling ? Mode.Sell : Mode.Buy;
                default: return Mode.None;
            }
        }

        // Leva a tela ao modo do Stage; sem mudança, não faz nada. Escolha e janelas nunca ficam juntas.
        void Apply()
        {
            if (_applying || _destroyed) return;

            Mode wanted = Desired();
            if (wanted == _mode) return;
            // Janelas esperam os dados de item; a escolha só espera o painel.
            if (wanted != Mode.None && !CanBuild(wanted)) return;

            _applying = true;
            try
            {
                _mode = wanted;
                if (wanted == Mode.Choice) EnsureChoice();
                else if (wanted != Mode.None) EnsureWindows();

                _choice?.Show(wanted == Mode.Choice);
                Show(_buyList, wanted == Mode.Buy);
                Show(_buyDeal, wanted == Mode.Buy);
                Show(_sellList, wanted == Mode.Sell);
                Show(_sellDeal, wanted == Mode.Sell);
            }
            finally
            {
                _applying = false;
            }
        }

        bool CanBuild(Mode mode) => Root.HudLayer != null && Root.Windows != null && (mode == Mode.Choice || _itemsDone);

        void Show(ShopListView view, bool open)
        {
            if (view == null) return;
            if (open) Root.Windows.Open(view.Window);
            else Root.Windows.Close(view.Window);
        }

        // ---- vistas ----

        void EnsureChoice()
        {
            if (_choice != null) return;

            _choice = new ShopChoiceView(Root.HudLayer, Root.Positions, Skin, Style, ChoiceTree);
            _choice.BuyClicked += () => Shop?.ChooseBuy();
            _choice.SellClicked += () => Shop?.ChooseSell();
            _choice.CancelClicked += () => Shop?.Cancel();
        }

        void EnsureWindows()
        {
            if (_buyList != null) return;

            IShopPrefs prefs = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_testSources) prefs = _testPrefs;
#endif
            _model = new ShopWindowModel(prefs ?? new PlayerPrefsShopPrefs());
            _tooltip = CreateTooltip();

            _buyList = CreateList(ShopListRole.BuyList, ListXRatio);
            _buyDeal = CreateList(ShopListRole.BuyDeal, DealXRatio);
            _sellList = CreateList(ShopListRole.SellList, ListXRatio);
            _sellDeal = CreateList(ShopListRole.SellDeal, DealXRatio);

            UiWindowManager windows = Root.Windows;
            windows.Closed += OnWindowClosed;
            _subscribedTo = windows;

            foreach (ShopListView view in new[] { _buyList, _buyDeal, _sellList, _sellDeal })
            {
                ShopListView captured = view;
                view.MoveRequested += (source, alt) => OnMove(captured.Side, source, alt);
                view.DropReceived += (origin, source) => OnMove(origin, source, false);
                view.DescriptionRequested += (itemId, index) => OnDescription(captured, itemId, index);
                if (view.IsDeal)
                {
                    view.OkClicked += () => Shop?.Confirm();
                    view.CancelClicked += () => Shop?.Cancel();
                }
            }
        }

        // ---- gestos (FR-4, FR-5, FR-11) ----

        // Move da lista para o carrinho (origem List) ou de volta (origem Cart). A quantidade é decidida pelo modelo
        // (PlanAdd/PlanRemove); aqui só se executa o plano. wholeStack = opção lembrada ou Alt+botão direito (D6).
        void OnMove(ShopSide origin, int source, bool alt)
        {
            OwnNpcShop shop = Shop;
            if (shop == null || _model == null || (shop.Stage != ShopStage.Buying && shop.Stage != ShopStage.Selling)) return;

            bool wholeStack = _model.SellWholeStack || alt;
            bool add = origin == ShopSide.List;
            ShopMove move = add ? shop.PlanAdd(source, wholeStack) : shop.PlanRemove(source, wholeStack);
            switch (move.Kind)
            {
                case ShopMoveKind.Direct:
                    Execute(shop, add, source, move.Initial);
                    break;
                case ShopMoveKind.Ask:
                    AskAmount(shop, add, source, move);
                    break;
            }
        }

        static bool Execute(OwnNpcShop shop, bool add, int source, int amount) =>
            add ? shop.Add(source, amount) : shop.Remove(source, amount);

        // A chave do item na posição: compra, o id; venda, o índice do inventário; carrinho, a chave da linha.
        static bool TryKey(OwnNpcShop shop, bool add, int source, out uint key)
        {
            key = 0;
            if (add)
            {
                if (shop.Stage == ShopStage.Buying)
                {
                    if ((uint)source >= (uint)shop.Offers.Count) return false;
                    key = shop.Offers[source].ItemId;
                    return true;
                }
                if ((uint)source >= (uint)shop.SellOffers.Count) return false;
                key = shop.SellOffers[source].Index;
                return true;
            }
            if ((uint)source >= (uint)shop.Cart.Count) return false;
            key = shop.Cart[source].Key;
            return true;
        }

        // Acha de novo a posição do mesmo item (a lista pode ter mudado com a caixa aberta, como o Drop do 0026).
        static int Find(OwnNpcShop shop, bool add, uint key)
        {
            if (add)
            {
                if (shop.Stage == ShopStage.Buying)
                {
                    for (int i = 0; i < shop.Offers.Count; i++)
                        if (shop.Offers[i].ItemId == key) return i;
                    return -1;
                }
                for (int i = 0; i < shop.SellOffers.Count; i++)
                    if (shop.SellOffers[i].Index == key) return i;
                return -1;
            }
            for (int i = 0; i < shop.Cart.Count; i++)
                if (shop.Cart[i].Key == key) return i;
            return -1;
        }

        void AskAmount(OwnNpcShop shop, bool add, int source, ShopMove move)
        {
            if (Root.Dialogs == null || !TryKey(shop, add, source, out uint key)) return;

            string name = NameAt(shop, add, source);
            Root.Dialogs.Amount(move.Max, amount =>
            {
                OwnNpcShop current = Shop;
                if (current == null || (current.Stage != ShopStage.Buying && current.Stage != ShopStage.Selling)) return;
                int now = Find(current, add, key);
                if (now >= 0) Execute(current, add, now, amount);
            }, null, move.Initial, name, false);   // FR-4: o nome do item no lugar do título, só o OK (Esc cancela)
        }

        // Nome completo do item da posição, para a caixa de quantidade; sem os dados de item, "#id".
        string NameAt(OwnNpcShop shop, bool add, int source)
        {
            uint itemId = 0;
            bool identified = true;
            int refine = 0;
            ushort index = 0;
            if (add && shop.Stage == ShopStage.Buying) itemId = shop.Offers[source].ItemId;
            else if (add) index = shop.SellOffers[source].Index;
            else
            {
                ShopLine line = shop.Cart[source];
                itemId = line.ItemId;
                if (shop.Selling) index = (ushort)line.Key;
            }
            if (index != 0 && _listened != null && _listened.Inventory.TryGet(index, out InventoryItem item))
            {
                itemId = item.ItemId;
                identified = item.Identified;
                refine = item.Refine;
            }
            return _items != null ? _items.FullName(itemId, identified, refine) : "#" + itemId;
        }

        // FR-11: botão direito abre a descrição como o inventário; venda pelo índice, compra pelo id.
        void OnDescription(ShopListView view, uint itemId, ushort index)
        {
            if (Inventory == null) return;
            if (view.IsSelling) Inventory.ShowDescriptionOf(index);
            else Inventory.ShowDescription(itemId);
        }

        ShopListView CreateList(ShopListRole role, float xRatio)
        {
            bool deal = role == ShopListRole.BuyDeal || role == ShopListRole.SellDeal;
            var view = new ShopListView(Root, role, _model, Skin, Style, deal ? DealTree : ListTree, RowTree, _items, _icons);
            view.SetTooltip(_tooltip);
            Vector2 size = PanelSize();
            Root.Windows.Add(view.Window, new Vector2(xRatio * size.x, WindowYRatio * size.y));
            return view;
        }

        // Mesmo desenho do tooltip da barra e do inventário; o rótulo nasce em código porque a loja não instancia o
        // HotbarTooltip.uxml (o estilo vem do Shop.uss). Vive na camada acima das janelas.
        HotbarTooltip CreateTooltip()
        {
            var label = new Label { name = "hotbar-tooltip", pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList("hotbar-tooltip");
            if (Style != null) label.styleSheets.Add(Style);
            return new HotbarTooltip(label, Root.Overlay);
        }

        // O tamanho do painel em pixels de painel; antes do primeiro layout, o da tela.
        Vector2 PanelSize()
        {
            var panel = Root.HudLayer != null ? Root.HudLayer.panel : null;
            Vector2 size = panel != null ? panel.visualTree.layout.size : Vector2.zero;
            return size.x > 0f && size.y > 0f ? size : new Vector2(Screen.width, Screen.height);
        }

        // ---- fechar pelo jogador ----

        // FR-9: X, Esc (a pilha de janelas) ou CloseAll numa janela da loja cancela a loja inteira, sem enviar nada.
        void OnWindowClosed(UiWindow window)
        {
            if (_applying || !IsShopWindow(window)) return;

            OwnNpcShop shop = Shop;
            if (shop == null) return;
            if (shop.Stage == ShopStage.Waiting)
            {
                // Aguardando o resultado, a loja ignora o cancelamento: a janela volta (só o resultado a fecha).
                _applying = true;
                try { Root.Windows.Open(window); }
                finally { _applying = false; }
                return;
            }

            // Cancel dispara o Changed, que fecha as outras janelas (Apply, com a guarda de reentrada).
            shop.Cancel();
        }

        bool IsShopWindow(UiWindow window) =>
            window != null && (ReferenceEquals(window, _buyList?.Window) || ReferenceEquals(window, _buyDeal?.Window)
                || ReferenceEquals(window, _sellList?.Window) || ReferenceEquals(window, _sellDeal?.Window));

        // Prioridade 9: a escolha não é janela; consome o Esc só enquanto ela está na tela (FR-9).
        bool OnEscape()
        {
            OwnNpcShop shop = Shop;
            if (shop == null || shop.Stage != ShopStage.Choosing) return false;
            shop.Cancel();
            return true;
        }

        // ---- dados de item ----

        void OnItemsLoaded(AsyncOperationHandle<ItemDatabase> load)
        {
            if (_destroyed)
            {
                ReleaseItems();
                return;
            }

            if (load.Status == AsyncOperationStatus.Succeeded)
            {
                _items = load.Result;
                _icons = new ItemIconCache(_items);
            }
            else Debug.LogError("[Shop] sem dados de item; as janelas ficam sem ícones e nomes: " + load.OperationException?.Message);
            _itemsDone = true;
            Apply();
        }

        void ReleaseItems()
        {
            _items = null;
            if (!_itemLoad.IsValid()) return;
            if (_itemLoad.Status == AsyncOperationStatus.Succeeded) _itemLoad.Result.Release();
            Addressables.Release(_itemLoad);
            _itemLoad = default;
        }

        void OnDestroy()
        {
            _destroyed = true;
            Unlisten();
            if (_subscribedTo != null) _subscribedTo.Closed -= OnWindowClosed;
            _choice?.Box.RemoveFromHierarchy();
            _tooltip?.Label.RemoveFromHierarchy();
            _icons?.Dispose();
            // O que ainda está carregando é solto pelo próprio Completed.
            if (!_itemLoad.IsValid() || _itemLoad.IsDone) ReleaseItems();
        }
    }
}
