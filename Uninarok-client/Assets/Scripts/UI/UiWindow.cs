using System;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0018 FR-1; PLAN-0018 4.1. Janela com barra de título, botão de fechar e botão de minimizar opcional. Aparece e
    // some só pelo UiWindowManager. O estilo vem de Assets/UI/Window.uss, posto num ancestral.
    public sealed class UiWindow : VisualElement
    {
        readonly VisualElement _titleBar;
        readonly Button _minimize;

        UiDragMover _mover;
        bool _draggable = true;

        public UiWindow(string id, string title, UiSkin skin)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            name = id;
            AddToClassList("ui-window");
            AddToClassList("ui-blocks-world");

            _titleBar = new VisualElement { name = "window-title-bar" };
            _titleBar.AddToClassList("ui-window__title");
            // O texto ignora o ponteiro para o arrasto começar na própria barra.
            var label = new Label(title) { name = "window-title", pickingMode = PickingMode.Ignore };
            label.AddToClassList("ui-window__title-text");
            _titleBar.Add(label);

            _minimize = TitleButton("window-minimize", "_", () => MinimizeClicked?.Invoke());
            _minimize.style.display = DisplayStyle.None;
            _titleBar.Add(_minimize);
            _titleBar.Add(TitleButton("window-close", "X", () => CloseRequested?.Invoke(this)));
            hierarchy.Add(_titleBar);

            Content = new VisualElement { name = "window-content" };
            Content.AddToClassList("ui-window__content");
            hierarchy.Add(Content);

            style.display = DisplayStyle.None;
            // Um clique em qualquer ponto, mesmo num filho que consome o evento, traz para a frente.
            RegisterCallback<PointerDownEvent>(_ => BringToFront(), TrickleDown.TrickleDown);
        }

        public string Id { get; }
        public VisualElement Content { get; }
        public bool IsOpen { get; private set; }

        public bool ShowMinimize
        {
            get => _minimize.style.display == DisplayStyle.Flex;
            set => _minimize.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // A base não minimiza nada: cada janela decide o efeito.
        public event Action MinimizeClicked;

        // Arrasto pelo título.
        public bool Draggable
        {
            get => _draggable;
            set
            {
                _draggable = value;
                if (_mover != null) _mover.Enabled = value;
            }
        }

        internal event Action<UiWindow> CloseRequested;

        internal void AttachMover(UiDragMover mover)
        {
            _mover = mover;
            _mover.Enabled = _draggable;
            _titleBar.AddManipulator(_mover);
        }

        internal void SetOpen(bool open)
        {
            if (!open) _mover?.EndDrag();
            IsOpen = open;
            style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
        }

        static Button TitleButton(string buttonName, string text, Action clicked)
        {
            var button = new Button(clicked) { name = buttonName, text = text, focusable = false };
            button.AddToClassList("ui-window__button");
            return button;
        }
    }
}
