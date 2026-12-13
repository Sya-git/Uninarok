using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Uninarok.Networking.Client;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.Front
{
    // SPEC-0023 FR-1, FR-18; PLAN-0023 4.8 e 5. Telas de entrada: a visível é derivada do estado do fluxo. A ordem de
    // execução fica depois do UiRoot (-90), para a ModalLayer existir e o Enter já ter ido ao diálogo, e depois do
    // WorldBootstrap (10).
    [DefaultExecutionOrder(20)]
    [DisallowMultipleComponent]
    public sealed class FrontController : MonoBehaviour
    {
        const string BlocksWorldClass = "ui-blocks-world";

        // Vazio: o da cena.
        public NetworkClient Client;
        public UiRoot Root;
        public WorldBootstrap World;
        public FrontSkin Skin;
        // Material das unidades, para os retratos.
        public Material UnitMaterial;
        public StyleSheet Style;          // Front.uss

        NetworkFlow _flow;
        Func<bool> _mapReady;
        VisualElement _root;
        LoginView _login;
        ServerListView _servers;
        bool _dirty;
        bool _wasMapReady;

        internal FrontScreen Current { get; private set; } = FrontScreen.None;

        // Teclas da tela visível: não disparam em Loading/None nem com diálogo.
        internal event Action TabPressed;
        internal event Action SubmitPressed;
        internal event Action CancelPressed;

        // Um teste traz o próprio fluxo, antes do Start.
        internal void Connect(NetworkFlow flow, Func<bool> mapReady)
        {
            _flow = flow;
            _mapReady = mapReady;
        }

        void Start()
        {
            if (_flow == null)
            {
                NetworkClient client = Client != null ? Client
                    : NetworkClient.Instance != null ? NetworkClient.Instance : FindAnyObjectByType<NetworkClient>();
                if (client != null) Connect(client.Flow, () => World != null && World.MapReady);
            }

            if (_flow == null || Root == null)
            {
                Debug.LogWarning("[Front] sem NetworkClient ou UiRoot na cena; não há telas de entrada");
                enabled = false;
                return;
            }

            BuildRoot();
            _flow.StateChanged += OnStateChanged;
            _flow.Character.PinGateChanged += OnPinGateChanged;
            _flow.Character.CharactersChanged += MarkDirty;
            MarkDirty();
        }

        void OnDestroy()
        {
            if (_flow != null)
            {
                _flow.StateChanged -= OnStateChanged;
                _flow.Character.PinGateChanged -= OnPinGateChanged;
                _flow.Character.CharactersChanged -= MarkDirty;
            }

            _root?.RemoveFromHierarchy();
        }

        void Update()
        {
            if (Current == FrontScreen.Loading || Current == FrontScreen.None) return;

            UnityEngine.InputSystem.Keyboard device = UnityEngine.InputSystem.Keyboard.current;
            if (device == null) return;

            // Fora do jogo, o Esc do diálogo é lido aqui (PLAN-0023 4.6). Aberto, ou fechado neste frame: a tecla é dele.
            bool escape = device.escapeKey.wasPressedThisFrame;
            if (Root.Dialogs.BlocksInput)
            {
                if (escape) Root.Dialogs.TryEscape();
                return;
            }

            if (device.tabKey.wasPressedThisFrame) TabPressed?.Invoke();
            if (device.enterKey.wasPressedThisFrame || device.numpadEnterKey.wasPressedThisFrame) SubmitPressed?.Invoke();
            if (escape) CancelPressed?.Invoke();
        }

        void LateUpdate()
        {
            // O mapa pode ficar pronto sem o estado do fluxo mudar.
            bool mapReady = _mapReady != null && _mapReady();
            if (!_dirty && mapReady == _wasMapReady) return;
            _dirty = false;
            _wasMapReady = mapReady;
            Show(FrontScreens.For(_flow.State, mapReady));
        }

        // Só marca: a troca nunca acontece dentro do callback do fluxo.
        void OnStateChanged(FlowState state) => MarkDirty();

        void OnPinGateChanged(PinGate gate, PinError error) => MarkDirty();

        void MarkDirty() => _dirty = true;

        void Show(FrontScreen screen)
        {
            Current = screen;
            _root.style.display = screen == FrontScreen.None ? DisplayStyle.None : DisplayStyle.Flex;
            _login.SetVisible(screen == FrontScreen.Login);
            _login.SetBusy(_flow.State == FlowState.LoggingIn);
            _servers.SetVisible(screen == FrontScreen.ServerList);
            _servers.SetBusy(_flow.State == FlowState.ConnectingToChar);
        }

        // Primeiro filho da ModalLayer: abaixo dos diálogos, e opaca, para esconder o que está atrás.
        void BuildRoot()
        {
            _root = new VisualElement { name = "front" };
            _root.AddToClassList(BlocksWorldClass);
            _root.style.position = Position.Absolute;
            _root.style.left = 0f;
            _root.style.top = 0f;
            _root.style.right = 0f;
            _root.style.bottom = 0f;
            _root.style.backgroundColor = Color.black;
            _root.style.display = DisplayStyle.None;
            if (Style != null) _root.styleSheets.Add(Style);
            else Debug.LogWarning("[Front] sem Front.uss no FrontController; as telas ficam sem layout");
            Root.ModalLayer.Insert(0, _root);

            _login = new LoginView(_flow, Root.Dialogs, Skin);
            _root.Add(_login.Root);
            TabPressed += () => { if (Current == FrontScreen.Login) _login.FocusNext(); };
            SubmitPressed += () => { if (Current == FrontScreen.Login) _login.Submit(); };

            _servers = new ServerListView(_flow, Root.Dialogs, Skin);
            _root.Add(_servers.Root);
            SubmitPressed += () => { if (Current == FrontScreen.ServerList) _servers.Submit(); };
            CancelPressed += () => { if (Current == FrontScreen.ServerList) _servers.Cancel(); };
        }
    }
}
