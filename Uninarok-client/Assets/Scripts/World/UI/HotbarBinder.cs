using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.SkillData;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0020 FR-1, FR-2, FR-7, FR-10, FR-11, FR-13; PLAN-0020 4.8, D5, D6; SPEC-0024 FR-16, FR-17, PLAN-0024 4.8. Liga a barra de
    // atalhos ao jogo (objeto da cena Bootstrap): as 36 teclas de texto usam os slots, F1 a F9 usam os nove primeiros
    // (SPEC-0022 FR-34), o F12 cicla a visibilidade (as teclas vêm de KeyBindings, remapeáveis) e o LateUpdate mantém o modelo e
    // a vista em dia. Fora do jogo os dois blocos ficam escondidos. A vista nasce no
    // Start: HudLayer, Overlay e Positions só valem depois do Awake do UiRoot. Thread principal.
    [DefaultExecutionOrder(975)]
    [DisallowMultipleComponent]
    public sealed class HotbarBinder : MonoBehaviour
    {
        public WorldBootstrap World;
        public UiWorldBinder Ui;          // ShortcutsAllowed, HotkeysAllowed, InGame (PLAN-0022 4.5)
        public UiRoot Root;               // Drag, HudLayer, Overlay, Positions, Skin (depois do Awake)
        public OwnInput Input;            // Actions: WorldInputActions (as teclas da barra já não saem dele)
        public StyleSheet Style;          // Hotbar.uss
        public VisualTreeAsset WindowTree;   // UI/Hotbar/Hotbar.uxml
        public VisualTreeAsset SlotTree;     // UI/Hotbar/HotbarSlot.uxml
        public HotbarSkin Skin;           // Data/UI/HotbarSkin.asset
        public SkillWindowBinder Skills;  // ShowDescription (FR-13)
        public InventoryBinder Inventory; // ShowDescription do item (SPEC-0026 FR-18)
        public Vector2 BarsDefaultRatio = new Vector2(0.5f, 0.88f);   // centro horizontal e base, em fração da tela
        public Vector2 ExtrasDefaultOffset = new Vector2(4f, 0f);     // à direita das barras, pixels de referência

        // Fontes dos testes: no jogo vêm de World e Input.
        WorldSession _testSession;
        SkillDatabase _testDb;
        ServerClock _testClock;
        KeyBindings _testKeys;
        IHotbarPrefs _testPrefs;
        bool _testSources;

        HotbarModel _model;
        HotbarView _view;
        SkillIconCache _icons;
        // Dados de item próprios do binder (ONDA-1 §4); nos testes não há carga.
        AsyncOperationHandle<ItemDatabase> _itemLoad;
        ItemIconCache _itemIcons;
        bool _placed, _destroyed;
        int _shownKeysVersion = -1;
        System.Func<int, string> _keyLabel;   // criado uma vez: o método de grupo alocaria a cada uso

        WorldSession Session => _testSources ? _testSession : World != null ? World.Session : null;
        SkillDatabase Db => _testSources ? _testDb : World != null ? World.SkillDb : null;
        ServerClock Clock => _testSources ? _testClock : World != null ? World.Clock : null;
        // SPEC-0024 FR-16: a instância única mora no WorldBootstrap; os testes trazem a deles.
        KeyBindings Keys => _testSources ? _testKeys : World != null ? World.Keys : null;
        bool InGame => Ui != null && Ui.InGame;
        bool ShortcutsAllowed => Ui != null && Ui.ShortcutsAllowed;
        bool HotkeysAllowed => Ui != null && Ui.HotkeysAllowed;

        // Só para os testes: troca as fontes do jogo (sessão, catálogo, relógio, teclas e preferências) pelas dele. Chamar antes de
        // ativar o componente; os ícones ficam de fora (não há catálogo de sprites no teste). "actions" já não é lido (as teclas
        // vêm de KeyBindings) e fica só para os testes que ainda o passam; sem "keys", vale o teclado real com as teclas padrão.
        internal void UseSources(WorldSession session, SkillDatabase db, ServerClock clock, InputActionAsset actions,
            IHotbarPrefs prefs, KeyBindings keys = null)
        {
            _testSources = true;
            _testSession = session;
            _testDb = db;
            _testClock = clock;
            _testKeys = keys ?? new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());
            _testPrefs = prefs;
        }

        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        internal HotbarModel Model => _model;
        internal HotbarView View => _view;

        // D5: as teclas são posições físicas; o índice do binding é o do slot. Só o ChatBinder ainda usa (sai na T5.7).
        internal static void MapKeys(InputAction action, KeyControl[] keys)
        {
            if (action == null) return;
            foreach (InputControl control in action.controls)
            {
                int index = action.GetBindingIndexForControl(control);
                if ((uint)index < (uint)keys.Length) keys[index] = control as KeyControl;
            }
        }

        void Start()
        {
            if (Root == null) return;
            _model = new HotbarModel(_testSources ? _testPrefs : new PlayerPrefsHotbarPrefs());
            if (!_testSources) _icons = new SkillIconCache();
            _view = new HotbarView(Root, Skin, Style, WindowTree, SlotTree, _icons, NameOf);
            _view.DescriptionRequested += OnDescriptionRequested;
            _view.ItemDescriptionRequested += OnItemDescriptionRequested;
            _keyLabel = KeyLabelOf;
            _view.KeyLabel = _keyLabel;
            _view.SetInGame(InGame);
            _view.Bind(_model);

            if (_testSources) return;
            _itemLoad = ItemDatabase.LoadAsync();
            _itemLoad.Completed += OnItemsLoaded;
        }

        // SPEC-0024 FR-16: o texto do tooltip do slot; os extras (índice 36 em diante) não têm tecla.
        string KeyLabelOf(int slot)
        {
            KeyBindings keys = Keys;
            return keys != null && (uint)slot < (uint)KeyActions.BarSlotCount ? keys.Label(KeyActions.BarSlot(slot)) : null;
        }

        void Update()
        {
            KeyBindings keys = Keys;
            if (_model == null || keys == null) return;
            // SPEC-0022 FR-33: o F12 vale digitando no chat; as letras e os números não.
            if (ShortcutsAllowed && keys.WasPressed(KeyActions.BarCycle)) _model.Cycle();
            if (!ShortcutsAllowed) return;

            // SPEC-0022 FR-34: F1 a F9 valem também digitando e no modo sempre focado; as teclas de texto não. O casamento de
            // Alt/Ctrl é exato em KeyBindings (D6: com Alt ou Ctrl a tecla é de outro atalho, FR-1).
            for (int i = 0; i < KeyActions.BarFunctionCount; i++)
                if (keys.WasPressed(KeyActions.BarFunction(i))) _model.Use(i);
            if (!HotkeysAllowed) return;
            for (int i = 0; i < KeyActions.BarSlotCount; i++)
                if (keys.WasPressed(KeyActions.BarSlot(i))) _model.Use(i);
        }

        void LateUpdate()
        {
            if (_view == null) return;
            _view.SetInGame(InGame);

            // FR-17: o tooltip aberto mostra a tecla antiga; fecha quando as teclas mudam.
            KeyBindings keys = Keys;
            if (keys != null && keys.Version != _shownKeysVersion)
            {
                _shownKeysVersion = keys.Version;
                _view.KeysChanged();
            }

            WorldSession session = Session;
            ServerClock clock = Clock;
            _view.Inventory = session?.Inventory;
            if (session != null && clock != null) _model.Sync(session, Db, clock.Now);
            // Só redesenha se a versão do modelo (F12, X, setas, slots, véus) ou a dos ícones mudou.
            _view.Refresh();

            if (!_placed) PlaceDefaults();
        }

        // FR-2, FR-11: as posições iniciais dependem do tamanho da área, que só existe depois do primeiro layout. A posição
        // lembrada vale mais (o UiDragMover decide).
        void PlaceDefaults()
        {
            Rect area = Root.HudLayer.layout;
            if (!(area.width > 0f && area.height > 0f)) return;   // NaN antes do layout

            Vector2 size = _view.BarsSize;
            var bars = new Vector2(BarsDefaultRatio.x * area.width - size.x * 0.5f, BarsDefaultRatio.y * area.height - size.y);
            _view.Place(bars, new Vector2(bars.x + size.x, bars.y) + ExtrasDefaultOffset);
            _placed = true;
        }

        string NameOf(int skillId)
        {
            SkillDatabase db = Db;
            return db != null ? db.DisplayName(skillId, SkillLanguage.PtBr) : string.Empty;
        }

        // Dono nulo: a descrição não fecha com a janela de skills (FR-13).
        void OnDescriptionRequested(int skillId)
        {
            if (Skills != null) Skills.ShowDescription(skillId, null);
        }

        void OnItemDescriptionRequested(uint itemId)
        {
            if (Inventory != null) Inventory.ShowDescription(itemId);
        }

        void OnItemsLoaded(AsyncOperationHandle<ItemDatabase> load)
        {
            if (_destroyed) ReleaseItems();
            else if (load.Status == AsyncOperationStatus.Succeeded)
            {
                _itemIcons = new ItemIconCache(load.Result);
                _view.SetData(load.Result, _itemIcons);
            }
            else Debug.LogError("[Hotbar] sem dados de item; os itens ficam sem ícone e nome: " + load.OperationException?.Message);
        }

        void ReleaseItems()
        {
            if (!_itemLoad.IsValid()) return;
            if (_itemLoad.Status == AsyncOperationStatus.Succeeded) _itemLoad.Result.Release();
            Addressables.Release(_itemLoad);
            _itemLoad = default;
        }

        void OnDestroy()
        {
            _destroyed = true;
            if (_view != null)
            {
                _view.DescriptionRequested -= OnDescriptionRequested;
                _view.ItemDescriptionRequested -= OnItemDescriptionRequested;
            }
            _icons?.Dispose();
            _itemIcons?.Dispose();
            // O que ainda está carregando é solto pelo próprio Completed.
            if (!_itemLoad.IsValid() || _itemLoad.IsDone) ReleaseItems();
        }
    }
}
