using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.Audio;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-12, FR-13; plano §4.4, §4.10. A janela das opções de áudio: seis linhas (caixa e barra 0-127 por canal),
    // "Silenciar sem foco" e o botão Padrão (confirma antes de restaurar). Mudar um controle escreve no GameOptions, que o
    // GameOptionsBinder aplica ao SoundSystem no Changed (se ouve na hora). Relê no Changed, só escrevendo no controle quando
    // o valor difere (sem alocação por frame). Thread principal.
    internal sealed class OptionsWindowAudio : IDisposable
    {
        public const string Id = "options.audio";
        static readonly Vector2 DefaultPosition = new Vector2(340f, 180f);

        // Ordem do SoundChannel: a linha de cada um se chama "row-<nome em minúsculas>".
        static readonly SoundChannel[] Channels =
        {
            SoundChannel.General, SoundChannel.Music, SoundChannel.Ambient,
            SoundChannel.Effects, SoundChannel.Units, SoundChannel.Interface,
        };

        readonly UiRoot _root;
        readonly GameOptions _options;
        readonly UiWindow _window;
        readonly Toggle[] _on = new Toggle[Channels.Length];
        readonly Slider[] _volume = new Slider[Channels.Length];
        readonly Toggle _mute;

        // tree: UI/Options/OptionsAudio.uxml.
        public OptionsWindowAudio(UiRoot root, VisualTreeAsset tree, StyleSheet styles, GameOptions options)
        {
            _root = root;
            _options = options;
            UiWindow registered = root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(Id);
            _window = registered ?? new UiWindow(Id, "Opções de áudio", root.Skin);
            _window.AddToClassList("options-window");
            if (styles != null) _window.styleSheets.Add(styles);
            // Os controles do dono anterior ligam no GameOptions dele: são refeitos.
            _window.Content.Clear();
            tree.CloneTree(_window.Content);

            for (int i = 0; i < Channels.Length; i++)
            {
                SoundChannel channel = Channels[i];
                VisualElement row = _window.Content.Q("row-" + channel.ToString().ToLowerInvariant());
                Toggle on = row.Q<Toggle>("on");
                Slider volume = row.Q<Slider>("volume");
                on.RegisterValueChangedCallback(e => _options.SetOn(channel, e.newValue));
                volume.RegisterValueChangedCallback(e => _options.SetVolume(channel, Mathf.RoundToInt(e.newValue)));
                _on[i] = on;
                _volume[i] = volume;
            }

            _mute = _window.Content.Q<Toggle>("opt-muteunfocused");
            _mute.RegisterValueChangedCallback(e => _options.Set(GameOption.MuteUnfocused, e.newValue));
            _window.Content.Q<Button>("reset").clicked += AskReset;

            if (registered == null) root.Windows.Add(_window, DefaultPosition);
            options.Changed += Refresh;
            Refresh();
        }

        public bool IsOpen => _window.IsOpen;

        public void Open()
        {
            Refresh();
            _root.Windows.Open(_window);
        }

        public void Toggle()
        {
            if (_window.IsOpen) _root.Windows.Close(_window);
            else Open();
        }

        // A janela fica na camada, fechada: é por lá que o próximo dono a encontra.
        public void Dispose()
        {
            _options.Changed -= Refresh;
            _root.Windows.Close(_window);
        }

        // FR-13: só restaura depois do OK.
        void AskReset() => _root.Dialogs.Confirm("Restaurar as opções de áudio para o padrão?", _options.ResetAudio);

        // Só escreve no controle quando o valor difere (sem notificar: não volta ao GameOptions).
        void Refresh()
        {
            for (int i = 0; i < Channels.Length; i++)
            {
                bool on = _options.IsOn(Channels[i]);
                if (_on[i].value != on) _on[i].SetValueWithoutNotify(on);
                int volume = _options.Volume(Channels[i]);
                if (Mathf.RoundToInt(_volume[i].value) != volume) _volume[i].SetValueWithoutNotify(volume);
            }

            bool mute = _options.Get(GameOption.MuteUnfocused);
            if (_mute.value != mute) _mute.SetValueWithoutNotify(mute);
        }
    }
}
