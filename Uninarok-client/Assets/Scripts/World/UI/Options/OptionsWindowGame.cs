using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-8, FR-9, FR-10, FR-13; plano §4.10. A janela das opções de jogo: uma caixa por GameOption e o botão Padrão
    // (confirma antes de restaurar). Relê o GameOptions no Changed, só escrevendo na caixa quando o valor difere (sem alocação
    // por frame). O gerente não remove janelas: um dono novo sobre o mesmo UiRoot reaproveita a registrada. Thread principal.
    internal sealed class OptionsWindowGame : IDisposable
    {
        public const string Id = "options.game";
        static readonly Vector2 DefaultPosition = new Vector2(300f, 140f);

        // Ordem da GameOption: a caixa de cada uma se chama "opt-<nome em minúsculas>".
        static readonly GameOption[] Shown =
        {
            GameOption.Effects, GameOption.Shake, GameOption.Miss, GameOption.MonsterHp,
            GameOption.NoCtrl, GameOption.NoShift, GameOption.ConfineMouse, GameOption.FarZoom,
        };

        readonly UiRoot _root;
        readonly GameOptions _options;
        readonly UiWindow _window;
        readonly Toggle[] _toggles = new Toggle[Shown.Length];

        // tree: UI/Options/OptionsGame.uxml.
        public OptionsWindowGame(UiRoot root, VisualTreeAsset tree, StyleSheet styles, GameOptions options)
        {
            _root = root;
            _options = options;
            UiWindow registered = root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(Id);
            _window = registered ?? new UiWindow(Id, "Opções do jogo", root.Skin);
            _window.AddToClassList("options-window");
            if (styles != null) _window.styleSheets.Add(styles);
            // Os controles do dono anterior ligam no GameOptions dele: são refeitos.
            _window.Content.Clear();
            tree.CloneTree(_window.Content);

            for (int i = 0; i < Shown.Length; i++)
            {
                GameOption option = Shown[i];
                var toggle = _window.Content.Q<Toggle>("opt-" + option.ToString().ToLowerInvariant());
                toggle.RegisterValueChangedCallback(e => _options.Set(option, e.newValue));
                _toggles[i] = toggle;
            }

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
        void AskReset() => _root.Dialogs.Confirm("Restaurar as opções do jogo para o padrão?", _options.ResetGame);

        // Só escreve na caixa quando o valor difere (sem notificar: não volta ao GameOptions).
        void Refresh()
        {
            for (int i = 0; i < Shown.Length; i++)
            {
                bool value = _options.Get(Shown[i]);
                if (_toggles[i].value != value) _toggles[i].SetValueWithoutNotify(value);
            }
        }
    }
}
