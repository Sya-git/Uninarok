using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-22, FR-33; PLAN-0022 4.8. A janela dos macros: um campo por tecla, de Alt+1 a Alt+0. O que se escreve é
    // guardado na hora. O gerente não remove janelas: um binder novo sobre o mesmo UiRoot reaproveita a que já está
    // registrada. Thread principal.
    internal sealed class MacroWindow : IDisposable
    {
        const string Id = "chat.macros";
        static readonly Vector2 DefaultPosition = new Vector2(440f, 120f);

        readonly UiRoot _root;
        readonly UiWindow _window;
        readonly TextField[] _fields = new TextField[PlayerPrefsChatPrefs.MacroCount];

        public MacroWindow(UiRoot root, StyleSheet styles, PlayerPrefsChatPrefs prefs)
        {
            _root = root;
            UiWindow registered = root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(Id);
            _window = registered ?? new UiWindow(Id, "Macros", root.Skin);
            _window.AddToClassList("chat-macros");
            if (styles != null) _window.styleSheets.Add(styles);
            // Os campos do dono anterior gravam nas preferências dele: são refeitos.
            _window.Content.Clear();

            for (int i = 0; i < PlayerPrefsChatPrefs.MacroCount; i++)
            {
                int slot = i;
                var row = new VisualElement();
                row.AddToClassList("chat-macros__row");
                var key = new Label("Alt+" + (slot + 1) % PlayerPrefsChatPrefs.MacroCount);
                key.AddToClassList("chat-macros__key");
                row.Add(key);

                TextField field = ChatWindowView.CreateField(ChatWindowView.MessageMaxLength);
                field.AddToClassList(UiWorldBinder.AuxChatFieldClass);
                field.AddManipulator(new ChatFieldKeys());
                field.SetValueWithoutNotify(prefs.GetMacro(slot));
                // Registrado depois do filtro do CreateField: o valor lido já vem limpo.
                field.RegisterValueChangedCallback(_ => prefs.SetMacro(slot, field.value));
                row.Add(field);
                _window.Content.Add(row);
                _fields[slot] = field;
            }

            if (registered == null) root.Windows.Add(_window, DefaultPosition);
            root.Windows.Closed += OnClosed;
        }

        public void Toggle()
        {
            if (_window.IsOpen) _root.Windows.Close(_window);
            else _root.Windows.Open(_window);
        }

        // A janela fica na camada, fechada: é por lá que o próximo dono a encontra.
        public void Dispose()
        {
            _root.Windows.Close(_window);
            _root.Windows.Closed -= OnClosed;
        }

        // Uma janela escondida não perde o foco sozinha: as teclas iriam para um campo que não se vê.
        void OnClosed(UiWindow window)
        {
            if (window != _window) return;
            foreach (TextField field in _fields) field.Blur();
        }
    }
}
