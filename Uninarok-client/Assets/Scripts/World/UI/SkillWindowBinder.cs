using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Uninarok.SkillData;
using Uninarok.Units;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0019 FR-1, FR-3; PLAN-0019 4.6. Liga a janela de skills ao jogo (objeto da cena Bootstrap): o Alt+S abre e fecha,
    // fechar por qualquer caminho descarta os pendentes e o LateUpdate mantém o modelo e a vista em dia. A janela só nasce na
    // primeira abertura: Root.Windows e Root.Skin só valem depois do Awake do UiRoot.
    [DefaultExecutionOrder(970)]
    [DisallowMultipleComponent]
    public sealed class SkillWindowBinder : MonoBehaviour
    {
        const string PortraitLayer = "UiPortrait";

        public WorldBootstrap World;
        public UiWorldBinder Ui;          // ShortcutsAllowed (PLAN-0022 4.5)
        public UiRoot Root;               // Windows e Skin (PLAN-0018 4.1)
        public OwnInput Input;            // Actions: WorldInputActions
        public StyleSheet Style;          // SkillWindow.uss
        public SkillWindowSkin SkillSkin; // Data/UI/SkillWindowSkin.asset
        public VisualTreeAsset WindowTree;   // SkillWindow.uxml
        public VisualTreeAsset CellTree;     // SkillCell.uxml
        public VisualTreeAsset RowTree;      // SkillRow.uxml
        public VisualTreeAsset DescriptionTree;       // SkillDescriptionWindow.uxml
        public VisualTreeAsset DescriptionLineTree;   // SkillDescriptionLine.uxml
        public VisualTreeAsset CastTree;              // SkillCastWindow.uxml
        public VisualTreeAsset CastRowTree;           // SkillCastRow.uxml
        public Vector2 DefaultPositionRatio = new Vector2(0.25f, 0.32f);   // em fração da tela
        public SkillDescriptionAsset Descriptions;   // Data/Skills/SkillDescriptions.asset (PLAN-0019 4.10)

        // Fontes dos testes: no jogo vêm de World, Root, Ui e Input.
        WorldSession _testSession;
        SkillDatabase _testDb;
        ServerClock _testClock;
        UiWindowManager _testWindows;
        UiSkin _testSkin;
        Func<bool> _testHotkeys;
        ISkillLevelStore _testStore;
        KeyBindings _testKeys;
        bool _testSources;
        SkillWindowPortrait _testPortrait;
        bool _testModeStore;

        PlayerPrefsSkillWindowModeStore _modeStore;   // FR-9: o modo grade/lista lembrado
        UiWindowManager _subscribedTo;
        SkillWindowModel _model;
        SkillWindowView _view;
        SkillIconCache _icons;
        int _syncedCharacter;
        bool _syncedReceived;
        SkillDescriptionWindow _description;   // FR-10; criada na primeira abertura
        SkillWindowPortrait _portrait;   // FR-8; criado quando há carregador de unidades (depois dos assets)
        bool _portraitOpen;
        UnitLook _portraitLook;
        bool _portraitHasLook;
        int _hoverChangesSeen;
        bool _layerWarned;

        WorldSession Session => _testSources ? _testSession : World != null ? World.Session : null;
        SkillDatabase Db => _testSources ? _testDb : World != null ? World.SkillDb : null;
        ServerClock Clock => _testSources ? _testClock : World != null ? World.Clock : null;
        UiWindowManager Windows => _testSources ? _testWindows : Root != null ? Root.Windows : null;
        KeyBindings Keys => _testSources ? _testKeys : World != null ? World.Keys : null;
        bool ShortcutsAllowed => _testSources ? _testHotkeys == null || _testHotkeys() : Ui != null && Ui.ShortcutsAllowed;

        public bool IsOpen => _view != null && _view.Window.IsOpen;

        // Só para os testes: troca as fontes do jogo (sessão, catálogo, relógio, gerenciador de janelas, skin, atalhos e teclas) por
        // as dele. Chamar antes de ativar o componente; os ícones ficam de fora (não há catálogo de sprites no teste). "action" já
        // não é lido; sem "keys", vale o teclado real com as teclas padrão.
        internal void UseSources(WorldSession session, SkillDatabase db, ServerClock clock, UiWindowManager windows, UiSkin skin,
            InputAction action, Func<bool> hotkeys, ISkillLevelStore store, KeyBindings keys = null)
        {
            _testKeys = keys ?? new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());
            _testSources = true;
            _testSession = session;
            _testDb = db;
            _testClock = clock;
            _testWindows = windows;
            _testSkin = skin;
            _testHotkeys = hotkeys;
            _testStore = store;
        }

        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        // Só para os testes: liga o PlayerPrefs do modo grade/lista (FR-9). Sem isto, com as fontes dos testes o modo não é lido nem gravado,
        // para o valor do computador de quem roda os testes não entrar neles.
        internal void UseModeStore() => _testModeStore = true;

        // Só para os testes: o portrait pronto (com o carregador do teste), no lugar do que o jogo cria com o WorldPresenter.
        internal void UsePortrait(SkillWindowPortrait portrait) => _testPortrait = portrait;

        internal SkillDescriptionWindow DescriptionWindow => _description;
        internal SkillWindowModel Model => _model;
        internal SkillWindowView View => _view;

        // SPEC-0024 FR-16: a tecla vem do KeyBindings (remapeável); o casamento exato de Alt/Ctrl já exclui o AltGr.
        void Update()
        {
            KeyBindings keys = Keys;
            if (keys != null && ShortcutsAllowed && keys.WasPressed(KeyActions.Skills)) Toggle();
        }

        /// <summary>FR-1: abre a janela, ou fecha se já está aberta. Sem sessão ou catálogo de skills carregados, não abre.</summary>
        public void Toggle()
        {
            UiWindowManager windows = Windows;
            if (windows == null) return;
            if (IsOpen)
            {
                windows.Close(_view.Window);
                return;
            }

            WorldSession session = Session;
            SkillDatabase db = Db;
            if (session == null || db == null) return;
            if (_view == null) CreateWindow(windows);

            _model.Sync(session, db, Clock.Now);
            _view.Refresh();
            if (_modeStore != null) _view.Mode = _modeStore.Load();   // FR-9: reabre no modo lembrado
            _view.ShowTab(_model.CurrentClassTab);
            windows.Open(_view.Window);
            _hoverChangesSeen = _model.HoverChanges;
            _portraitOpen = false;
            if (_view.Mode == SkillWindowMode.Grid) UpdatePortrait();   // o personagem só aparece na grade (FR-9, D28)
        }

        void CreateWindow(UiWindowManager windows)
        {
            _model = new SkillWindowModel(_testSources ? _testStore : new PlayerPrefsSkillLevelStore());
            if (!_testSources) _icons = new SkillIconCache();
            UiSkin skin = _testSources ? _testSkin : Root.Skin;
            _view = new SkillWindowView(skin, SkillSkin, Style, WindowTree, CellTree, RowTree, _icons, NameOf, Root != null ? Root.Drag : null);
            _view.Bind(_model);
            if (!_testSources || _testModeStore) _modeStore = new PlayerPrefsSkillWindowModeStore();

            _view.Window.ShowMinimize = true;   // FR-9: o minimizar da base alterna grade e lista
            _view.Window.MinimizeClicked += OnMinimize;
            _view.SkillRightClicked += OnSkillRightClicked;   // FR-10: o botão direito abre a descrição, sem somar pendente

            Vector2 size = PanelSize();
            windows.Add(_view.Window, new Vector2(DefaultPositionRatio.x * size.x, DefaultPositionRatio.y * size.y));
            windows.Closed += OnClosed;
            _subscribedTo = windows;
        }

        // FR-9: alterna grade e lista e grava o modo. O canto superior esquerdo fica no lugar (a base reaplica o Clamp com o tamanho novo);
        // pendentes e hover são do modelo e não mudam. O personagem fecha na lista e reabre na grade.
        void OnMinimize()
        {
            if (_view == null) return;
            SkillWindowMode mode = _view.Mode == SkillWindowMode.Grid ? SkillWindowMode.List : SkillWindowMode.Grid;
            _view.Mode = mode;
            _modeStore?.Save(mode);
            if (mode == SkillWindowMode.List) ClosePortrait();
            else if (IsOpen) UpdatePortrait();
        }

        void OnSkillRightClicked(int skillId) => ShowDescription(skillId, _view.Window);

        /// <summary>
        /// FR-10: abre a janela de descrição da skill, ou troca o conteúdo se já está aberta. <paramref name="owner"/> é a janela que a
        /// pediu (fecha junto com ela); nulo, como na barra de atalhos (SPEC-0020), não fecha com ninguém. Sem catálogo ou gerenciador, nada.
        /// </summary>
        public void ShowDescription(int skillId, UiWindow owner)
        {
            UiWindowManager windows = Windows;
            if (windows == null || Db == null) return;
            if (_description == null)
            {
                Vector2 size = PanelSize();
                Vector2 at = new Vector2(DefaultPositionRatio.x * size.x + 430f, DefaultPositionRatio.y * size.y);
                UiSkin skin = _testSources ? _testSkin : Root.Skin;
                _description = new SkillDescriptionWindow(windows, skin, SkillSkin, Style, DescriptionTree, DescriptionLineTree, CastTree,
                    CastRowTree, new SkillDescriptions(Descriptions), Db, NameOf, at, at + new Vector2(20f, 40f));
            }
            _description.Show(skillId, owner);
        }

        // O tamanho do painel em pixels de painel; antes de o painel existir, o da tela.
        Vector2 PanelSize()
        {
            var panel = Root != null && Root.HudLayer != null ? Root.HudLayer.panel : null;
            Vector2 size = panel != null ? panel.visualTree.layout.size : Vector2.zero;
            return size.x > 0f && size.y > 0f ? size : new Vector2(Screen.width, Screen.height);
        }

        string NameOf(int skillId)
        {
            SkillDatabase db = Db;
            return db != null ? db.DisplayName(skillId, SkillLanguage.PtBr) : string.Empty;
        }

        // FR-3: fechar por qualquer caminho (X, Esc, Alt+S, CloseAll ao sair do jogo) descarta os pendentes e não envia nada.
        void OnClosed(UiWindow window)
        {
            if (_view == null || !ReferenceEquals(window, _view.Window)) return;
            _model.ResetPending();
            _model.ClearHover();
            _view.Refresh();
            ClosePortrait();
        }

        internal void LateUpdate()
        {
            if (_model == null) return;
            WorldSession session = Session;
            SkillDatabase db = Db;
            ServerClock clock = Clock;
            if (session == null || db == null || clock == null) return;

            int character = session.CharacterId;
            bool received = session.Skills.ListReceived;
            if (IsOpen || _model.Applying || character != _syncedCharacter || received != _syncedReceived)
            {
                _syncedCharacter = character;
                _syncedReceived = received;
                _model.Sync(session, db, clock.Now);
            }
            if (IsOpen)
            {
                _view.Refresh();
                if (_view.Mode == SkillWindowMode.Grid) UpdatePortrait();
                _model.EndHoverFrame();
            }
        }

        // O portrait nasce quando há carregador (WorldPresenter já com assets); antes disso a área fica vazia e o próximo Open tenta de novo.
        SkillWindowPortrait Portrait()
        {
            if (_testPortrait != null) return _testPortrait;
            if (_portrait != null) return _portrait;
            UnitLoader loader = World != null && World.Presenter != null ? World.Presenter.Loader : null;
            if (loader == null) return null;
            int layer = LayerMask.NameToLayer(PortraitLayer);
            if (layer < 0)
            {
                if (!_layerWarned) Debug.LogWarning("SkillWindowBinder: a camada '" + PortraitLayer + "' não existe; a janela fica sem o personagem.");
                _layerWarned = true;
                return null;
            }
            _portrait = new SkillWindowPortrait(loader, World.UnitMaterial, layer);
            return _portrait;
        }

        // A aparência do personagem próprio; falso sem personagem ou com aparência invisível (a área fica vazia).
        bool TryOwnLook(out UnitLook look)
        {
            look = default;
            WorldModel model = Session != null ? Session.Model : null;
            if (model == null || model.OwnId == 0 || !model.TryGetSlot(model.OwnId, out int slot)) return false;
            ref readonly Entity entity = ref model[slot];
            if (EntityLookMapping.IsInvisible(in entity.Look)) return false;
            look = EntityLookMapping.ToUnitLook(EntityKind.Player, in entity.Look);
            return true;
        }

        // FR-8, com a janela aberta: abre o portrait, troca a aparência quando muda, vira a cabeça (um ciclo) quando o mouse entra numa skill vindo de nenhuma e anda a cópia.
        void UpdatePortrait()
        {
            int hover = _model.HoverChanges;
            bool turn = hover != _hoverChangesSeen;
            _hoverChangesSeen = hover;

            SkillWindowPortrait portrait = Portrait();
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
            if (turn) portrait.Doridori();
            portrait.Tick(Time.unscaledDeltaTime);
        }

        void ClosePortrait()
        {
            if (!_portraitOpen) return;
            _portraitOpen = false;
            (_testPortrait ?? _portrait)?.Close();
        }

        void OnDestroy()
        {
            if (_subscribedTo != null) _subscribedTo.Closed -= OnClosed;
            _description?.Dispose();
            _icons?.Dispose();
            _portrait?.Dispose();
        }
    }
}
