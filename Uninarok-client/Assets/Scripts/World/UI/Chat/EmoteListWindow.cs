using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-21; PLAN-0022 4.8. A lista de emotes: uma grade com o comando de cada um; o clique faz o emote. O
    // gerente não remove janelas: um binder novo sobre o mesmo UiRoot reaproveita a que já está registrada. Thread
    // principal.
    internal sealed class EmoteListWindow : IDisposable
    {
        const string Id = "chat.emotes";
        static readonly Vector2 DefaultPosition = new Vector2(480f, 120f);

        readonly UiRoot _root;
        readonly UiWindow _window;

        // tree: UI/Chat/EmoteListWindow.uxml.
        public EmoteListWindow(UiRoot root, VisualTreeAsset tree, StyleSheet styles, ChatEmotes emotes, Action<int> run)
        {
            _root = root;
            UiWindow registered = root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(Id);
            _window = registered ?? new UiWindow(Id, "Emotes", root.Skin);
            _window.AddToClassList("chat-emotes");
            if (styles != null) _window.styleSheets.Add(styles);
            // Os botões do dono anterior chamam a sessão dele: são refeitos.
            _window.Content.Clear();
            tree.CloneTree(_window.Content);

            var grid = _window.Content.Q<ScrollView>("emote-grid");
            if (emotes != null)
            {
                foreach (ChatEmotes.Entry emote in emotes.Entries)
                {
                    int type = emote.Type;
                    // Sem foco: o Enter seguinte vai ao campo do chat, não repete o emote.
                    var button = new Button(() => run(type)) { text = emote.Command, focusable = false };
                    button.AddToClassList("chat-emote");
                    grid.Add(button);
                }
            }

            if (registered == null) root.Windows.Add(_window, DefaultPosition);
        }

        public void Open() => _root.Windows.Open(_window);

        public void Toggle()
        {
            if (_window.IsOpen) _root.Windows.Close(_window);
            else Open();
        }

        // A janela fica na camada, fechada: é por lá que o próximo dono a encontra.
        public void Dispose() => _root.Windows.Close(_window);
    }
}
