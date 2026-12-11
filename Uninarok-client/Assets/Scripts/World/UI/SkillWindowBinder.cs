using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Uninarok.SkillData;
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
        const string ActionName = "World/SkillWindow";

        public WorldBootstrap World;
        public UiWorldBinder Ui;          // HotkeysAllowed (PLAN-0018 4.4)
        public UiRoot Root;               // Windows e Skin (PLAN-0018 4.1)
        public OwnInput Input;            // Actions: WorldInputActions
        public StyleSheet Style;          // SkillWindow.uss
        public SkillWindowSkin SkillSkin; // Data/UI/SkillWindowSkin.asset
        public Vector2 DefaultPositionRatio = new Vector2(0.25f, 0.32f);   // em fração da tela

        // Fontes dos testes: no jogo vêm de World, Root, Ui e Input.
        WorldSession _testSession;
        SkillDatabase _testDb;
        ServerClock _testClock;
        UiWindowManager _testWindows;
        UiSkin _testSkin;
        InputAction _testAction;
        Func<bool> _testHotkeys;
        ISkillLevelStore _testStore;
        bool _testSources;

        InputAction _action;
        UiWindowManager _subscribedTo;
        SkillWindowModel _model;
        SkillWindowView _view;
        SkillIconCache _icons;
        int _syncedCharacter;
        bool _syncedReceived;

        WorldSession Session => _testSources ? _testSession : World != null ? World.Session : null;
        SkillDatabase Db => _testSources ? _testDb : World != null ? World.SkillDb : null;
        ServerClock Clock => _testSources ? _testClock : World != null ? World.Clock : null;
        UiWindowManager Windows => _testSources ? _testWindows : Root != null ? Root.Windows : null;
        bool HotkeysAllowed => _testSources ? _testHotkeys == null || _testHotkeys() : Ui != null && Ui.HotkeysAllowed;

        public bool IsOpen => _view != null && _view.Window.IsOpen;

        // Só para os testes: troca as fontes do jogo (sessão, catálogo, relógio, gerenciador de janelas, skin, ação e atalhos) por
        // as dele. Chamar antes de ativar o componente; os ícones ficam de fora (não há catálogo de sprites no teste).
        internal void UseSources(WorldSession session, SkillDatabase db, ServerClock clock, UiWindowManager windows, UiSkin skin,
            InputAction action, Func<bool> hotkeys, ISkillLevelStore store)
        {
            _testSources = true;
            _testSession = session;
            _testDb = db;
            _testClock = clock;
            _testWindows = windows;
            _testSkin = skin;
            _testAction = action;
            _testHotkeys = hotkeys;
            _testStore = store;
        }

        internal SkillWindowModel Model => _model;
        internal SkillWindowView View => _view;

        void OnEnable()
        {
            _action = _testSources ? _testAction : Input != null && Input.Actions != null ? Input.Actions.FindAction(ActionName) : null;
        }

        void Update()
        {
            if (_action != null && _action.WasPressedThisFrame() && HotkeysAllowed) Toggle();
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
            _view.ShowTab(_model.CurrentClassTab);
            windows.Open(_view.Window);
            // T4.6: portrait.Open(view.PortraitImage), só no modo grade.
        }

        void CreateWindow(UiWindowManager windows)
        {
            _model = new SkillWindowModel(_testSources ? _testStore : new PlayerPrefsSkillLevelStore());
            if (!_testSources) _icons = new SkillIconCache();
            UiSkin skin = _testSources ? _testSkin : Root.Skin;
            _view = new SkillWindowView(skin, SkillSkin, Style, _icons, NameOf);
            _view.Bind(_model);

            Vector2 size = PanelSize();
            windows.Add(_view.Window, new Vector2(DefaultPositionRatio.x * size.x, DefaultPositionRatio.y * size.y));
            windows.Closed += OnClosed;
            _subscribedTo = windows;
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
            // T4.6: portrait.Close().
        }

        void LateUpdate()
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
            if (IsOpen) _view.Refresh();
        }

        void OnDestroy()
        {
            if (_subscribedTo != null) _subscribedTo.Closed -= OnClosed;
            _icons?.Dispose();
            // T4.6: portrait.Dispose().
        }
    }
}
