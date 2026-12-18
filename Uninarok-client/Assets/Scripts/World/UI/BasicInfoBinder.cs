using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Networking.Data;
using Uninarok.UI;
using Uninarok.World.UI.Social;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0025 FR-1, FR-2, FR-5, FR-7 a FR-9; PLAN-0025 4.5, 4.6 e 5. Liga a janela de informações básicas ao jogo (objeto da cena Bootstrap):
    // Alt+V, o botão do título e o duplo clique alternam a forma, e o LateUpdate compara os valores e mantém a vista em dia. A
    // vista nasce no Start (HudLayer e Positions só valem depois do Awake do UiRoot); o arrasto e a posição lembrada são dela.
    // Parada, a janela não aloca: os textos só são montados quando o valor muda. Thread principal.
    [DefaultExecutionOrder(976)]
    [DisallowMultipleComponent]
    public sealed class BasicInfoBinder : MonoBehaviour
    {
        public WorldBootstrap World;
        public UiWorldBinder Ui;          // InGame, ShortcutsAllowed (PLAN-0022 4.5)
        public UiRoot Root;               // HudLayer, Positions, Skin (depois do Awake)
        public OwnInput Input;            // Actions: WorldInputActions
        public StyleSheet Style;          // BasicInfo.uss
        public BasicInfoSkin Skin;        // Data/UI/BasicInfoSkin.asset
        public VisualTreeAsset WindowTree;   // UI/BasicInfo/BasicInfo.uxml
        public StatusBinder Status;          // botões do menu (FR-8)
        public EquipmentBinder Equipment;
        public InventoryBinder Inventory;
        public SkillWindowBinder Skills;
        public PartyBinder Party;            // SPEC-0031 FR-1

        // FR-8: o que cada botão do menu faz e o atalho do tooltip, no índice do valor de GameMenuButton; nulo sem registro.
        readonly Action[] _menuToggles = new Action[GameMenuButtons.Count];
        readonly string[] _menuShortcuts = new string[GameMenuButtons.Count];
        // SPEC-0024 FR-17: a ação de tecla de cada botão (-1: o atalho é texto fixo); o Changed refaz o rótulo.
        readonly int[] _menuActions = NoActions();

        // Fontes dos testes: no jogo vêm de World, Ui, Input, PlayerPrefs e Addressables.
        WorldSession _testSession;
        Func<bool> _testInGame, _testHotkeys;
        IBasicInfoPrefs _testPrefs;
        ClientMessageTable _testMessages;
        KeyBindings _testKeys;
        bool _testSources;

        KeyBindings _listenedKeys;
        WorldSession _bound;              // a sessão que a vista mostra
        BasicInfoModel _model;
        BasicInfoView _view;
        AsyncOperationHandle<ClientMessageTable> _messageLoad;
        ClientMessageTable _messages;
        bool _destroyed;

        // A identidade na tela: nome e classe só viram string quando um destes muda.
        int _characterId;
        string _name = string.Empty;
        bool _hasLook;
        short _job;
        byte _sex;
        bool _identityStale;

        WorldSession Session => _testSources ? _testSession : World != null ? World.Session : null;
        bool InGame => _testSources ? _testInGame == null || _testInGame() : Ui != null && Ui.InGame;
        bool ShortcutsAllowed => _testSources ? _testHotkeys == null || _testHotkeys() : Ui != null && Ui.ShortcutsAllowed;
        bool InventoryOpen => Inventory != null && Inventory.IsOpen;
        KeyBindings Keys => _testSources ? _testKeys : World != null ? World.Keys : null;

        static int[] NoActions()
        {
            var actions = new int[GameMenuButtons.Count];
            for (int i = 0; i < actions.Length; i++) actions[i] = -1;
            return actions;
        }

        // Só para os testes, antes de ativar o componente: troca as fontes do jogo (sessão, estado de jogo, atalhos,
        // preferências, mensagens do cliente e teclas) pelas dele. "action" já não é lido (a tecla vem do KeyBindings); sem
        // "keys", vale o teclado real com as teclas padrão.
        internal void UseSources(WorldSession session, InputAction action, Func<bool> inGame, Func<bool> hotkeys,
            IBasicInfoPrefs prefs, ClientMessageTable messages, KeyBindings keys = null)
        {
            _testSources = true;
            _testSession = session;
            _testInGame = inGame;
            _testHotkeys = hotkeys;
            _testPrefs = prefs;
            _testMessages = messages;
            _testKeys = keys ?? new KeyBindings(new MemoryKeyPrefs(), new InputKeyboardState());
        }

        sealed class MemoryKeyPrefs : IKeyBindingsPrefs
        {
            public string Overrides { get; set; } = "";
        }

        internal BasicInfoModel Model => _model;
        internal BasicInfoView View => _view;

        // SPEC-0031 FR-27: o bloco de informações básicas e menus, em coordenadas do painel; vazio antes do Start.
        internal Rect Block => _view != null ? _view.Block : default;

        void Start()
        {
            if (Root == null || WindowTree == null)
            {
                Debug.LogWarning("[BasicInfo] sem UiRoot ou árvore da janela; as informações básicas não aparecem");
                enabled = false;
                return;
            }

            // FR-8: os botões do menu que já têm janela (plan §4.6).
            // FR-17: o atalho do tooltip é o rótulo da tecla da ação, e acompanha o remapeamento.
            if (Status != null) RegisterKey(GameMenuButton.Status, Status.ToggleWindow, KeyActions.Status);
            if (Equipment != null) RegisterKey(GameMenuButton.Equipment, Equipment.ToggleWindow, KeyActions.Equipment);
            if (Inventory != null) RegisterKey(GameMenuButton.Inventory, Inventory.Toggle, KeyActions.Inventory);
            if (Skills != null) RegisterKey(GameMenuButton.Skills, Skills.Toggle, KeyActions.Skills);
            if (Party != null) RegisterKey(GameMenuButton.Party, () => Party.Toggle(PartyTab.Party), KeyActions.Party);

            _listenedKeys = Keys;
            if (_listenedKeys != null) _listenedKeys.Changed += OnKeysChanged;

            _model = new BasicInfoModel(_testSources ? _testPrefs : new PlayerPrefsBasicInfoPrefs());
            _view = new BasicInfoView(Root, Skin, Style, WindowTree);
            _view.CompactToggleRequested += ToggleCompact;
            _view.MenuToggleRequested += ToggleMenu;
            _view.ButtonClicked += OnMenuButton;
            // Registros feitos antes do Start.
            for (int i = 0; i < GameMenuButtons.Count; i++) _view.SetShortcut((GameMenuButton)i, _menuShortcuts[i]);

            if (_testSources)
            {
                _messages = _testMessages;
                return;
            }

            _messageLoad = ClientMessageTable.LoadAsync();
            _messageLoad.Completed += OnMessagesLoaded;
        }

        void Update()
        {
            KeyBindings keys = Keys;
            if (keys != null && ShortcutsAllowed && keys.WasPressed(KeyActions.BasicInfo)) ToggleCompact();
        }

        // FR-5: sem sessão, a janela mostra o último estado.
        void LateUpdate()
        {
            if (_view == null) return;
            _view.SetVisible(InGame);

            WorldSession session = Session;
            if (session != null)
            {
                if (session != _bound) Bind(session);
                UpdateIdentity(session);
            }

            if (InventoryOpen) _model.InventorySeen();   // FR-9: abrir o inventário tira o aviso
            _view.Refresh();
        }

        /// <summary>Alterna entre a forma compacta e a completa (FR-2). Antes do Start, nada.</summary>
        public void ToggleCompact() => _model?.ToggleCompact();

        /// <summary>
        /// Liga um botão do menu à sua janela (FR-8): o clique chama <paramref name="toggle"/>, e o tooltip mostra
        /// <paramref name="shortcut"/> (nulo: sem atalho). Registrar de novo substitui; pode ser chamado antes do Start.
        /// </summary>
        public void Register(GameMenuButton button, Action toggle, string shortcut)
        {
            _menuToggles[(int)button] = toggle;
            _menuActions[(int)button] = -1;
            _menuShortcuts[(int)button] = shortcut;
            _view?.SetShortcut(button, shortcut);
        }

        // FR-17: como Register, mas o atalho é o rótulo da tecla da ação (e acompanha o remapeamento). Também usado pelo GameOptionsBinder.
        internal void RegisterKey(GameMenuButton button, Action toggle, int action)
        {
            Register(button, toggle, KeyLabel(action));
            _menuActions[(int)button] = action;
        }

        string KeyLabel(int action)
        {
            KeyBindings keys = Keys;
            return keys != null ? keys.Label(action) : KeyActions.Default(action).ToString();
        }

        // FR-17: refaz o tooltip dos botões que seguem uma tecla.
        void OnKeysChanged()
        {
            for (int i = 0; i < _menuActions.Length; i++)
            {
                if (_menuActions[i] < 0) continue;
                _menuShortcuts[i] = KeyLabel(_menuActions[i]);
                _view?.SetShortcut((GameMenuButton)i, _menuShortcuts[i]);
            }
        }

        // FR-7: o modelo grava a escolha; o LateUpdate redesenha.
        void ToggleMenu() => _model.ToggleMenu();

        // FR-8: botão sem registro não faz nada.
        void OnMenuButton(GameMenuButton button) => _menuToggles[(int)button]?.Invoke();

        void Bind(WorldSession session)
        {
            Unlisten();
            _bound = session;
            session.Inventory.Added += OnAdded;
            _characterId = -1;   // o nome é lido de novo na sessão nova
            _identityStale = true;
            _view.Bind(_model, session.Status, session.Inventory);
        }

        void Unlisten()
        {
            if (_bound != null) _bound.Inventory.Added -= OnAdded;
        }

        // FR-9: só o que chega com o inventário fechado marca. A carga das listas não passa pelo Added.
        void OnAdded(ushort index) => _model.ItemArrived(InventoryOpen);

        void UpdateIdentity(WorldSession session)
        {
            int characterId = session.CharacterId;
            if (characterId != _characterId)
            {
                _characterId = characterId;
                _name = session.OwnName;   // aloca: só quando o personagem muda
                _model.Reset();
                _identityStale = true;
            }

            bool hasLook = session.TryGetOwnLook(out EntityLook look);
            if (hasLook != _hasLook || look.Job != _job || look.Sex != _sex)
            {
                _hasLook = hasLook;
                _job = look.Job;
                _sex = look.Sex;
                _identityStale = true;
            }

            if (!_identityStale) return;
            _identityStale = false;

            string className = _hasLook ? JobNames.Of(_job, _sex == (byte)AccountSex.SEX_FEMALE, _messages) : string.Empty;
            _view.SetIdentity(_name, className);
        }

        void OnMessagesLoaded(AsyncOperationHandle<ClientMessageTable> load)
        {
            if (_destroyed) ReleaseMessages();
            else if (load.Status == AsyncOperationStatus.Succeeded)
            {
                _messages = load.Result;
                _identityStale = true;
            }
            else Debug.LogError("[BasicInfo] sem mensagens do cliente; a classe aparece pelo identificador: " + load.OperationException?.Message);
        }

        void ReleaseMessages()
        {
            _messages = null;
            if (_messageLoad.IsValid()) Addressables.Release(_messageLoad);
            _messageLoad = default;
        }

        void OnDestroy()
        {
            _destroyed = true;
            Unlisten();
            if (_listenedKeys != null) _listenedKeys.Changed -= OnKeysChanged;
            if (_view != null)
            {
                _view.CompactToggleRequested -= ToggleCompact;
                _view.MenuToggleRequested -= ToggleMenu;
                _view.ButtonClicked -= OnMenuButton;
                _view.Remove();
            }

            // O que ainda está carregando é solto pelo próprio Completed.
            if (!_messageLoad.IsValid() || _messageLoad.IsDone) ReleaseMessages();
        }
    }
}
