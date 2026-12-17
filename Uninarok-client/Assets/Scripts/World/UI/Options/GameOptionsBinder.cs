using System;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
using Uninarok.Audio;
using Uninarok.CameraRig;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-8 a FR-13; plano §4.3, §4.5, §4.10. Liga as opções à tela e ao som: carrega as preferências no Awake (já na
    // tela de login) e aplica o áudio, o cursor, o zoom afastado e o vídeo guardado. As janelas de opções abrem por Open e
    // Toggle. Thread principal.
    [DisallowMultipleComponent]
    public sealed class GameOptionsBinder : MonoBehaviour
    {
        public WorldBootstrap World;
        public UiRoot Root;
        public UiWorldBinder Ui;

        /// <summary>A janela de informações básicas: seus botões Opções e Atalhos abrem as janelas (FR-2). Opcional.</summary>
        public BasicInfoBinder BasicInfo;

        /// <summary><c>UI/Options/OptionsGame.uxml</c>: o conteúdo da janela das opções de jogo.</summary>
        public VisualTreeAsset GameTree;

        /// <summary><c>UI/Options/OptionsAudio.uxml</c>: o conteúdo da janela das opções de áudio.</summary>
        public VisualTreeAsset AudioTree;

        /// <summary><c>UI/Options/Options.uss</c>: o estilo das janelas de opções.</summary>
        public StyleSheet Style;

        /// <summary><c>UI/Options/OptionsVideo.uxml</c>: o conteúdo da janela das opções de vídeo.</summary>
        public VisualTreeAsset VideoTree;

        /// <summary><c>UI/Options/OptionsKeys.uxml</c>: o conteúdo da janela de atalhos.</summary>
        public VisualTreeAsset KeysTree;

        /// <summary><c>UI/Options/KeyRow.uxml</c>: a linha clonada para cada ação da lista de atalhos.</summary>
        public VisualTreeAsset KeyRowTree;

        // O modelo de vídeo: nasce no Awake, com a tela e as prefs reais (os testes trocam antes do Awake pelo VideoFactory).
        public VideoModel Video { get; private set; }

        /// <summary>Onde o modelo de vídeo nasce; os testes trocam antes do Awake (componente criado inativo).</summary>
        internal Func<VideoModel> VideoFactory { get; set; }

        /// <summary>As preferências lidas no Awake; os testes trocam antes do Awake.</summary>
        internal IGameOptionsPrefs Prefs { get; set; }

        bool _confined;
        OptionsWindowGame _game;
        OptionsWindowAudio _audio;
        OptionsWindowVideo _video;
        OptionsWindowKeys _keys;
        WorldSession _session;

        void Awake()
        {
            if (World == null)
            {
                Debug.LogWarning("[World] game options binder without WorldBootstrap: the options are not applied");
                enabled = false;
                return;
            }

            World.Options.Load(Prefs ?? new PlayerPrefsGameOptionsPrefs());
            // SPEC-0024 FR-16 (plano §4.8, §5): a instância única das teclas nasce aqui (o WorldBootstrap, no assembly View, não
            // enxerga as prefs reais) e sobrevive a trocas de personagem e de mapa.
            if (World.Keys == null) World.Keys = new KeyBindings(new PlayerPrefsKeyBindingsPrefs(), new InputKeyboardState());
            Video = VideoFactory != null ? VideoFactory() : new VideoModel(new ScreenDriver(), new PlayerPrefsVideoPrefs());
            Video.ApplySaved();
            World.Options.Changed += OnChanged;
            // SPEC-0024 FR-2: os botões de janela do menu (RestartPromptView) abrem a janela; o menu já fica na tela.
            if (Ui != null && Ui.Prompt != null) Ui.Prompt.OpenOptionsRequested += OnOpenOptionsRequested;
            ApplyAll();
        }

        void Start()
        {
            // FR-2: os botões Opções e Atalhos do menu da tela; o tooltip mostra a tecla da ação (Options) e acompanha o remapeamento.
            if (BasicInfo != null)
            {
                BasicInfo.RegisterKey(GameMenuButton.Options, () => Toggle(OptionsWindow.Game), KeyActions.Options);
                BasicInfo.Register(GameMenuButton.Shortcuts, () => Toggle(OptionsWindow.Keys), null);
            }
        }

        void Update()
        {
            // FR-18: o atalho abre e fecha a janela de jogo; não vale digitando no chat (ShortcutsAllowed).
            if (World.Keys != null && (Ui == null || Ui.ShortcutsAllowed) && World.Keys.WasPressed(KeyActions.Options))
                Toggle(OptionsWindow.Game);

            // O mixer pode ignorar um volume escrito no Awake: reaplica o áudio ao ligar a sessão.
            WorldSession session = World.Session;
            if (session != _session)
            {
                _session = session;
                ApplyAudio();
            }

            // FR-11: o prazo corre em tempo não escalado, só enquanto se espera a confirmação.
            if (Video != null && Video.Waiting && Video.Tick(Time.unscaledDeltaTime)) _video?.OnDeadline();

            // FR-16: a captura de tecla lê o teclado por quadro; sem a janela de atalhos não há nada a fazer.
            _keys?.Update();
        }

        /// <summary>SPEC-0024 plano §4.10: abre a janela (a cria na primeira vez). Sem UiRoot ou sem o UXML, não faz nada.</summary>
        public void Open(OptionsWindow window)
        {
            if (window == OptionsWindow.Game) Game()?.Open();
            else if (window == OptionsWindow.Video) Video_()?.Open();
            else if (window == OptionsWindow.Audio) Audio()?.Open();
            else if (window == OptionsWindow.Keys) Keys()?.Open();
        }

        /// <summary>Abre a janela se estiver fechada; fecha se estiver aberta.</summary>
        public void Toggle(OptionsWindow window)
        {
            if (window == OptionsWindow.Game) Game()?.Toggle();
            else if (window == OptionsWindow.Video) Video_()?.Toggle();
            else if (window == OptionsWindow.Audio) Audio()?.Toggle();
            else if (window == OptionsWindow.Keys) Keys()?.Toggle();
        }

        OptionsWindowGame Game()
        {
            if (_game == null && World != null && Root != null && GameTree != null)
                _game = new OptionsWindowGame(Root, GameTree, Style, World.Options);
            return _game;
        }

        OptionsWindowVideo Video_()
        {
            if (_video == null && Video != null && Root != null && VideoTree != null)
                _video = new OptionsWindowVideo(Root, VideoTree, Style, Video);
            return _video;
        }

        OptionsWindowAudio Audio()
        {
            if (_audio == null && World != null && Root != null && AudioTree != null)
                _audio = new OptionsWindowAudio(Root, AudioTree, Style, World.Options);
            return _audio;
        }

        OptionsWindowKeys Keys()
        {
            if (_keys == null && World != null && World.Keys != null && Root != null && KeysTree != null && KeyRowTree != null)
                _keys = new OptionsWindowKeys(Root, KeysTree, KeyRowTree, Style, World.Keys);
            return _keys;
        }

        void OnApplicationFocus(bool focus)
        {
            if (World != null && enabled) ApplyCursor(focus);
        }

        // O nome do botão do menu (RestartPromptView).
        void OnOpenOptionsRequested(string button)
        {
            if (button == "open-keys") Open(OptionsWindow.Keys);
            else
            if (button == "open-game") Open(OptionsWindow.Game);
            else if (button == "open-video") Open(OptionsWindow.Video);
            else if (button == "open-audio") Open(OptionsWindow.Audio);
        }

        void OnDestroy()
        {
            _game?.Dispose();
            _audio?.Dispose();
            _video?.Dispose();
            _keys?.Dispose();
            if (Ui != null && Ui.Prompt != null) Ui.Prompt.OpenOptionsRequested -= OnOpenOptionsRequested;
            if (World != null) World.Options.Changed -= OnChanged;
            if (_confined) Cursor.lockState = CursorLockMode.None;
        }

        void OnChanged() => ApplyAll();

        void ApplyAll()
        {
            ApplyAudio();
            ApplyCursor(Application.isFocused);
            ApplyCamera();
        }

        // Cada canal do SoundSystem, mais o silêncio sem foco da música.
        void ApplyAudio()
        {
            GameOptions options = World.Options;
            foreach (SoundChannel channel in Enum.GetValues(typeof(SoundChannel)))
                SoundSystem.SetChannel(channel, options.IsOn(channel), options.Volume(channel) / (float)GameOptions.MaxVolume);
            SoundSystem.Music.MuteWhenUnfocused = options.Get(GameOption.MuteUnfocused);
        }

        // FR-9: prender o mouse vale com o app em foco; só desfaz o que este binder fez.
        void ApplyCursor(bool focused)
        {
            bool confine = focused && World.Options.Get(GameOption.ConfineMouse);
            if (confine) Cursor.lockState = CursorLockMode.Confined;
            else if (_confined) Cursor.lockState = CursorLockMode.None;
            _confined = confine;
        }

        void ApplyCamera()
        {
            if (World.CameraRig != null) World.CameraRig.FarZoom = World.Options.Get(GameOption.FarZoom);
        }
    }
}
