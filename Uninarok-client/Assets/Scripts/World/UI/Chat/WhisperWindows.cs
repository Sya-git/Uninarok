using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-10, FR-11; PLAN-0022 4.6. As conversas 1:1: uma UiWindow por nome, com histórico e campo próprios. O
    // gerente não remove janelas, então elas são reaproveitadas por vaga (chat.whisper.1..N). A vaga fechada guarda a conversa
    // até outro nome precisar dela. Thread principal.
    internal sealed class WhisperWindows : IDisposable
    {
        const string IdPrefix = "chat.whisper.";
        const float CascadeStep = 24f;
        static readonly Vector2 FirstPosition = new Vector2(440f, 160f);

        readonly UiRoot _root;
        readonly VisualTreeAsset _tree;
        readonly StyleSheet _styles;
        readonly Action<string, string> _send;
        readonly Func<IReadOnlyList<string>> _sent;
        readonly List<Slot> _slots = new List<Slot>();

        // send: texto digitado e o nome da conversa; sent: as linhas enviadas, para as setas do campo (FR-3).
        public WhisperWindows(UiRoot root, VisualTreeAsset tree, StyleSheet styles, Action<string, string> send, Func<IReadOnlyList<string>> sent)
        {
            _root = root;
            _tree = tree;
            _styles = styles;
            _send = send;
            _sent = sent;
            _root.Windows.Closed += OnClosed;
        }

        /// <summary>Há uma conversa aberta na tela com <paramref name="name"/>.</summary>
        public bool IsOpen(string name) => Find(name)?.Window.IsOpen ?? false;

        /// <summary>Abre a conversa com <paramref name="name"/>; já aberta, vem à frente.</summary>
        public void Open(string name)
        {
            if (string.IsNullOrEmpty(name)) return;

            Slot slot = Find(name) ?? _slots.Find(s => !s.Window.IsOpen) ?? Create();
            if (!SameName(slot.Name, name))
            {
                slot.Name = name;
                slot.Title.text = "Conversa com " + name;
                slot.History.Clear();
                slot.Field.value = string.Empty;
            }

            _root.Windows.Open(slot.Window);
        }

        /// <summary>Põe a linha na conversa de <paramref name="name"/>, se houver uma, aberta ou não.</summary>
        public void Add(string name, ChatLine line)
        {
            Slot slot = Find(name);
            slot?.History.Add(line, Math.Min(slot.History.Count + 1, ChatLog.MaxLines));
        }

        /// <summary>O Enter: falso quando <paramref name="focused"/> não é o campo de uma conversa.</summary>
        public bool TrySubmit(VisualElement focused)
        {
            Slot slot = _slots.Find(s => s.Field == focused);
            if (slot == null) return false;

            string text = slot.Field.value;
            // FR-2: com o campo vazio, sai dele.
            if (text.Length == 0) slot.Field.Blur();
            else
            {
                slot.Field.value = string.Empty;
                _send(text, slot.Name);
            }

            return true;
        }

        /// <summary>Outro personagem: as conversas ficam para trás; as janelas sobram para as próximas.</summary>
        public void Reset()
        {
            foreach (Slot slot in _slots)
            {
                _root.Windows.Close(slot.Window);
                slot.Name = null;
                slot.History.Clear();
                slot.Field.value = string.Empty;
            }
        }

        public void Dispose()
        {
            Reset();
            _root.Windows.Closed -= OnClosed;
            foreach (Slot slot in _slots) slot.Window.RemoveFromHierarchy();
        }

        // Uma janela escondida não perde o foco sozinha: as teclas iriam para um campo que não se vê.
        void OnClosed(UiWindow window) => _slots.Find(s => s.Window == window)?.Field.Blur();

        Slot Find(string name) => _slots.Find(s => SameName(s.Name, name));

        // O servidor não aceita dois personagens que só diferem na caixa, e o jogador pode digitar o nome em outra.
        static bool SameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        Slot Create()
        {
            int index = _slots.Count;
            var window = new UiWindow(IdPrefix + (index + 1), string.Empty, _root.Skin);
            window.AddToClassList("chat-whisper");
            if (_styles != null) window.styleSheets.Add(_styles);

            _tree.CloneTree(window.Content);
            var history = new ChatHistoryView(window.Content.Q<ScrollView>("chat-scroll"));

            var field = window.Content.Q<TextField>("whisper-field");
            ChatWindowView.Configure(field, ChatWindowView.MessageMaxLength);
            field.AddToClassList(UiWorldBinder.AuxChatFieldClass);
            field.AddManipulator(new ChatFieldKeys(history: _sent));

            // O nome vem de fora: não vira marcação.
            var title = window.Q<Label>("window-title");
            title.enableRichText = false;

            _root.Windows.Add(window, FirstPosition + new Vector2(CascadeStep, CascadeStep) * index);
            history.Hook();

            var slot = new Slot { Window = window, Title = title, History = history, Field = field };
            _slots.Add(slot);
            return slot;
        }

        sealed class Slot
        {
            public UiWindow Window;
            public Label Title;
            public ChatHistoryView History;
            public TextField Field;
            public string Name;
        }
    }
}
