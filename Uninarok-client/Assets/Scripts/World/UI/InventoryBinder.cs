using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0026 FR-1, FR-6, FR-7, FR-9 a FR-16; PLAN-0026 4.7, 4.11 e 5. Liga a janela de inventário ao jogo (objeto da cena
    // Bootstrap): Alt+E e Ctrl+E abrem e fecham, os pedidos da vista vão ao OwnInventory e o LateUpdate mantém a vista em dia.
    // X, Esc e saída do mundo são os da base. A janela de identificação abre quando o servidor manda a lista, com o inventário
    // aberto ou não. A janela só nasce na primeira abertura: Root.Windows e Root.Skin só valem depois do
    // Awake do UiRoot. Thread principal.
    [DefaultExecutionOrder(972)]
    [DisallowMultipleComponent]
    public sealed class InventoryBinder : MonoBehaviour
    {
        const float DefaultXRatio = 0.55f, DefaultYRatio = 0.25f;   // em fração da tela; a posição lembrada vale mais
        const float DescriptionXRatio = 0.3f;                       // a descrição nasce à esquerda da janela
        const float IdentifyXRatio = 0.4f;
        const byte AmmoType = 10;                                   // tipo no fio (PLAN-0026 H9)

        public WorldBootstrap World;
        public UiWorldBinder Ui;          // ShortcutsAllowed (PLAN-0022 4.5)
        public UiRoot Root;               // Windows, Skin, Drag, Overlay e Dialogs
        public OwnInput Input;            // Actions: WorldInputActions
        public StyleSheet Style;          // Inventory.uss
        public InventorySkin Skin;        // Data/UI/InventorySkin.asset
        public VisualTreeAsset WindowTree;   // UI/Inventory/InventoryWindow.uxml
        public VisualTreeAsset SlotTree;     // UI/Inventory/InventorySlot.uxml
        public VisualTreeAsset DescriptionTree;       // UI/Inventory/ItemDescriptionWindow.uxml
        public VisualTreeAsset DescriptionLineTree;   // UI/Inventory/ItemDescriptionLine.uxml
        public VisualTreeAsset IdentifyTree;          // UI/Inventory/IdentifyWindow.uxml
        public VisualTreeAsset IdentifyRowTree;       // UI/Inventory/IdentifyRow.uxml

        // Fontes dos testes: no jogo vêm de World, Ui, Input, PlayerPrefs e Addressables.
        WorldSession _testSession;
        Func<bool> _testHotkeys;
        IInventoryPrefs _testPrefs;
        ItemDatabase _testItems;
        KeyBindings _testKeys;
        bool _testSources;

        AsyncOperationHandle<ItemDatabase> _itemLoad;
        ItemDatabase _items;
        ItemIconCache _icons;
        // Sessão à qual o Added está assinado: a do WorldBootstrap só existe depois do Start dele.
        WorldSession _listened;
        UiWindowManager _subscribedTo;
        InventoryWindowModel _model;
        InventoryView _view;
        ItemDescriptionWindow _description;   // FR-9; criada na primeira descrição
        IdentifyWindow _identify;             // FR-16; criada na primeira lista
        bool _destroyed;

        WorldSession Session => _testSources ? _testSession : World != null ? World.Session : null;
        KeyBindings Keys => _testSources ? _testKeys : World != null ? World.Keys : null;
        bool ShortcutsAllowed => _testSources ? _testHotkeys == null || _testHotkeys() : Ui != null && Ui.ShortcutsAllowed;
        /// <summary>A janela de inventário está aberta (minimizada conta).</summary>
        public bool IsOpen => _view != null && _view.Window.IsOpen;

        // Só para os testes, antes de ativar o componente: troca as fontes do jogo (sessão, atalhos, preferências, dados de item e
        // teclas) pelas dele. "action" já não é lido; sem "keys", vale o teclado real com as teclas padrão.
        internal void UseSources(WorldSession session, InputAction action, Func<bool> hotkeys, IInventoryPrefs prefs,
            ItemDatabase items, KeyBindings keys = null)
        {
            _testSources = true;
            _testSession = session;
            _testHotkeys = hotkeys;
            _testPrefs = prefs;
            _testItems = items;
            _testKeys = keys ?? new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());
        }

        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        internal InventoryView View => _view;
        internal InventoryWindowModel Model => _model;
        internal ItemDescriptionWindow Description => _description;
        internal IdentifyWindow Identify => _identify;

        void Start()
        {
            if (_testSources)
            {
                UseItems(_testItems);
                return;
            }

            _itemLoad = ItemDatabase.LoadAsync();
            _itemLoad.Completed += OnItemsLoaded;
        }

        void Update()
        {
            WorldSession session = Session;
            if (session != _listened) Listen(session);
            // SPEC-0024 FR-16: as duas ações (padrão Alt+E e Ctrl+E) vêm do KeyBindings; o casamento exato de Alt/Ctrl exclui o AltGr.
            KeyBindings keys = Keys;
            if (keys != null && ShortcutsAllowed && (keys.WasPressed(KeyActions.Inventory) || keys.WasPressed(KeyActions.InventoryAlt)))
                Toggle();
        }

        // Só redesenha se uma das versões mudou (InventoryView.Refresh).
        void LateUpdate()
        {
            if (IsOpen) _view.Refresh();
            _description?.RefreshIcons();
            RefreshIdentify();   // um item da lista sai ou é identificado sem IdentifyChanged
        }

        /// <summary>FR-1: abre a janela, ou fecha se já está aberta. Sem sessão, não abre.</summary>
        public void Toggle()
        {
            UiWindowManager windows = Root != null ? Root.Windows : null;
            if (windows == null) return;
            if (IsOpen)
            {
                windows.Close(_view.Window);
                return;
            }

            WorldSession session = Session;
            if (session == null) return;
            if (session != _listened) Listen(session);
            if (_view == null) CreateWindow(windows);

            _view.Refresh();
            windows.Open(_view.Window);
        }

        /// <summary>
        /// FR-9, FR-20: a descrição pedida pela barra, com o inventário fechado ou não. Vale a instância de menor índice (encaixes
        /// e identificação); sem nenhuma, o item é mostrado como identificado e sem encaixes. Antes dos dados de item, nada.
        /// </summary>
        public void ShowDescription(uint itemId)
        {
            WorldSession session = Session;
            if (session == null) return;

            int key = -(int)itemId;
            for (int index = OwnInventory.FirstIndex; index < OwnInventory.FirstIndex + OwnInventory.Capacity; index++)
            {
                if (!session.Inventory.TryGet((ushort)index, out var item) || item.ItemId != itemId) continue;
                Describe(key, in item);
                return;
            }

            ItemDescriptionWindow window = DescriptionWindow();
            window?.Toggle(key, itemId, true, 0, default, false);
        }

        /// <summary>
        /// SPEC-0027 FR-6: a descrição do item do índice (o vestido, pedido pela janela Equipamentos), com a mesma chave do
        /// inventário. Índice vazio ou sem sessão: nada.
        /// </summary>
        public void ShowDescriptionOf(ushort index)
        {
            WorldSession session = Session;
            if (session != null && session.Inventory.TryGet(index, out var item)) Describe(index, in item);
        }

        void Describe(int key, in InventoryItem item) =>DescriptionWindow()?.Toggle(key, item.ItemId, item.Identified, item.Refine,
            item.Cards, item.Equippable && item.Type != AmmoType);

        // Nulo: ainda sem painel ou sem dados de item.
        ItemDescriptionWindow DescriptionWindow()
        {
            UiWindowManager windows = Root != null ? Root.Windows : null;
            if (_description != null || windows == null || _items == null) return _description;

            Vector2 size = PanelSize();
            return _description = new ItemDescriptionWindow(windows, Root.Skin, Skin, Style, DescriptionTree,
                DescriptionLineTree, _items, _icons,
                new Vector2(DescriptionXRatio * size.x, DefaultYRatio * size.y));
        }

        // FR-16: sem mudança, o Refresh só compara. Sem painel ou sem dados de item, a lista espera por eles.
        void RefreshIdentify()
        {
            if (_identify == null)
            {
                UiWindowManager windows = Root != null ? Root.Windows : null;
                if (_listened == null || _listened.Inventory.IdentifyList == null || windows == null || _items == null) return;

                Vector2 size = PanelSize();
                _identify = new IdentifyWindow(windows, Root.Skin, Style, IdentifyTree, IdentifyRowTree,
                    _listened.Inventory, _items, _icons,
                    new Vector2(IdentifyXRatio * size.x, DefaultYRatio * size.y));
            }

            _identify.Refresh();
        }

        void CreateWindow(UiWindowManager windows)
        {
            _model = new InventoryWindowModel(_testSources ? _testPrefs : new PlayerPrefsInventoryPrefs());
            _view = new InventoryView(Root, Skin, Style, WindowTree, SlotTree, _icons, _items);
            _view.Bind(_model, _listened.Inventory, _listened.Status);
            _view.Activated += OnActivated;
            _view.DescriptionRequested += OnDescriptionRequested;
            _view.IdentifyRequested += OnIdentifyRequested;
            _view.FavoriteRequested += OnFavoriteRequested;
            _view.DroppedOnGround += OnDroppedOnGround;

            Vector2 size = PanelSize();
            windows.Add(_view.Window, new Vector2(DefaultXRatio * size.x, DefaultYRatio * size.y));
            windows.Closed += OnClosed;
            _subscribedTo = windows;
        }

        // O tamanho do painel em pixels de painel; antes do primeiro layout, o da tela.
        Vector2 PanelSize()
        {
            var panel = Root.HudLayer != null ? Root.HudLayer.panel : null;
            Vector2 size = panel != null ? panel.visualTree.layout.size : Vector2.zero;
            return size.x > 0f && size.y > 0f ? size : new Vector2(Screen.width, Screen.height);
        }

        // ---- sessão ----

        void Listen(WorldSession session)
        {
            Unlisten();
            _listened = session;
            if (session == null) return;
            session.Inventory.Added += OnAdded;
            session.Inventory.IdentifyChanged += RefreshIdentify;
            _view?.Bind(_model, session.Inventory, session.Status);
            _identify?.Bind(session.Inventory);
        }

        void Unlisten()
        {
            if (_listened != null)
            {
                _listened.Inventory.Added -= OnAdded;
                _listened.Inventory.IdentifyChanged -= RefreshIdentify;
            }
            _listened = null;
        }

        // FR-7: só o que chega com a janela aberta (minimizada conta) é novo, até ela fechar.
        void OnAdded(ushort index)
        {
            if (IsOpen) _model.MarkNew(index);
        }

        // Fechar por qualquer caminho (X, Esc, atalho, CloseAll ao sair do mundo).
        void OnClosed(UiWindow window)
        {
            if (_view != null && ReferenceEquals(window, _view.Window)) _model.ClearNew();
        }

        // ---- pedidos da vista ----

        void OnActivated(ushort index) => _listened?.Inventory.Activate(index);

        void OnDescriptionRequested(ushort index)
        {
            if (_listened != null && _listened.Inventory.TryGet(index, out var item)) Describe(index, in item);
        }

        void OnIdentifyRequested(ushort index) => _listened?.Inventory.Identify(index);

        void OnFavoriteRequested(ushort index, bool favorite) => _listened?.Inventory.SetFavorite(index, favorite);

        // FR-11, FR-12: travado não larga; uma unidade sai direto; pilha pergunta a quantidade.
        void OnDroppedOnGround(ushort index)
        {
            if (_model.DropLocked || _listened == null) return;
            OwnInventory inventory = _listened.Inventory;
            if (!inventory.TryGet(index, out var item)) return;
            if (item.Amount == 1)
            {
                inventory.Drop(index, 1);
                return;
            }

            uint itemId = item.ItemId;
            // A pilha pode ter mudado com a caixa aberta: vale o que está no índice na hora do OK.
            Root.Dialogs.Amount(item.Amount, amount =>
            {
                if (inventory.TryGet(index, out var current) && current.ItemId == itemId)
                    inventory.Drop(index, (ushort)Math.Min(amount, current.Amount));
            }, null);
        }

        // ---- dados de item (ONDA-1 §4) ----

        // Antes disso os slots ficam sem ícone e sem tooltip.
        void UseItems(ItemDatabase items)
        {
            if (items == null) return;
            _items = items;
            _icons = new ItemIconCache(items);
            _view?.SetData(_items, _icons);
        }

        void OnItemsLoaded(AsyncOperationHandle<ItemDatabase> load)
        {
            if (_destroyed) ReleaseItems();
            else if (load.Status == AsyncOperationStatus.Succeeded) UseItems(load.Result);
            else Debug.LogError("[Inventory] sem dados de item; a janela fica sem ícones e nomes: " + load.OperationException?.Message);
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
            if (_subscribedTo != null) _subscribedTo.Closed -= OnClosed;
            _description?.Dispose();
            _identify?.Dispose();
            _icons?.Dispose();
            // O que ainda está carregando é solto pelo próprio Completed.
            if (!_itemLoad.IsValid() || _itemLoad.IsDone) ReleaseItems();
        }
    }
}
