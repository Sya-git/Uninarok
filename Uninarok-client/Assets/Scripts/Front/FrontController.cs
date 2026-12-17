using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.Audio;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Uninarok.Networking.Dev;
#endif
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.Front
{
    // SPEC-0023 FR-1, FR-4, FR-18, FR-21; PLAN-0023 4.8 e 5. Telas de entrada: a visível é derivada do estado do fluxo. A ordem de
    // execução fica depois do UiRoot (-90), para a ModalLayer existir e o Enter já ter ido ao diálogo, e depois do
    // WorldBootstrap (10).
    [DefaultExecutionOrder(20)]
    [DisallowMultipleComponent]
    public sealed class FrontController : MonoBehaviour
    {
        const string BlocksWorldClass = "ui-blocks-world";
        const string LoginTrack = "01";
        const string ButtonSound = "버튼소리.wav";

        // Vazio: o da cena.
        public NetworkClient Client;
        public UiRoot Root;
        public WorldBootstrap World;
        public FrontSkin Skin;
        // Material das unidades, para os retratos.
        public Material UnitMaterial;
        public StyleSheet Style;          // Front.uss
        // Login.uxml: a hierarquia da tela de login (a regra "UI Toolkit em UXML" do CLAUDE.md).
        [SerializeField] VisualTreeAsset loginAsset;
        // ServerList.uxml: a hierarquia da lista de servidores.
        [SerializeField] VisualTreeAsset serverListAsset;
        // CharacterSelect.uxml: a hierarquia da seleção de personagem.
        [SerializeField] VisualTreeAsset characterSelectAsset;
        // Creation.uxml: a hierarquia da criação de personagem.
        [SerializeField] VisualTreeAsset creationAsset;
        // Pin.uxml: a hierarquia da janela do PIN.
        [SerializeField] VisualTreeAsset pinAsset;
        // Loading.uxml: a hierarquia da tela de carregamento.
        [SerializeField] VisualTreeAsset loadingAsset;

        NetworkFlow _flow;
        Func<bool> _mapReady;
        Func<float> _mapProgress;
        VisualElement _root;
        LoginView _login;
        ServerListView _servers;
        CharacterSelectView _characters;
        CreationView _creation;
        PinView _pin;
        LoadingView _loading;
        bool _dirty;
        bool _wasMapReady;
        bool _wasDevDriving;
        AsyncOperationHandle<ClientMessageTable> _messageLoad;
        bool _messagesLoaded;     // carga terminada: o handle é liberado no OnDestroy
        bool _failureNoticed;     // a falha atual já foi avisada
        bool _noticeOpen;         // o aviso está na tela, sem resposta
        SoundCue _click;          // nulo: sem o som de botão
        PreloadHandle _clickLoad;

        // Textos dos avisos; nulo até carregar (vale o texto fixo). Um teste traz a própria tabela, antes do Start.
        internal ClientMessageTable Messages { get; set; }

        // Um teste traz os próprios assets das telas, antes do Start.
        internal VisualTreeAsset LoginAsset { get => loginAsset; set => loginAsset = value; }
        internal VisualTreeAsset ServerListAsset { get => serverListAsset; set => serverListAsset = value; }
        internal VisualTreeAsset CharacterSelectAsset { get => characterSelectAsset; set => characterSelectAsset = value; }
        internal VisualTreeAsset CreationAsset { get => creationAsset; set => creationAsset = value; }
        internal VisualTreeAsset PinAsset { get => pinAsset; set => pinAsset = value; }
        internal VisualTreeAsset LoadingAsset { get => loadingAsset; set => loadingAsset = value; }

        internal FrontScreen Current { get; private set; } = FrontScreen.None;

        internal LoadingView Loading => _loading;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // FR-20: o auto-login de dev em condução. Um teste traz o próprio; nulo no Start: o DevAutoLogin da cena.
        internal Func<bool> DevDriving { get; set; }
#endif

        // Um teste traz o próprio player, antes do Start; nulo: o do SoundSystem.
        internal IMusicPlayer Music { get; set; }

        // Um teste traz o próprio centro, antes do Start; nulo: o do SoundSystem.
        internal ISoundCentre Sounds { get; set; }

        // Teclas da tela visível: não disparam em Loading/None nem com diálogo.
        internal event Action TabPressed;
        internal event Action SubmitPressed;
        internal event Action CancelPressed;
        // Setas: (colunas, linhas).
        internal event Action<int, int> MovePressed;

        // Um teste traz o próprio fluxo, antes do Start.
        internal void Connect(NetworkFlow flow, Func<bool> mapReady, Func<float> mapProgress)
        {
            _flow = flow;
            _mapReady = mapReady;
            _mapProgress = mapProgress;
        }

        void Start()
        {
            if (_flow == null)
            {
                NetworkClient client = Client != null ? Client
                    : NetworkClient.Instance != null ? NetworkClient.Instance : FindAnyObjectByType<NetworkClient>();
                if (client != null)
                    Connect(client.Flow, () => World != null && World.MapReady,
                        () => World != null ? World.MapLoadProgress : 0f);
            }

            if (_flow == null || Root == null)
            {
                Debug.LogWarning("[Front] sem NetworkClient ou UiRoot na cena; não há telas de entrada");
                enabled = false;
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DevDriving == null)
            {
                DevAutoLogin dev = FindAnyObjectByType<DevAutoLogin>();
                if (dev != null) DevDriving = () => dev.Driving;
            }
#endif

            if (loginAsset == null || serverListAsset == null || characterSelectAsset == null
                || creationAsset == null || pinAsset == null || loadingAsset == null)
            {
                Debug.LogWarning("[Front] falta um UXML das telas no FrontController; não há telas de entrada");
                enabled = false;
                return;
            }

            LoadClickSound();
            BuildRoot();
            if (Messages == null)
            {
                _messageLoad = ClientMessageTable.LoadAsync();
                _messageLoad.Completed += OnMessagesLoaded;
            }
            _flow.StateChanged += OnStateChanged;
            _flow.Character.PinGateChanged += OnPinGateChanged;
            _flow.Character.CharactersChanged += MarkDirty;
            _flow.Character.MapEnterRefused += OnMapEnterRefused;
            _flow.Character.CreationSucceeded += OnCreationSucceeded;
            _flow.Character.CreationFailed += OnCreationFailed;
            _flow.Character.RequestFinished += OnRequestFinished;
            MarkDirty();
        }

        void OnDestroy()
        {
            if (_flow != null)
            {
                _flow.StateChanged -= OnStateChanged;
                _flow.Character.PinGateChanged -= OnPinGateChanged;
                _flow.Character.CharactersChanged -= MarkDirty;
                _flow.Character.MapEnterRefused -= OnMapEnterRefused;
                _flow.Character.CreationSucceeded -= OnCreationSucceeded;
                _flow.Character.CreationFailed -= OnCreationFailed;
                _flow.Character.RequestFinished -= OnRequestFinished;
            }

            // Solta os retratos e os assets deles; a janela do PIN esquece o que foi digitado.
            _creation?.Close();
            _characters?.SetVisible(false);
            _pin?.SetVisible(false);
            _loading?.SetVisible(false);   // solta a imagem

            if (Root != null && Root.Dialogs != null) Root.Dialogs.ButtonClicked -= OnDialogButtonClicked;
            _root?.RemoveFromHierarchy();
            if (_click != null) Sounds.Release(_clickLoad);
            if (_messagesLoaded) Addressables.Release(_messageLoad);
        }

        void OnMessagesLoaded(AsyncOperationHandle<ClientMessageTable> load)
        {
            if (this == null)
            {
                Addressables.Release(load);
                return;
            }

            _messagesLoaded = true;
            if (load.Status == AsyncOperationStatus.Succeeded)
            {
                Messages = load.Result;
                MarkDirty();   // os nomes de classe vêm da tabela
            }
            else Debug.LogWarning("[Front] sem a tabela de mensagens do cliente; os avisos usam os textos fixos: " +
                load.OperationException?.Message);
        }

        void Update()
        {
            _characters.Tick(Time.unscaledDeltaTime);
            _creation.Tick(Time.unscaledDeltaTime);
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

            int columns = (device.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (device.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            int rows = (device.downArrowKey.wasPressedThisFrame ? 1 : 0) - (device.upArrowKey.wasPressedThisFrame ? 1 : 0);
            if (columns != 0 || rows != 0) MovePressed?.Invoke(columns, rows);
        }

        void LateUpdate()
        {
            // O mapa pode ficar pronto sem o estado do fluxo mudar.
            bool mapReady = _mapReady != null && _mapReady();
            bool wasLoading = Current == FrontScreen.Loading;
            bool devDriving = IsDevDriving();
            if (_dirty || mapReady != _wasMapReady || devDriving != _wasDevDriving)
            {
                _dirty = false;
                _wasMapReady = mapReady;
                _wasDevDriving = devDriving;
                // FR-20: o auto-login de dev pula as telas.
                Show(devDriving ? FrontScreen.None : FrontScreens.For(_flow.State, mapReady, _flow.ReturningToCharacters));
                UpdateFailureNotice();
            }

            // FR-17: a barra anda a cada frame e fecha em 100% no frame em que a tela sai com o mapa pronto.
            if (Current == FrontScreen.Loading || (wasLoading && mapReady)) UpdateLoadingProgress(mapReady);
        }

        bool IsDevDriving()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return DevDriving != null && DevDriving();
#else
            return false;
#endif
        }

        internal void UpdateLoadingProgress(bool mapReady)
            => _loading.SetProgress(_flow.State, mapReady, _mapProgress != null ? _mapProgress() : 0f);

        // Só marca: a troca nunca acontece dentro do callback do fluxo.
        void OnStateChanged(FlowState state)
        {
            // Fora da falha, a próxima é outra, mesmo que venha no mesmo frame.
            if (!IsFailure(state)) _failureNoticed = false;
            MarkDirty();
        }

        // O aviso e a liberação do teclado valem na hora; abrir e fechar a janela espera o LateUpdate.
        void OnPinGateChanged(PinGate gate, PinError error)
        {
            _pin.OnGateChanged(gate, error);
            MarkDirty();
        }

        // FR-11: recusada a entrada, o fluxo já voltou à seleção. Antes da lista, ele falhou e o aviso de falha cuida.
        void OnMapEnterRefused(byte code)
        {
            if (_flow.State == FlowState.CharSelection) _characters.ShowEnterRefusal(code);
        }

        // FR-14: o criado volta à grade, já selecionado.
        void OnCreationSucceeded()
        {
            if (!_creation.IsOpen) return;
            byte slot = _creation.Model.Slot;
            _creation.Close();
            _characters.SelectSlot(slot);
        }

        void OnCreationFailed(byte code) => _creation.ShowRefusal(code);

        // FR-12, FR-15, FR-16: a recusa mostra o motivo; respondido o pedido, os botões voltam (MarkDirty). O sucesso é 0 na
        // troca de slot e 1 na exclusão.
        void OnRequestFinished(CharacterRequest request, int result)
        {
            if (request == CharacterRequest.Move)
            {
                if (result != 0) _characters.ShowMoveRefusal(result);
            }
            else if (result != 1 && (request == CharacterRequest.Delete || request == CharacterRequest.CancelDelete
                || request == CharacterRequest.ConfirmDelete))
                _characters.ShowDeleteRefusal(request, result);
            MarkDirty();
        }

        void MarkDirty() => _dirty = true;

        static bool IsFailure(FlowState state) => state == FlowState.Failed || state == FlowState.Disconnected;

        // FR-4, FR-18: um aviso por falha ou queda. Aberto aqui, no LateUpdate, depois do WorldLeft (disparado dentro do
        // StateChanged), que fecha os diálogos do jogo: assim ele não leva o aviso junto.
        void UpdateFailureNotice()
        {
            if (!IsFailure(_flow.State))
            {
                // O fluxo saiu da falha sem passar pelo aviso (Reset de outra origem): ele ficou velho.
                if (!_noticeOpen) return;
                _noticeOpen = false;
                Root.Dialogs.CloseAll();
                return;
            }

            if (_failureNoticed) return;
            _failureNoticed = true;
            _noticeOpen = true;
            // Os diálogos abertos eram da sessão que acabou.
            Root.Dialogs.CloseAll();
            Root.Dialogs.Message(FrontMessages.ForFailure(_flow.Failure.GetValueOrDefault(), Messages), ConfirmFailure);
        }

        // Janelas, unidades, cena e sons já saíram pelo WorldLeft; aqui só a sessão. Nada é tentado de novo.
        void ConfirmFailure()
        {
            _noticeOpen = false;
            if (!IsFailure(_flow.State)) return;
            _flow.Reset();
            _login.FocusEmptyField();
        }

        static bool PlaysLoginMusic(FrontScreen screen)
            => screen == FrontScreen.Login || screen == FrontScreen.ServerList || screen == FrontScreen.Characters;

        void Show(FrontScreen screen)
        {
            // FR-19, PLAN-0023 4.13: só ao vir de fora dessas telas. Vem do LateUpdate, depois do CloseSession que o
            // WorldSoundBinding faz dentro do StateChanged.
            if (PlaysLoginMusic(screen) && !PlaysLoginMusic(Current)) (Music ?? SoundSystem.Music).PlayTrack(LoginTrack);
            Current = screen;
            _root.style.display = screen == FrontScreen.None ? DisplayStyle.None : DisplayStyle.Flex;
            _login.SetVisible(screen == FrontScreen.Login);
            _login.SetBusy(_flow.State == FlowState.LoggingIn);
            _servers.SetVisible(screen == FrontScreen.ServerList);
            _servers.SetBusy(_flow.State == FlowState.ConnectingToChar);
            // A criação fecha antes de a seleção soltar os assets dos retratos.
            if (screen != FrontScreen.Characters) _creation.Close();
            _characters.SetVisible(screen == FrontScreen.Characters);
            _characters.Refresh();
            _creation.Refresh();
            _pin.SetVisible(screen == FrontScreen.Characters);
            _loading.SetVisible(screen == FrontScreen.Loading);
        }

        // FR-21: carregado já na entrada, para o primeiro clique não se perder esperando a carga.
        void LoadClickSound()
        {
            Sounds ??= SoundSystem.Centre;
            if (Sounds.TryResolve(ButtonSound, out _click))
                _clickLoad = Sounds.Preload(new[] { _click }, PreloadScope.Session);
            else
                Debug.LogWarning("[Front] sem o som de botão '" + ButtonSound + "'; os botões ficam mudos");
        }

        void PlayClick()
        {
            if (_click != null) Sounds.PlayUi(_click);
        }

        // Só os diálogos de antes do mapa: sem tela do Front, o diálogo é do jogo.
        void OnDialogButtonClicked()
        {
            if (Current != FrontScreen.None) PlayClick();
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

            _login = new LoginView(_flow, Root.Dialogs, Skin, loginAsset.Instantiate());
            _root.Add(_login.Root);
            TabPressed += () => { if (Current == FrontScreen.Login) _login.FocusNext(); };
            SubmitPressed += () => { if (Current == FrontScreen.Login) _login.Submit(); };

            _servers = new ServerListView(_flow, Root.Dialogs, Skin, serverListAsset.Instantiate());
            _root.Add(_servers.Root);
            SubmitPressed += () => { if (Current == FrontScreen.ServerList) _servers.Submit(); };
            CancelPressed += () => { if (Current == FrontScreen.ServerList) _servers.Cancel(); };

            _characters = new CharacterSelectView(_flow, Root.Dialogs, Skin, UnitMaterial, () => Messages,
                characterSelectAsset.Instantiate());
            _root.Add(_characters.Root);
            SubmitPressed += () => { if (Current == FrontScreen.Characters) _characters.Enter(); };
            CancelPressed += () => { if (Current == FrontScreen.Characters) _characters.Cancel(); };
            MovePressed += (columns, rows) => { if (Current == FrontScreen.Characters) _characters.Move(columns, rows); };

            // FR-13: por cima da seleção. Os ouvintes de tecla vêm depois dos dela, que ainda a veem coberta na tecla que fecha.
            _creation = new CreationView(_flow, Root.Dialogs, Skin, UnitMaterial, () => Messages, () => _characters.AssetSource,
                creationAsset.Instantiate());
            _root.Add(_creation.Root);
            _characters.CreateRequested += slot =>
            {
                _characters.SetCovered(true);
                _creation.Open(slot, _flow.Context.Sex);
            };
            _creation.Closed += () => _characters.SetCovered(false);
            SubmitPressed += () => { if (Current == FrontScreen.Characters) _creation.Confirm(); };
            CancelPressed += () => { if (Current == FrontScreen.Characters) _creation.Cancel(); };

            // FR-7: por cima da seleção, que não responde enquanto o PIN não é resolvido.
            _pin = new PinView(_flow, Root.Dialogs, () => Messages, Skin, Root.Skin, pinAsset.Instantiate());
            _root.Add(_pin.Root);
            SubmitPressed += () => { if (Current == FrontScreen.Characters) _pin.Confirm(); };
            CancelPressed += () => { if (Current == FrontScreen.Characters) _pin.Cancel(); };

            _loading = new LoadingView(Skin, loadingAsset.Instantiate());
            _root.Add(_loading.Root);

            // FR-21: depois de montadas as telas, para alcançar os botões de todas.
            _root.Query<Button>().ForEach(button => button.clicked += PlayClick);
            Root.Dialogs.ButtonClicked += OnDialogButtonClicked;
        }
    }
}
