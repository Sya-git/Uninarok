using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.Sprites;
using Uninarok.UI;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-21; PLAN-0022 4.8. A lista de emotes: uma grade com o ícone de cada um, 30 por página; o clique faz o
    // emote. Os ícones são carregados quando a página aparece. O gerente não remove janelas: um binder novo sobre o mesmo
    // UiRoot reaproveita a que já está registrada. Thread principal.
    internal sealed class EmoteListWindow : IDisposable
    {
        const string Id = "chat.emotes";
        const int PageSize = 30;
        /// <summary>O quadro do ícone: o balão já aberto e o desenho já formado.</summary>
        const int IconFrame = 5;
        /// <summary>O lado livre de uma célula; desenho maior é reduzido.</summary>
        const float IconSize = 40f;
        const float CellWidth = 44f, CellHeight = 42f, CellBorder = 1f;
        static readonly Vector2 DefaultPosition = new Vector2(480f, 120f);

        readonly UiRoot _root;
        readonly UiWindow _window;
        readonly Action<int, Action<SpriteAnimation, int>> _sprites;
        readonly List<Button> _buttons = new List<Button>();
        readonly List<int> _types = new List<int>();
        readonly List<bool> _asked = new List<bool>();
        readonly Label _pageLabel;
        readonly Button _previous, _next;
        int _page;

        // tree: UI/Chat/EmoteListWindow.uxml. sprites: a animação e a ação de um tipo, como no EmoteView.
        public EmoteListWindow(UiRoot root, VisualTreeAsset tree, StyleSheet styles, ChatEmotes emotes,
            Action<int, Action<SpriteAnimation, int>> sprites, Action<int> run)
        {
            _root = root;
            _sprites = sprites;
            UiWindow registered = root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(Id);
            _window = registered ?? new UiWindow(Id, "Lista de Emoticons", root.Skin);
            _window.AddToClassList("chat-emotes");
            if (styles != null) _window.styleSheets.Add(styles);
            // Os botões do dono anterior chamam a sessão dele: são refeitos.
            _window.Content.Clear();
            tree.CloneTree(_window.Content);

            var grid = _window.Content.Q("emote-grid");
            // Na ordem do ChatEmotes, a da janela do cliente original (EMOTION_ORDERLIST).
            foreach (ChatEmotes.Entry entry in emotes != null ? emotes.Entries : Array.Empty<ChatEmotes.Entry>())
            {
                int emote = entry.Type;
                // Sem foco: o Enter seguinte vai ao campo do chat, não repete o emote.
                var button = new Button(() => run(emote)) { name = "emote-" + emote, focusable = false };
                button.AddToClassList("chat-emote");
                grid.Add(button);
                _buttons.Add(button);
                _types.Add(emote);
                _asked.Add(false);
            }

            _pageLabel = _window.Content.Q<Label>("emote-page");
            _previous = _window.Content.Q<Button>("emote-previous");
            _next = _window.Content.Q<Button>("emote-next");
            _previous.clicked += () => Show(_page - 1);
            _next.clicked += () => Show(_page + 1);
            Show(0);

            if (registered == null) root.Windows.Add(_window, DefaultPosition);
        }

        public void Open()
        {
            _root.Windows.Open(_window);
            LoadPage();
        }

        public void Toggle()
        {
            if (_window.IsOpen) _root.Windows.Close(_window);
            else Open();
        }

        // A janela fica na camada, fechada: é por lá que o próximo dono a encontra.
        public void Dispose() => _root.Windows.Close(_window);

        void Show(int page)
        {
            int pages = Mathf.Max(1, (_buttons.Count + PageSize - 1) / PageSize);
            _page = Mathf.Clamp(page, 0, pages - 1);
            for (int i = 0; i < _buttons.Count; i++)
                _buttons[i].style.display = i / PageSize == _page ? DisplayStyle.Flex : DisplayStyle.None;
            _pageLabel.text = $"{_page + 1} / {pages}";
            _previous.style.visibility = _page > 0 ? Visibility.Visible : Visibility.Hidden;
            _next.style.visibility = _page < pages - 1 ? Visibility.Visible : Visibility.Hidden;
            if (_window.IsOpen) LoadPage();
        }

        void LoadPage()
        {
            int end = Mathf.Min(_buttons.Count, (_page + 1) * PageSize);
            for (int i = _page * PageSize; i < end; i++)
            {
                if (_asked[i]) continue;
                _asked[i] = true;
                Button button = _buttons[i];
                _sprites(_types[i], (animation, action) => Draw(button, animation, action));
            }
        }

        // Uma imagem por camada do quadro, com o desenho centrado na célula. Os pixels são os do arquivo (Y para baixo).
        static void Draw(VisualElement cell, SpriteAnimation animation, int action)
        {
            if (animation == null || !animation.TryGetAction(action, 0, SpriteMissingAction.DrawNothing, out int unique)) return;
            SpriteAnimation.ActionData data = animation.Actions[unique];
            if (data.FrameCount <= 0) return;
            int index = data.FirstFrame + Mathf.Min(IconFrame, data.FrameCount - 1);
            if (!animation.TryGetFrameRect(index, out Rect bounds)) return;

            float ppu = animation.PixelsPerUnit;
            float scale = Mathf.Min(1f, IconSize / Mathf.Max(bounds.width * ppu, bounds.height * ppu));
            // O centro da célula, por dentro da borda.
            float centerX = CellWidth * 0.5f - CellBorder - bounds.center.x * ppu * scale;
            float centerY = CellHeight * 0.5f - CellBorder + bounds.center.y * ppu * scale;

            SpriteAnimation.FrameData frame = animation.Frames[index];
            for (int i = 0; i < frame.LayerCount; i++)
            {
                SpriteAnimation.LayerData layer = animation.Layers[frame.FirstLayer + i];
                if (layer.Slot < 0 || layer.Slot >= animation.Sprites.Length || animation.Sprites[layer.Slot] == null) continue;
                Sprite sprite = animation.Sprites[layer.Slot];
                float width = sprite.rect.width * scale, height = sprite.rect.height * scale;

                var image = new VisualElement { pickingMode = PickingMode.Ignore };
                image.AddToClassList("chat-emote__layer");
                image.style.left = centerX + layer.OffsetX * scale - width * 0.5f;
                image.style.top = centerY + layer.OffsetY * scale - height * 0.5f;
                image.style.width = width;
                image.style.height = height;
                image.style.backgroundImage = new StyleBackground(sprite);
                image.style.unityBackgroundImageTintColor = (Color)layer.Tint;
                image.style.scale = new Scale(new Vector3(layer.Mirror ? -layer.ScaleX : layer.ScaleX, layer.ScaleY, 1f));
                image.style.rotate = new Rotate(layer.Rotation);
                cell.Add(image);
            }
        }
    }
}
