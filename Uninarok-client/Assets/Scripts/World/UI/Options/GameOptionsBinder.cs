using System;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.CameraRig;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-8 a FR-13; plano §4.3, §4.5, §4.10. Liga as opções à tela e ao som: carrega as preferências no Awake (já na
    // tela de login) e aplica o áudio, o cursor, o zoom afastado e o vídeo guardado. As janelas de opções chegam em outras
    // tasks. Thread principal.
    [DisallowMultipleComponent]
    public sealed class GameOptionsBinder : MonoBehaviour
    {
        public WorldBootstrap World;
        public UiRoot Root;
        public UiWorldBinder Ui;

        // O modelo de vídeo: nasce no Awake, com a tela e as prefs reais (os testes trocam antes do Awake pelo VideoFactory).
        public VideoModel Video { get; private set; }

        /// <summary>Onde o modelo de vídeo nasce; os testes trocam antes do Awake (componente criado inativo).</summary>
        internal Func<VideoModel> VideoFactory { get; set; }

        /// <summary>As preferências lidas no Awake; os testes trocam antes do Awake.</summary>
        internal IGameOptionsPrefs Prefs { get; set; }

        bool _confined;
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
            Video = VideoFactory != null ? VideoFactory() : new VideoModel(new ScreenDriver(), new PlayerPrefsVideoPrefs());
            Video.ApplySaved();
            World.Options.Changed += OnChanged;
            ApplyAll();
        }

        void Update()
        {
            // O mixer pode ignorar um volume escrito no Awake: reaplica o áudio ao ligar a sessão.
            WorldSession session = World.Session;
            if (session != _session)
            {
                _session = session;
                ApplyAudio();
            }

            // FR-11: o prazo corre em tempo não escalado, só enquanto se espera a confirmação.
            if (Video != null && Video.Waiting && Video.Tick(Time.unscaledDeltaTime)) Root?.Dialogs?.TryEscape();
        }

        void OnApplicationFocus(bool focus)
        {
            if (World != null && enabled) ApplyCursor(focus);
        }

        void OnDestroy()
        {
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
