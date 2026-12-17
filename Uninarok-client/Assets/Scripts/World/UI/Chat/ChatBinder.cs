using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.Audio;
using Uninarok.ClientData;
using Uninarok.Map;
using Uninarok.Sprites;
using Uninarok.UI;
using Uninarok.World.Chat;
using Uninarok.World.View;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-1 a FR-6, FR-9, FR-14, FR-22, FR-32, FR-33, FR-36; PLAN-0022 4.5 a 4.8, 4.11 e 5. Liga o chat à tela (objeto da cena Bootstrap): mostra em jogo as
    // linhas do OwnChat, envia o que se digita, trata o Enter e o Esc do campo e entrega ao chat os textos dos dados do
    // cliente. O histórico é do OwnChat: sobrevive ao warp e é apagado no Reset da sessão. Thread principal.
    [DisallowMultipleComponent]
    public sealed class ChatBinder : MonoBehaviour
    {
        // PLAN-0022 4.5: no Enter, depois dos diálogos (0) e da conversa de NPC (10); no Esc, depois da conversa (8) e antes da
        // janela da frente (10). O menu de contexto fecha antes de tudo, depois só da skill armada (0).
        const int SubmitPriority = 20;
        const int MenuEscapePriority = 1;
        const int EscapePriority = 9;
        const string HeightActionName = "World/ChatHeight";
        const string ScrollActionName = "World/ChatScroll";
        const string PanelsActionName = "World/ChatPanels";
        const string MacroActionName = "World/Macro";
        // A ordem dos bindings de ChatPanels: L, M, C.
        const int EmotePanelKey = 0, MacroPanelKey = 1, RoomPanelKey = 2;

        public WorldBootstrap World;
        public OwnInput Input;
        public UiRoot Root;
        public UiWorldBinder Ui;
        /// <summary><c>UI/Chat/Chat.uss</c>.</summary>
        public StyleSheet Style;
        /// <summary><c>UI/Chat/ChatWindow.uxml</c>: a moldura da janela do chat (FR-1, D17).</summary>
        public VisualTreeAsset WindowTree;
        /// <summary><c>UI/Chat/WhisperWindow.uxml</c>: o conteúdo de uma conversa 1:1.</summary>
        public VisualTreeAsset WhisperTree;
        /// <summary><c>UI/Chat/RoomWindow.uxml</c>: o conteúdo da janela da sala.</summary>
        public VisualTreeAsset RoomTree;
        /// <summary><c>UI/Chat/RoomCreateWindow.uxml</c>: o formulário da sala.</summary>
        public VisualTreeAsset RoomCreateTree;
        /// <summary><c>UI/Chat/MacroWindow.uxml</c>: o conteúdo da janela dos macros.</summary>
        public VisualTreeAsset MacroTree;
        /// <summary><c>UI/Chat/EmoteListWindow.uxml</c>: o conteúdo da janela da lista de emotes.</summary>
        public VisualTreeAsset EmoteListTree;
        /// <summary><c>UI/Chat/Announcement.uxml</c>: o anúncio no topo da tela.</summary>
        public VisualTreeAsset AnnouncementTree;
        /// <summary><c>UI/Chat/Balloon.uxml</c>: o modelo de um balão de fala.</summary>
        public VisualTreeAsset BalloonTree;
        /// <summary><c>UI/Chat/RoomPlate.uxml</c>: o modelo de uma placa de sala.</summary>
        public VisualTreeAsset RoomPlateTree;
        /// <summary><c>Data/UI/ChatSkin.asset</c>.</summary>
        public ChatSkin Skin;
        /// <summary><c>Data/UI/ChatSettings.asset</c>.</summary>
        public ChatSettings Settings;
        /// <summary><c>Data/UI/ChatEmotes.asset</c>: os emotes e os seus comandos (FR-21, D18).</summary>
        public ChatEmotes Emotes;

        ChatWindowView _view;
        // SPEC-0031 FR-12: o canal do campo de mensagem, escolhido no menu de destino.
        ChatDestination _destination;
        ChatTabs _tabs;
        WhisperWindows _whispers;
        // FR-17: quem já sussurrou desde a entrada no mundo; limpo em WorldLeft.
        readonly HashSet<string> _heard = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        MacroWindow _macros;
        EmoteListWindow _emoteList;
        RoomCreateWindow _roomCreate;
        RoomWindow _roomWindow;
        AnnouncementView _announcement;
        RoomPlatesView _roomPlates;
        BalloonsView _balloons;
        EmoteView _emotes;
        EmoteSpriteLoader _emoteLoader;
        PlayerPrefsChatPrefs _prefs;
        InputAction _heightAction, _scrollAction;
        // Índice do binding = painel, ou casa do macro.
        readonly KeyControl[] _panelKeys = new KeyControl[3];
        readonly KeyControl[] _macroKeys = new KeyControl[PlayerPrefsChatPrefs.MacroCount];
        float[] _heights;
        // Sessão à qual o Added está assinado: a do WorldBootstrap só existe depois do Start dele.
        WorldSession _listened;
        AsyncOperationHandle<ClientMessageTable> _messageLoad;
        AsyncOperationHandle<ItemDatabase> _itemLoad;
        ClientMessageTable _messages;
        ItemDatabase _items;
        ISoundCentre _sounds;
        bool _destroyed;

        /// <summary>FR-5: a janela não escondida pelo jogador; lembrado neste computador.</summary>
        public bool WindowVisible
        {
            get => !Prefs.Hidden;
            set => Prefs.Hidden = !value;
        }

        /// <summary>FR-36: o menu de outro jogador; outras specs acrescentam opções (PLAN-0022 4.11).</summary>
        public PlayerMenu PlayerMenu { get; } = new PlayerMenu();

        /// <summary>FR-11: abre a conversa 1:1 com <paramref name="name"/>; já aberta, vem à frente.</summary>
        public void OpenWhisper(string name) => _whispers?.Open(name);

        /// <summary>FR-17: abre a 1:1 ao receber sussurro de quem não está na lista de amigos; vem desligada.</summary>
        public bool OpenOnStrangerWhisper
        {
            get => Prefs.OpenOnStrangerWhisper;
            set => Prefs.OpenOnStrangerWhisper = value;
        }

        /// <summary>FR-17: abre a 1:1 ao receber sussurro de quem está na lista de amigos; vem desligada.</summary>
        public bool OpenOnContactWhisper
        {
            get => Prefs.OpenOnContactWhisper;
            set => Prefs.OpenOnContactWhisper = value;
        }

        /// <summary>FR-17: toca o som de botão ao receber sussurro de alguém novo; vem desligada.</summary>
        public bool NotifyOnWhisper
        {
            get => Prefs.NotifyOnWhisper;
            set => Prefs.NotifyOnWhisper = value;
        }

        /// <summary>O centro de som do jogo; os testes trocam por um falso.</summary>
        internal ISoundCentre Sounds
        {
            get => _sounds ?? SoundSystem.Centre;
            set => _sounds = value;
        }

        /// <summary>Onde está a cabeça de quem fala; os testes trocam antes do Start.</summary>
        internal UnitHead Head { get; set; }

        /// <summary>A câmera que desenha as unidades; os testes trocam antes do Start.</summary>
        internal Func<Camera> CameraSource { get; set; }

        /// <summary>
        /// A carga do sprite de um emote pelo tipo: chama de volta com a animação e a ação, ou não chama. Os testes trocam
        /// antes do Start; quem a usa é a EmoteView (FR-20).
        /// </summary>
        internal Action<int, Action<SpriteAnimation, int>> EmoteSprites { get; set; }

        // O PlayerPrefs não pode ser lido na construção do componente.
        PlayerPrefsChatPrefs Prefs => _prefs ??= new PlayerPrefsChatPrefs();

        // FR-33: com a janela escondida (ou fora do jogo) vale o modo do Enter.
        bool AlwaysFocused => _view.Shown && Prefs.AlwaysFocus;

        // No Awake: quem acrescenta opções não depende da ordem dos Start.
        void Awake()
        {
            PlayerMenu.Add(100, target => new UiMenuItem("Conversa 1:1", () => WithName(target, OpenWhisper)));
            PlayerMenu.Add(200, target => new UiMenuItem("Bloquear", () => WithName(target, Block)));

            // FR-19: a música do login é pedida antes de existir sessão; o que está guardado vale já no arranque. O Listen
            // reaplica: o mixer pode ignorar um volume escrito no Awake.
            var options = new ChatOptions();
            options.Load(Prefs);
            ApplyAudio(options);
        }

        // FR-19; PLAN-0022 4.9.
        static void ApplyAudio(ChatOptions options)
        {
            IMusicPlayer music = SoundSystem.Music;
            music.Volume = options.BgmVolume / (float)ChatOptions.MaxVolume;
            music.Enabled = options.Bgm;
            SoundSystem.SetSfx(options.Sound, options.SfxVolume / (float)ChatOptions.MaxVolume);
        }

        void OnOptionsChanged() => ApplyAudio(_listened.Chat.Options);

        void Start()
        {
            if (World == null || Root == null || Ui == null || WindowTree == null || WhisperTree == null || RoomTree == null ||
                RoomCreateTree == null || MacroTree == null || EmoteListTree == null || AnnouncementTree == null ||
                BalloonTree == null || RoomPlateTree == null)
            {
                Debug.LogWarning("[World] chat binder without world, UI root, world UI binder or a window UXML: the chat is not shown");
                enabled = false;
                return;
            }

            if (Skin == null) Debug.LogWarning("[World] chat binder without ChatSkin: the chat is drawn by Chat.uss only");
            if (Settings == null) Debug.LogWarning("[World] chat binder without ChatSettings: default chat heights");
            if (Settings == null || Settings.ButtonSound == null)
                Debug.LogWarning("[World] chat binder without button sound cue (ChatSettings.ButtonSound): the chat is silent");
            _heights = Settings != null && Settings.Heights != null && Settings.Heights.Length > 0
                ? Settings.Heights
                : ChatSettings.DefaultHeights;
            float height = Prefs.Height > 0f ? ClampHeight(Prefs.Height) : _heights[0];
            _view = new ChatWindowView(Root.HudLayer, Root.Positions, WindowTree, Style, Skin, height);
            _view.Locked = Prefs.Locked;
            _tabs = new ChatTabs(_view, Root.Dialogs, Prefs);
            _view.HeightButton.clicked += CycleHeight;
            _view.ResizeHandle.AddManipulator(new ChatHeightDrag(() => _view.Height, DragHeight, SaveHeight));
            _view.ModeButton.clicked += ToggleChatMode;
            _view.GearButton.clicked += () => _tabs.OpenActiveMenu(_view.GearButton.worldBound.position);
            _view.LockButton.clicked += () => _view.Locked = Prefs.Locked = !_view.Locked;
            _heightAction = Input != null && Input.Actions != null ? Input.Actions.FindAction(HeightActionName) : null;
            _scrollAction = Input != null && Input.Actions != null ? Input.Actions.FindAction(ScrollActionName) : null;
            _whispers = new WhisperWindows(Root, WhisperTree, Style, Send, SentLines);
            _macros = new MacroWindow(Root, MacroTree, Style, Prefs);
            EmoteSprites ??= (_emoteLoader = new EmoteSpriteLoader()).Load;
            _emoteList = new EmoteListWindow(Root, EmoteListTree, Style, Emotes, EmoteSprites,
                type => _listened?.Chat.RequestEmote(type));
            _roomCreate = new RoomCreateWindow(Root, RoomCreateTree, Style, Skin, () => _listened?.Rooms);
            _roomWindow = new RoomWindow(Root, RoomTree, Style, () => _listened?.Rooms, Send, SentLines, _roomCreate.Edit);
            if (Input != null && Input.Actions != null)
            {
                HotbarBinder.MapKeys(Input.Actions.FindAction(PanelsActionName), _panelKeys);
                HotbarBinder.MapKeys(Input.Actions.FindAction(MacroActionName), _macroKeys);
            }

            _announcement = new AnnouncementView(Root.Overlay, AnnouncementTree, Style);
            // Balões e placas ficam acima da cabeça inteira; o emote segue no topo do corpo.
            UnitHead emoteHead = Head ?? HeadOfWorld;
            Head ??= OverHeadOfWorld;
            CameraSource ??= () => Camera.main;
            // Antes dos balões, que ficam desenhados por cima das placas.
            _roomPlates = gameObject.AddComponent<RoomPlatesView>();
            _roomPlates.Init(Root, RoomPlateTree, Style, Head, CameraSource, () => _listened?.Rooms);
            _balloons = gameObject.AddComponent<BalloonsView>();
            _balloons.Init(Root.WorldLayer, BalloonTree, Style, Head, CameraSource);
            _emotes = gameObject.AddComponent<EmoteView>();
            _emotes.Init(EmoteSprites, emoteHead, CameraSource, World.UnitMaterial);
            _view.RecipientsButton.clicked += ShowRecipients;
            _view.DestinationButton.clicked += ShowDestinations;
            _view.Message.AddManipulator(new ChatFieldKeys(NpcDialogOpen, SentLines, () => FocusAll(_view.Recipient)));
            _view.Recipient.AddManipulator(new ChatFieldKeys(NpcDialogOpen, RecipientHistory, () => FocusAll(_view.Message)));
            World.WorldLeft += OnWorldLeft;
            World.MapChanged += OnMapChanged;
            if (Input != null) Input.PlayerContextRequested += ShowPlayerMenu;
            else Debug.LogWarning("[World] chat binder without OwnInput: no player menu on the map");
            Ui.LettersReserved = () => AlwaysFocused;
            // As pilhas não têm remoção: o registro é um só, e os tratadores consultam o estado.
            Root.Keyboard.Submit.Register(SubmitPriority, OnSubmit);
            Ui.Escape.Register(EscapePriority, OnEscape);
            Ui.Escape.Register(MenuEscapePriority, UiContextMenu.TryEscape);

            _messageLoad = ClientMessageTable.LoadAsync();
            _messageLoad.Completed += OnMessagesLoaded;
            _itemLoad = ItemDatabase.LoadAsync();
            _itemLoad.Completed += OnItemsLoaded;
        }

        void Update()
        {
            WorldSession session = World.Session;
            if (session != _listened) Listen(session);
            // SPEC-0031 FR-12: sem grupo o destino volta a "todos", e não retorna ao entrar em outro.
            if (!InParty) _destination = ChatDestination.All;
            _roomWindow.Sync();
            _roomCreate.Sync();
            ReadHeightKey();
            ReadScrollKeys();
            ReadAltKeys();
            _view.Shown = Ui.InGame && WindowVisible;
            UpdateBar();
        }

        void LateUpdate()
        {
            // O Reset do histórico não avisa: a janela percebe que a aba ficou vazia.
            if (_listened != null && _listened.Chat.Log.Tabs[_tabs.Active].Lines.Count == 0) _view.Clear();
            if (MustRefocus()) _view.Message.Focus();
            UpdateBar();
        }

        // FR-2, FR-38: no modo do Enter a barra e o ícone só acendem enquanto se digita nela. Só compara referências.
        void UpdateBar()
        {
            VisualElement focused = FocusedTextField();
            bool typing = AlwaysFocused || focused == _view.Message || focused == _view.Recipient;
            _view.BarShown = typing;
            _view.ChatMode = typing;
        }

        // FR-38: o mesmo que o /bm. Saindo do sempre focado o campo perde o foco, para a barra se esconder.
        void ToggleChatMode()
        {
            bool wasAlwaysFocused = AlwaysFocused;
            Send("/bm", null);
            if (!wasAlwaysFocused) return;

            _view.Message.Blur();
            _view.Recipient.Blur();
        }

        // FR-33; PLAN-0022 4.5: no modo sempre focado o foco volta ao campo, sem tirá-lo de um diálogo, de outro campo nem de
        // um clique ou arrasto em andamento.
        bool MustRefocus()
        {
            if (!AlwaysFocused || !Ui.InGame) return false;
            return !Root.Keyboard.Held && FocusedTextField() == null && !MouseButtonPressed();
        }

        static bool MouseButtonPressed()
        {
            Mouse mouse = Mouse.current;
            return mouse != null &&
                   (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed);
        }

        void Listen(WorldSession session)
        {
            Unlisten();
            _listened = session;
            if (session == null)
            {
                _tabs.Attach(null);
                return;
            }

            session.Chat.UseTexts(Message, ItemName);
            if (Settings != null) session.Chat.UseJokeLines(Settings.FrostJokeLines, Settings.ScreamLines);
            if (Emotes != null)
                session.Chat.UseEmotes(Array.ConvertAll(Emotes.Entries, e => (e.Type, e.Command, e.Aliases)));
            // Antes do UsePrefs, que lê as opções guardadas e avisa.
            session.Chat.Options.Changed += OnOptionsChanged;
            session.Chat.UsePrefs(Prefs);
            session.Chat.UseCurrentTab(() => _tabs.Active);
            // FR-31: as ferramentas de dev ficam no objeto do mundo; este assembly não as conhece.
            session.Chat.UseCommandSources(() => World.GetComponents<IChatCommandSource>());
            // FR-23: o comando abre uma janela, que o assembly do mundo não conhece.
            session.Chat.Commands.Add("/chat", "abre a criação de sala de chat (também Alt+C)", _ =>
            {
                _roomCreate.Open();
                return null;
            });
            session.Chat.Commands.Add("/emotion", "abre a lista de emotes (também Alt+L)", _ =>
            {
                _emoteList.Open();
                return null;
            });
            // FR-28: a janela só fecha quando o servidor tira o personagem da sala.
            session.Chat.Commands.Add("/q", "sai da sala de chat", _ =>
            {
                session.Rooms.Leave();
                return null;
            });
            session.Chat.Log.Added += OnLineAdded;
            session.Chat.Whispered += OnWhispered;
            session.Chat.Announced += OnAnnounced;
            session.Chat.Spoke += OnSpoke;
            session.Chat.Emoted += OnEmoted;
            session.Chat.RoomLine += _roomWindow.Add;
            // FR-37: só a entrada de outra pessoa (0x00DC); a lista recebida ao entrar (0x00DB) não dispara o evento.
            session.Rooms.MemberEntered += PlayButtonSound;
            _tabs.Attach(session.Chat.Log);
        }

        void Unlisten()
        {
            if (_listened != null)
            {
                _listened.Chat.Options.Changed -= OnOptionsChanged;
                _listened.Chat.Log.Added -= OnLineAdded;
                _listened.Chat.Whispered -= OnWhispered;
                _listened.Chat.Announced -= OnAnnounced;
                _listened.Chat.Spoke -= OnSpoke;
                _listened.Chat.Emoted -= OnEmoted;
                _listened.Chat.RoomLine -= _roomWindow.Add;
                _listened.Rooms.MemberEntered -= PlayButtonSound;
            }

            _listened = null;
        }

        void OnLineAdded(int tab, ChatLine line, bool dropped)
        {
            if (tab != _tabs.Active) return;
            // Sai a descartada pelo anel e, depois de um Reset, o que era do personagem anterior.
            _view.Add(line, _listened.Chat.Log.Tabs[tab].Lines.Count);
        }

        // FR-11, FR-17: o sussurro também vai para a conversa 1:1 do nome. Só o recebido conta (a recusa de um envio, não).
        // Abrir a janela depende da opção de contato ou de não-contato; "alguém novo" (sem conversa aberta e não ouvido desde
        // a entrada no mundo) toca o som uma vez se "Avisar" estiver ligado, com a janela aberta ou não.
        void OnWhispered(string name, ChatLine line, bool received)
        {
            if (received)
            {
                bool open = _whispers.IsOpen(name);
                bool firstTime = _heard.Add(name);
                bool contact = IsContact(name);
                if (!open && (contact ? Prefs.OpenOnContactWhisper : Prefs.OpenOnStrangerWhisper)) _whispers.Open(name);
                if (!open && firstTime && Prefs.NotifyOnWhisper) PlayButtonSound();
            }

            _whispers.Add(name, line);
        }

        // Sem diferenciar caixa.
        bool IsContact(string name)
        {
            if (_listened?.Friends == null) return false;
            foreach (Friend friend in _listened.Friends.List)
                if (string.Equals(friend.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // FR-14: vale também com a janela do chat escondida.
        void OnAnnounced(string text, uint color) => _announcement.Show(text, color,
            Settings != null ? Settings.AnnouncementSeconds : ChatSettings.DefaultAnnouncementSeconds);

        // ---- balões e emotes ----

        // FR-9: valem também com a janela do chat escondida.
        void OnSpoke(uint unit, string text) => _balloons.Say(unit, text,
            Settings != null ? Settings.BalloonSeconds : ChatSettings.DefaultBalloonSeconds);

        // FR-20: valem também com a janela do chat escondida.
        void OnEmoted(uint unit, int type) => _emotes.Show(unit, type);

        bool HeadOfWorld(uint id, Camera camera, out Vector3 head) => UnitHeads.Of(World.Presenter, id, camera, out head);

        bool OverHeadOfWorld(uint id, Camera camera, out Vector3 head) => UnitHeads.Over(World.Presenter, id, camera, out head);

        // As unidades do mapa anterior ficaram para trás.
        void OnMapChanged(MapData map)
        {
            _balloons.Clear();
            _emotes.Clear();
        }

        // Nulos até os dados carregarem: o chat mostra o número no lugar.
        internal string Message(int id) => _messages != null && _messages.TryGet(id, out string text) ? text : null;

        string ItemName(uint id, bool identified) => _items?.Name(id, identified);

        // ---- rolagem ----

        // FR-4: Page Up e Page Down, também digitando.
        void ReadScrollKeys()
        {
            if (_scrollAction == null || !_scrollAction.WasPressedThisFrame() || !Ui.ShortcutsAllowed || !_view.Shown) return;

            _view.Page(_scrollAction.ReadValue<float>() < 0f ? -1 : 1);
        }

        // ---- painéis e macros ----

        // FR-21 a FR-23; PLAN-0022 4.5, 4.8: Alt+L abre e fecha a lista de emotes, Alt+M os macros, Alt+C a criação de sala,
        // e Alt+1 a Alt+0 entram no chat como se digitados; valem também digitando. Com Ctrl é o AltGr ou um atalho de dev.
        void ReadAltKeys()
        {
            if (!Ui.ShortcutsAllowed) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.altKey.isPressed || keyboard.ctrlKey.isPressed) return;

            KeyControl emotes = _panelKeys[EmotePanelKey];
            if (emotes != null && emotes.wasPressedThisFrame) _emoteList.Toggle();

            KeyControl macros = _panelKeys[MacroPanelKey];
            if (macros != null && macros.wasPressedThisFrame) _macros.Toggle();

            KeyControl room = _panelKeys[RoomPanelKey];
            if (room != null && room.wasPressedThisFrame) _roomCreate.Toggle();

            for (int slot = 0; slot < _macroKeys.Length; slot++)
            {
                KeyControl key = _macroKeys[slot];
                if (key != null && key.wasPressedThisFrame) Send(Prefs.GetMacro(slot), null);
            }
        }

        // ---- altura e visibilidade ----

        // FR-5: F10 cicla a altura e Alt+F10 esconde e mostra; valem também digitando. Com Ctrl a tecla é de outro atalho
        // (AltGr, HUD de dev).
        void ReadHeightKey()
        {
            if (_heightAction == null || !_heightAction.WasPressedThisFrame() || !Ui.ShortcutsAllowed) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || keyboard.ctrlKey.isPressed) return;

            if (keyboard.altKey.isPressed) WindowVisible = !WindowVisible;
            else if (WindowVisible) CycleHeight();
        }

        // O próximo passo acima da altura atual (que pode ter sido arrastada); depois do maior, o menor.
        void CycleHeight()
        {
            float smallest = float.MaxValue, next = float.MaxValue;
            foreach (float step in _heights)
            {
                smallest = Mathf.Min(smallest, step);
                if (step > _view.Height + 0.5f) next = Mathf.Min(next, step);
            }

            _view.Resize(next < float.MaxValue ? next : smallest);
            SaveHeight();
        }

        // FR-38: com o cadeado fechado a borda não muda a altura; o F10 e o botão continuam.
        void DragHeight(float height)
        {
            if (!_view.Locked) _view.Resize(ClampHeight(height));
        }

        float ClampHeight(float height)
        {
            float smallest = float.MaxValue, largest = float.MinValue;
            foreach (float step in _heights)
            {
                smallest = Mathf.Min(smallest, step);
                largest = Mathf.Max(largest, step);
            }

            return Mathf.Clamp(height, smallest, largest);
        }

        void SaveHeight()
        {
            Prefs.Height = _view.Height;
            _view.SavePosition();
        }

        // ---- sussurro ----

        // FR-10: escolher um destinatário preenche o campo e não abre a 1:1 (D12).
        void ShowRecipients()
        {
            string current = _view.Recipient.value.Trim();
            var items = new List<UiMenuItem>();
            if (_listened != null)
            {
                foreach (string name in _listened.Chat.RecentTargets) items.Add(Recipient(name, name, name == current));
            }

            // Por último, a opção vazia: tira o destinatário e a mensagem volta a ser fala.
            items.Add(Recipient("\u00a0", string.Empty, current.Length == 0));

            // Acima do campo e na largura dele com o botão, como no cliente original.
            Rect field = _view.Recipient.worldBound;
            UiContextMenu.ShowAbove(field.position, _view.RecipientsButton.worldBound.xMax - field.x, items);
        }

        UiMenuItem Recipient(string text, string name, bool selected) => new UiMenuItem(text, () =>
        {
            _view.Recipient.value = name;
            // Quem escolhe no menu está digitando: a barra continua.
            _view.Message.Focus();
        }, isSelected: selected);

        // FR-10: o Tab leva ao outro campo já com o texto todo selecionado, para digitar por cima.
        static void FocusAll(TextField field)
        {
            field.Focus();
            // Pedido de dentro do evento da tecla, o foco só muda depois dele, e a seleção também.
            field.schedule.Execute(field.SelectAll);
        }

        // FR-10: os destinatários que as setas percorrem, do mais antigo ao mais novo (o RecentTargets é o contrário).
        IReadOnlyList<string> RecipientHistory()
        {
            if (_listened == null) return null;

            var names = new List<string>(_listened.Chat.RecentTargets);
            names.Reverse();
            return names;
        }

        // ---- destino das falas ----

        bool InParty => _listened != null && _listened.Party.InParty;

        // FR-35; SPEC-0031 FR-12: "grupo" só dentro de um. A SPEC-0037 habilita o clã.
        void ShowDestinations() => UiContextMenu.Show(_view.DestinationButton.worldBound.position, new[]
        {
            Destination("Enviar p/ todos", ChatDestination.All),
            Destination("Enviar p/ grupo", ChatDestination.Party, InParty),
            new UiMenuItem("Enviar p/ Clã", null, enabled: false),
        });

        UiMenuItem Destination(string text, ChatDestination destination, bool enabled = true) => new UiMenuItem(text, () =>
        {
            _destination = destination;
            _view.Message.Focus();
        }, enabled: enabled, isChecked: _destination == destination);

        void Send(string text, string whisperTo) => _listened?.Chat.Submit(text, whisperTo);

        IReadOnlyList<string> SentLines() => _listened?.Chat.SentLines;

        // ---- menu do jogador ----

        // FR-36; PLAN-0022 4.11: o ponteiro vem em pixels de tela, com a origem embaixo; o menu quer o painel.
        void ShowPlayerMenu(uint unit, Vector2 screen)
        {
            IPanel panel = Root.Overlay.panel;
            if (_listened == null || panel == null) return;

            string name = NameOf(unit);
            if (name == null) _listened.Names.Request(unit);
            UiContextMenu.Show(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y)),
                PlayerMenu.Build(new PlayerMenuTarget(unit, name)));
        }

        string NameOf(uint unit) =>
            _listened != null && _listened.Names.TryGet(unit, out UnitName known) && !string.IsNullOrEmpty(known.Name)
                ? known.Name
                : null;

        // O nome pode ter chegado com o menu aberto; sem ele a opção só o pede de novo. Também das opções de outras specs.
        internal void WithName(in PlayerMenuTarget target, Action<string> act)
        {
            string name = NameOf(target.UnitId) ?? target.Name;
            if (name != null) act(name);
            else _listened?.Names.Request(target.UnitId);
        }

        // FR-12: o mesmo caminho do /ex digitado.
        void Block(string name) => Send("/ex " + name, null);

        // ---- som ----

        // FR-11, FR-37; PLAN-0022 4.6, D13: o som de botão. Sem o cue (avisado no Start) não toca nada.
        internal void PlayButtonSound()
        {
            if (Settings != null && Settings.ButtonSound != null) Sounds.PlayUi(Settings.ButtonSound);
        }

        // ---- teclado ----

        bool NpcDialogOpen() => _listened != null && _listened.NpcDialog.IsOpen;

        // FR-2: um só tratador para o Enter nos campos de chat (PLAN-0022 4.5).
        bool OnSubmit()
        {
            VisualElement focused = FocusedTextField();
            if (focused == _view.Message)
            {
                SendOrLeave();
                return true;
            }
            // O nome digitado, o Enter leva à mensagem.
            if (focused == _view.Recipient)
            {
                _view.Message.Focus();
                return true;
            }
            // O campo de 1:1 vale também com a janela do chat escondida.
            if (_whispers.TrySubmit(focused)) return true;
            if (_roomCreate.TrySubmit(focused)) return true;
            if (_roomWindow.TrySubmit(focused)) return true;
            if (focused != null || !_view.Shown) return false;

            _view.Message.Focus();
            return true;
        }

        void SendOrLeave()
        {
            string text = _view.Message.value;
            if (text.Length == 0)
            {
                // FR-33: no sempre focado não há de onde sair.
                if (!AlwaysFocused) _view.Message.Blur();
                return;
            }

            _view.Message.value = string.Empty;
            // O destino é do campo de mensagem; os macros, as 1:1 e a sala seguem pelo Send.
            _listened?.Chat.Submit(text, _view.Recipient.value.Trim(), _destination);
        }

        bool OnEscape()
        {
            // FR-33: no sempre focado o Esc age como fora do campo e não tira o foco.
            if (AlwaysFocused) return false;
            VisualElement focused = FocusedTextField();
            if (focused != _view.Message && focused != _view.Recipient) return false;
            focused.Blur();
            return true;
        }

        // O foco pode estar num filho do campo.
        VisualElement FocusedTextField()
        {
            IPanel panel = _view.Root.panel;
            for (var element = panel?.focusController?.focusedElement as VisualElement; element != null; element = element.parent)
            {
                if (element.ClassListContains(TextInputBaseField<string>.ussClassName)) return element;
            }

            return null;
        }

        // ---- ciclo de vida ----

        // Outro personagem: o que estava sendo digitado fica para trás. A troca de mapa não passa por aqui.
        void OnWorldLeft()
        {
            UiContextMenu.Hide();
            _view.Message.Blur();
            _view.Message.value = string.Empty;
            _view.Recipient.Blur();
            _view.Recipient.value = string.Empty;
            _whispers.Reset();
            _heard.Clear();
            _roomCreate.Close();
            _announcement.Hide();
            _balloons.Clear();
            _emotes.Clear();
        }

        void OnMessagesLoaded(AsyncOperationHandle<ClientMessageTable> load)
        {
            if (_destroyed) Release(ref _messageLoad);
            else if (load.Status == AsyncOperationStatus.Succeeded) _messages = load.Result;
            else Debug.LogError("[World] no client messages, chat table messages are numbers: " + load.OperationException?.Message);
        }

        void OnItemsLoaded(AsyncOperationHandle<ItemDatabase> load)
        {
            if (_destroyed) ReleaseItems();
            else if (load.Status == AsyncOperationStatus.Succeeded) _items = load.Result;
            else Debug.LogError("[World] no item data, item gains in the chat are not named: " + load.OperationException?.Message);
        }

        void OnDestroy()
        {
            _destroyed = true;
            // O que ainda está carregando é solto pelo próprio Completed.
            if (!Pending(_messageLoad)) Release(ref _messageLoad);
            if (!Pending(_itemLoad)) ReleaseItems();
            // Start não rodou ou desistiu: nada mais foi criado.
            if (_view == null) return;

            UiContextMenu.Hide();
            if (World != null)
            {
                World.WorldLeft -= OnWorldLeft;
                World.MapChanged -= OnMapChanged;
            }

            if (Input != null) Input.PlayerContextRequested -= ShowPlayerMenu;
            if (Ui != null) Ui.LettersReserved = null;
            Unlisten();
            // Um Start interrompido no meio deixa parte nula.
            _whispers?.Dispose();
            _macros?.Dispose();
            _emoteList?.Dispose();
            _roomCreate?.Dispose();
            _roomWindow?.Dispose();
            _announcement?.Dispose();
            if (_roomPlates != null) Destroy(_roomPlates);
            if (_balloons != null) Destroy(_balloons);
            if (_emotes != null) Destroy(_emotes);
            _emoteLoader?.Dispose();
            _view.Root.RemoveFromHierarchy();
        }

        static bool Pending<T>(AsyncOperationHandle<T> load) => load.IsValid() && !load.IsDone;

        static void Release<T>(ref AsyncOperationHandle<T> load)
        {
            if (load.IsValid()) Addressables.Release(load);
            load = default;
        }

        // O banco segura o handle da tabela e o handle da carga segura o seu: os dois são soltos.
        void ReleaseItems()
        {
            _items = null;
            if (_itemLoad.IsValid() && _itemLoad.Status == AsyncOperationStatus.Succeeded) _itemLoad.Result.Release();
            Release(ref _itemLoad);
        }
    }
}
