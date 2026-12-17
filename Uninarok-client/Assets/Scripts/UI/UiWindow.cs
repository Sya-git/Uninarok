using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0018 FR-1, FR-4; PLAN-0018 4.1, 4.5. Janela com barra de título, botão de fechar, botão de minimizar opcional
    // e rodapé. Aparece e some só pelo UiWindowManager. O estilo vem de Assets/UI/Window.uss, posto num ancestral; as
    // imagens, da UiSkin (que pode ser nula ou incompleta).
    public sealed class UiWindow : VisualElement
    {
        readonly VisualElement _titleBar;
        readonly Button _minimize;

        UiDragMover _mover;
        bool _draggable = true;
        bool _collapsed;

        // titleStyle: título e botões próprios (SPEC-0031 FR-1); nulo deixa a janela como sempre.
        public UiWindow(string id, string title, UiSkin skin, UiTitleStyle titleStyle = null)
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
            var icon = new VisualElement { name = "window-icon" };
            icon.AddToClassList("ui-window__icon");
            _titleBar.Insert(0, icon);

            bool textButtons = titleStyle != null && titleStyle.TextButtons;
            _minimize = TitleButton("window-minimize", textButtons ? "-" : "_", () => MinimizeClicked?.Invoke());
            _minimize.style.display = DisplayStyle.None;
            _titleBar.Add(_minimize);
            Button close = TitleButton("window-close", "X", () => CloseRequested?.Invoke(this));
            _titleBar.Add(close);
            if (textButtons)
            {
                close.AddToClassList("ui-window__button--text");
                _minimize.AddToClassList("ui-window__button--text");
                _titleBar.AddToClassList("ui-window__title--text-buttons");
            }
            hierarchy.Add(_titleBar);

            Content = new VisualElement { name = "window-content" };
            Content.AddToClassList("ui-window__content");
            hierarchy.Add(Content);

            Footer = new VisualElement { name = "window-footer" };
            Footer.AddToClassList("ui-window__footer");
            hierarchy.Add(Footer);

            if (skin != null)
            {
                // Sem a imagem do ícone, o elemento fica vazio e sem tamanho.
                UiSkin.ApplyStates(icon, "ui-window__icon--skinned", skin.TitleIconNormal, skin.TitleIconHover, null);
                if (titleStyle != null && titleStyle.HasPieces)
                    UiSkin.ApplyStrip(_titleBar, "ui-window__title--skinned", titleStyle.Left, titleStyle.Mid, titleStyle.Right);
                else
                    UiSkin.ApplyStrip(_titleBar, "ui-window__title--skinned", skin.TitleLeft, skin.TitleMid, skin.TitleRight);
                UiSkin.ApplyStrip(Footer, "ui-window__footer--skinned", skin.FooterLeft, skin.FooterMid,
                    skin.FooterRight);
                // Botões em texto não recebem imagem: as imagens escalam mal.
                if (!textButtons)
                {
                    UiSkin.ApplyStates(close, "ui-window__button--skinned", skin.CloseNormal, skin.CloseHover, null);
                    UiSkin.ApplyStates(_minimize, "ui-window__button--skinned", skin.MinimizeNormal, skin.MinimizeHover,
                        null);
                }
                // Com título e rodapé em imagens, os cantos transparentes das pontas não podem mostrar o quadrado branco da raiz.
                if (_titleBar.ClassListContains("ui-window__title--skinned") && Footer.ClassListContains("ui-window__footer--skinned"))
                    AddToClassList("ui-window--skinned");
            }

            style.display = DisplayStyle.None;
            // Um clique em qualquer ponto, mesmo num filho que consome o evento, traz para a frente.
            RegisterCallback<PointerDownEvent>(_ => BringToFront(), TrickleDown.TrickleDown);
        }

        public string Id { get; }
        public VisualElement Content { get; }
        public VisualElement Footer { get; }
        public bool IsOpen { get; private set; }

        // SPEC-0026 FR-2; PLAN-0026 4.5. Só o título fica; conteúdo e rodapé são escondidos, não recriados.
        public bool Collapsed
        {
            get => _collapsed;
            set
            {
                _collapsed = value;
                var display = value ? new StyleEnum<DisplayStyle>(DisplayStyle.None)
                    : new StyleEnum<DisplayStyle>(StyleKeyword.Null);
                Content.style.display = display;
                Footer.style.display = display;
                EnableInClassList("ui-window--collapsed", value);
            }
        }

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

        /// <summary>SPEC-0031 FR-23: leva a janela a outra posição, sem gravá-la como a lembrada.</summary>
        public void MoveTo(Vector2 position) => _mover?.MoveTo(position);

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
