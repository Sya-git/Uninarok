using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-11; plano §4.5, §4.10, §9. A janela das opções de vídeo: menu de resoluções, tela cheia, Aplicar e Padrão.
    // Aplicar usa o VideoModel e abre o diálogo "Manter esta configuração de vídeo?": OK mantém, Esc ou o fim do prazo revertem.
    // Padrão (D6) só muda a escolha, depois de confirmar; o Aplicar a efetiva. Thread principal.
    internal sealed class OptionsWindowVideo : IDisposable
    {
        public const string Id = "options.video";
        static readonly Vector2 DefaultPosition = new Vector2(300f, 160f);

        readonly UiRoot _root;
        readonly VideoModel _video;
        readonly UiWindow _window;
        readonly DropdownField _resolution;
        readonly Toggle _fullscreen;
        // O diálogo de confirmação, para saber se ainda é o topo quando o prazo acaba.
        object _dialog;

        // tree: UI/Options/OptionsVideo.uxml.
        public OptionsWindowVideo(UiRoot root, VisualTreeAsset tree, StyleSheet styles, VideoModel video)
        {
            _root = root;
            _video = video;
            UiWindow registered = root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(Id);
            _window = registered ?? new UiWindow(Id, "Opções de vídeo", root.Skin);
            _window.AddToClassList("options-window");
            if (styles != null) _window.styleSheets.Add(styles);
            // Os controles do dono anterior ligam no VideoModel dele: são refeitos.
            _window.Content.Clear();
            tree.CloneTree(_window.Content);

            _resolution = _window.Content.Q<DropdownField>("resolution");
            _fullscreen = _window.Content.Q<Toggle>("fullscreen");
            var choices = new List<string>(video.Resolutions.Count);
            foreach (Vector2Int size in video.Resolutions) choices.Add(size.x + " x " + size.y);
            _resolution.choices = choices;
            _resolution.RegisterValueChangedCallback(e => _video.Select(_resolution.index));
            _fullscreen.RegisterValueChangedCallback(e => _video.SetFullscreen(e.newValue));
            _window.Content.Q<Button>("apply").clicked += Apply;
            _window.Content.Q<Button>("reset").clicked += AskReset;

            if (registered == null) root.Windows.Add(_window, DefaultPosition);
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
        public void Dispose() => _root.Windows.Close(_window);

        /// <summary>
        /// Plano §9: o prazo acabou e o modelo já reverteu. Se o diálogo do vídeo ainda é o topo, o Esc o fecha; senão ele
        /// sai da pilha sem tocar no que está por cima.
        /// </summary>
        public void OnDeadline()
        {
            if (_dialog != null)
            {
                if (ReferenceEquals(_root.Dialogs.Top, _dialog)) _root.Dialogs.TryEscape();
                else _root.Dialogs.Dismiss(_dialog);
                _dialog = null;
            }

            Refresh();
        }

        void Apply()
        {
            if (!_video.Dirty || _video.Waiting) return;
            _video.Apply();
            _root.Dialogs.Confirm("Manter esta configuração de vídeo?", Keep, Revert);
            _dialog = _root.Dialogs.Top;
        }

        void Keep()
        {
            _dialog = null;
            _video.Keep();
            Refresh();
        }

        void Revert()
        {
            _dialog = null;
            _video.Revert();
            Refresh();
        }

        void AskReset() => _root.Dialogs.Confirm("Restaurar as opções de vídeo para o padrão?", () =>
        {
            _video.RestoreDefaults();
            Refresh();
        });

        // Mostra o que o modelo escolheu, sem notificar (não volta ao modelo).
        void Refresh()
        {
            if (_video.Selected >= 0 && _video.Selected < _video.Resolutions.Count && _resolution.index != _video.Selected)
                _resolution.SetValueWithoutNotify(_resolution.choices[_video.Selected]);
            if (_fullscreen.value != _video.Fullscreen) _fullscreen.SetValueWithoutNotify(_video.Fullscreen);
        }
    }
}
