using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-1, FR-8, FR-9, FR-11, FR-20; PLAN-0027 4.9. Liga a janela Atributos ao jogo (objeto da cena Bootstrap):
    // Alt+A abre e fecha, o botão + vai ao OwnAttributes, a guild do próprio vem do UnitNames (D6) e o LateUpdate mantém a vista em dia. O
    // minimizado é da vista e do modelo. A janela só nasce na primeira abertura: Root.Windows só vale depois do Awake do
    // UiRoot. Thread principal.
    [DefaultExecutionOrder(974)]
    [DisallowMultipleComponent]
    public sealed class StatusBinder : MonoBehaviour
    {
        // Ao lado da posição inicial da janela Equipamentos; a posição lembrada vale mais.
        const float DefaultXRatio = 0.2f, DefaultYRatio = 0.25f;   // em fração da tela
        const float DefaultXOffset = 290f;                         // largura da janela Equipamentos e uma folga

        public WorldBootstrap World;
        public UiWorldBinder Ui;          // ShortcutsAllowed
        public UiRoot Root;
        public OwnInput Input;
        public StyleSheet Style;          // Status.uss
        public StatusSkin Skin;           // Data/UI/StatusSkin.asset
        public VisualTreeAsset WindowTree;

        // Fontes dos testes: no jogo vêm de World, Ui, Input e PlayerPrefs.
        WorldSession _testSession;
        Func<bool> _testHotkeys;
        IStatusPrefs _testPrefs;
        KeyBindings _testKeys;
        bool _testSources;

        WorldSession _bound;             // a sessão que a vista mostra
        StatusWindowModel _model;
        StatusView _view;

        WorldSession Session => _testSources ? _testSession : World != null ? World.Session : null;
        KeyBindings Keys => _testSources ? _testKeys : World != null ? World.Keys : null;
        bool ShortcutsAllowed => _testSources ? _testHotkeys == null || _testHotkeys() : Ui != null && Ui.ShortcutsAllowed;
        bool IsOpen => _view != null && _view.Window.IsOpen;

        // SPEC-0024 FR-16: a tecla vem do KeyBindings (remapeável); o casamento exato de Alt/Ctrl já exclui o AltGr.
        void Update()
        {
            KeyBindings keys = Keys;
            if (keys != null && ShortcutsAllowed && keys.WasPressed(KeyActions.Status)) ToggleWindow();
        }

        // Só redesenha se uma das versões mudou (StatusView.Refresh).
        void LateUpdate()
        {
            if (!IsOpen) return;
            WorldSession session = Session;
            if (session == null) return;
            if (session != _bound) Bind(session);
            UpdateGuild();
            _view.Refresh();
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

            // O nome guardado pode ser de outro personagem: ao abrir, a linha parte do que o cliente sabe agora.
            _view.SetGuild(string.Empty);
            RequestGuild();
            UpdateGuild();
            _view.Refresh();
            windows.Open(_view.Window);
        }

        void CreateWindow(UiWindowManager windows)
        {
            _view = new StatusView(Root, Skin, Style, WindowTree);
            _view.RaiseRequested += OnRaiseRequested;

            var panel = Root.HudLayer != null ? Root.HudLayer.panel : null;
            Vector2 size = panel != null ? panel.visualTree.layout.size : Vector2.zero;
            if (!(size.x > 0f && size.y > 0f)) size = new Vector2(Screen.width, Screen.height);   // antes do primeiro layout
            windows.Add(_view.Window, new Vector2(DefaultXRatio * size.x + DefaultXOffset, DefaultYRatio * size.y));
        }

        // Modelo novo por sessão; o minimizado vem das preferências. A opção de Talentos (FR-20, D15) é a do WorldSettings,
        // lida aqui: mudar com a janela já ligada à sessão não tem efeito.
        void Bind(WorldSession session)
        {
            _bound = session;
            bool talents = World != null && World.Settings != null && World.Settings.FourthClassStats;
            _model = new StatusWindowModel(_testSources ? _testPrefs : new PlayerPrefsStatusPrefs(), talents);
            _view.Bind(_model, session.Status, session.Attributes);
        }

        // ---- pedidos da vista ----

        void OnRaiseRequested(AttributeKind kind) => _bound?.Attributes.Raise(kind);

        // ---- guild do próprio (FR-9, D6) ----

        // O UnitNames limita a 1 pedido por segundo e não envia fora do jogo.
        void RequestGuild()
        {
            WorldModel model = _bound.Model;
            if (model != null) _bound.Names.Request(model.OwnId);
        }

        // Sem nome em cache a linha fica como está: a troca de mapa esvazia o cache do UnitNames, e a guild é a mesma.
        void UpdateGuild()
        {
            WorldModel model = _bound.Model;
            if (model != null && _bound.Names.TryGet(model.OwnId, out UnitName name)) _view.SetGuild(name.Guild);
        }

        void OnDestroy()
        {
            if (_view != null) _view.RaiseRequested -= OnRaiseRequested;
        }

        // ---- para os testes ----

        // Antes de ativar o componente: troca as fontes do jogo (sessão, atalhos, preferências e teclas). "action" já não é lido
        // (a tecla vem do KeyBindings); sem "keys", vale o teclado real com as teclas padrão.
        internal void UseSources(WorldSession session, InputAction action, Func<bool> hotkeys, IStatusPrefs prefs,
            KeyBindings keys = null)
        {
            _testSources = true;
            _testSession = session;
            _testHotkeys = hotkeys;
            _testPrefs = prefs;
            _testKeys = keys ?? new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());
        }

        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        internal StatusView View => _view;
        internal StatusWindowModel Model => _model;
    }
}
