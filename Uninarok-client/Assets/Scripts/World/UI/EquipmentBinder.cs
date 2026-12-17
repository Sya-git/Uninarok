using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Units;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-1, FR-5, FR-6, FR-10 a FR-12; PLAN-0027 4.6. Liga a janela Equipamentos ao jogo (objeto da cena Bootstrap):
    // Alt+Q abre e fecha, os pedidos da vista vão ao OwnInventory, ao OwnAttributes e à descrição do inventário, e o LateUpdate mantém a vista e o
    // retrato em dia. Aba e minimizado são da vista e do modelo. A janela só nasce na primeira abertura: Root.Windows só vale
    // depois do Awake do UiRoot. Thread principal.
    [DefaultExecutionOrder(973)]
    [DisallowMultipleComponent]
    public sealed class EquipmentBinder : MonoBehaviour
    {
        const string PortraitLayer = "UiPortrait";
        const float DefaultXRatio = 0.2f, DefaultYRatio = 0.25f;   // em fração da tela; a posição lembrada vale mais

        public WorldBootstrap World;
        public UiWorldBinder Ui;          // ShortcutsAllowed
        public UiRoot Root;
        public OwnInput Input;
        public InventoryBinder Inventory; // descrição do item vestido
        public StyleSheet Style;          // Equipment.uss
        public EquipmentSkin Skin;        // Data/UI/EquipmentSkin.asset
        public EquipBonusSkin BonusSkin;  // Data/UI/EquipBonusSkin.asset
        public VisualTreeAsset WindowTree, BonusTree;

        // Fontes dos testes: no jogo vêm de World, Ui, Input, PlayerPrefs e Addressables.
        WorldSession _testSession;
        Func<bool> _testHotkeys;
        IEquipmentPrefs _testPrefs;
        ItemDatabase _testItems;
        KeyBindings _testKeys;
        bool _testSources;
        EquipmentPortrait _testPortrait;

        AsyncOperationHandle<ItemDatabase> _itemLoad;
        ItemDatabase _items;
        ItemIconCache _icons;
        WorldSession _bound;              // a sessão que a vista mostra
        UiWindowManager _subscribedTo;
        EquipmentWindowModel _model;
        EquipmentView _view;
        EquipBonusView _bonusView;        // FR-12; criada no primeiro clique do botão
        EquipmentPortrait _portrait;     // FR-5; criado quando há carregador de unidades (depois dos assets)
        bool _portraitOpen;
        UnitLook _portraitLook;
        bool _portraitHasLook;
        bool _layerWarned;
        bool _destroyed;

        WorldSession Session => _testSources ? _testSession : World != null ? World.Session : null;
        KeyBindings Keys => _testSources ? _testKeys : World != null ? World.Keys : null;
        bool ShortcutsAllowed => _testSources ? _testHotkeys == null || _testHotkeys() : Ui != null && Ui.ShortcutsAllowed;
        bool IsOpen => _view != null && _view.Window.IsOpen;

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

        // SPEC-0024 FR-16: a tecla vem do KeyBindings (remapeável); o casamento exato de Alt/Ctrl já exclui o AltGr.
        void Update()
        {
            KeyBindings keys = Keys;
            if (keys != null && ShortcutsAllowed && keys.WasPressed(KeyActions.Equipment)) ToggleWindow();
        }

        // Só redesenha se uma das versões mudou (EquipmentView.Refresh).
        void LateUpdate()
        {
            if (!IsOpen) return;
            WorldSession session = Session;
            if (session == null) return;
            if (session != _bound) Bind(session);
            _view.Refresh();
            UpdatePortrait();
        }

        /// <summary>Abre a janela, ou fecha se já está aberta (FR-1). Sem sessão, não abre.</summary>
        public void ToggleWindow()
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
            if (_view == null) CreateWindow(windows);
            if (session != _bound) Bind(session);

            _view.Refresh();
            windows.Open(_view.Window);
            UpdatePortrait();
        }

        void CreateWindow(UiWindowManager windows)
        {
            _view = new EquipmentView(Root, Skin, Style, WindowTree, _icons, _items);
            _view.UnequipRequested += OnUnequipRequested;
            _view.DescriptionRequested += OnDescriptionRequested;
            _view.EquipRequested += OnEquipRequested;
            _view.ShowEquipChanged += OnShowEquipChanged;
            _view.BonusClicked += OnBonusClicked;

            var panel = Root.HudLayer != null ? Root.HudLayer.panel : null;
            Vector2 size = panel != null ? panel.visualTree.layout.size : Vector2.zero;
            if (!(size.x > 0f && size.y > 0f)) size = new Vector2(Screen.width, Screen.height);   // antes do primeiro layout
            windows.Add(_view.Window, new Vector2(DefaultXRatio * size.x, DefaultYRatio * size.y));
            windows.Closed += OnClosed;
            _subscribedTo = windows;
        }

        // Modelo novo por sessão: a versão lida de um inventário não vale para o outro. A aba e o minimizado vêm das preferências.
        void Bind(WorldSession session)
        {
            _bound = session;
            _model = new EquipmentWindowModel(_testSources ? _testPrefs : new PlayerPrefsEquipmentPrefs());
            _view.Bind(_model, session.Inventory, session.Attributes);
        }

        // Fechar por qualquer caminho (X, Esc, atalho, CloseAll ao sair do mundo) libera a câmera e a textura do retrato.
        void OnClosed(UiWindow window)
        {
            if (_view != null && ReferenceEquals(window, _view.Window)) ClosePortrait();
        }

        // ---- pedidos da vista ----

        void OnUnequipRequested(ushort index) => _bound?.Inventory.Unequip(index);

        void OnEquipRequested(ushort index, EquipSlot slot) => _bound?.Inventory.Equip(index, EquipSlots.Mask(slot));

        void OnDescriptionRequested(ushort index)
        {
            if (Inventory != null) Inventory.ShowDescriptionOf(index);
        }

        void OnShowEquipChanged(bool value) => _bound?.Attributes.SetShowEquip(value);

        // Abre a janela Bônus de Equip, ou fecha se já está aberta (FR-12). Só vale com a Equipamentos aberta (o botão fica nela).
        void OnBonusClicked()
        {
            UiWindowManager windows = Root != null ? Root.Windows : null;
            if (windows == null || !IsOpen) return;
            if (_bonusView == null) CreateBonusWindow(windows);
            if (_bonusView.Window.IsOpen) windows.Close(_bonusView.Window);
            else windows.Open(_bonusView.Window);
        }

        // Criada uma vez, na primeira abertura: o gerenciador não tira janela (um segundo id igual lançaria erro). Nasce à direita da Equipamentos.
        void CreateBonusWindow(UiWindowManager windows)
        {
            _bonusView = new EquipBonusView(Root, BonusSkin, Root.Skin, Style, BonusTree, new PlayerPrefsEquipBonusPrefs());
            Rect equipment = _view.Window.layout;
            windows.Add(_bonusView.Window, new Vector2(equipment.xMax, equipment.y));
        }

        // ---- retrato (FR-5) ----

        // Nasce quando há carregador (WorldPresenter já com assets); antes disso a área fica vazia.
        EquipmentPortrait Portrait()
        {
            if (_testPortrait != null) return _testPortrait;
            if (_portrait != null) return _portrait;
            UnitLoader loader = World != null && World.Presenter != null ? World.Presenter.Loader : null;
            if (loader == null) return null;
            int layer = LayerMask.NameToLayer(PortraitLayer);
            if (layer < 0)
            {
                if (!_layerWarned) Debug.LogWarning("EquipmentBinder: a camada '" + PortraitLayer + "' não existe; a janela fica sem o personagem.");
                _layerWarned = true;
                return null;
            }
            _portrait = new EquipmentPortrait(loader, World.UnitMaterial, layer);
            return _portrait;
        }

        // A aparência do personagem próprio; falso sem personagem ou com aparência invisível (a área fica vazia).
        bool TryOwnLook(out UnitLook look)
        {
            look = default;
            WorldModel model = _bound != null ? _bound.Model : null;
            if (model == null || model.OwnId == 0 || !model.TryGetSlot(model.OwnId, out int slot)) return false;
            ref readonly Entity entity = ref model[slot];
            if (EntityLookMapping.IsInvisible(in entity.Look)) return false;
            look = EntityLookMapping.ToUnitLook(EntityKind.Player, in entity.Look);
            return true;
        }

        // Com a janela aberta: abre o retrato, troca a aparência só quando muda e anda a cópia.
        void UpdatePortrait()
        {
            EquipmentPortrait portrait = Portrait();
            if (portrait == null) return;
            if (!TryOwnLook(out UnitLook look))
            {
                ClosePortrait();
                return;
            }
            if (!_portraitOpen)
            {
                portrait.Open(_view.PortraitImage);
                _portraitOpen = true;
                _portraitHasLook = false;
            }
            if (!_portraitHasLook || look != _portraitLook)
            {
                portrait.SetLook(in look);
                _portraitLook = look;
                _portraitHasLook = true;
            }
            portrait.Tick(Time.unscaledDeltaTime);
        }

        void ClosePortrait()
        {
            if (!_portraitOpen) return;
            _portraitOpen = false;
            (_testPortrait ?? _portrait)?.Close();
        }

        // ---- dados de item (ONDA-1 §4) ----

        // Antes disso os slots ficam vazios.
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
            else Debug.LogError("[Equipment] sem dados de item; a janela fica sem ícones e nomes: " + load.OperationException?.Message);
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
            if (_subscribedTo != null) _subscribedTo.Closed -= OnClosed;
            ClosePortrait();
            _bonusView?.Dispose();
            _portrait?.Dispose();
            _icons?.Dispose();
            // O que ainda está carregando é solto pelo próprio Completed.
            if (!_itemLoad.IsValid() || _itemLoad.IsDone) ReleaseItems();
        }

        // ---- para os testes ----

        // Antes de ativar o componente: troca as fontes do jogo (sessão, atalhos, preferências, dados de item e teclas). "action" já
        // não é lido; sem "keys", vale o teclado real com as teclas padrão.
        internal void UseSources(WorldSession session, InputAction action, Func<bool> hotkeys, IEquipmentPrefs prefs,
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

        // O retrato pronto (com o carregador do teste), no lugar do que o jogo cria com o WorldPresenter.
        internal void UsePortrait(EquipmentPortrait portrait) => _testPortrait = portrait;

        internal EquipmentView View => _view;
        internal EquipmentWindowModel Model => _model;
    }
}
