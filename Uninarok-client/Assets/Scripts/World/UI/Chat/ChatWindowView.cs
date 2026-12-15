using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-1, FR-2, FR-3, FR-6, FR-7, FR-38; PLAN-0022 4.6, D17. A janela do chat: um bloco da HudLayer, fora do
    // UiWindowManager (sem X, o Esc não a fecha), com as abas, os ícones, o histórico rolável e a barra dos campos. A
    // moldura é o ChatWindow.uxml e o desenho o Chat.uss; aqui ficam os eventos, os dados e o estado. Arrasta pela sobra
    // das faixas; o histórico fica com o ponteiro, para a roda do mouse. As imagens vêm do ChatSkin, e a peça que faltar
    // fica com a cor do Chat.uss.
    internal sealed class ChatWindowView
    {
        public const string PositionId = "chat";
        public const int MessageMaxLength = 100;
        public const int RecipientMaxLength = 23;

        // Passa de qualquer área: o UiDragMover prende o bloco ao pé da tela quando o layout sai (canto inferior esquerdo).
        const float BottomOfTheArea = 100000f;
        const string BarHiddenClass = "chat-window__bar--hidden";
        const string LockClosedClass = "chat-window__lock--closed";
        const string ActiveTabClass = "chat-window__tab--active";

        readonly VisualElement _tabs;
        readonly ChatHistoryView _history = new ChatHistoryView();
        readonly AnchoredPositions _positions;
        readonly ChatSkin _skin;
        readonly VisualElement _bar;
        UiDragMover _mover;
        bool _locked;
        bool _chatMode;

        public VisualElement Root { get; }
        public TextField Message { get; }
        /// <summary>FR-10: o nome do destinatário do sussurro; vazio, a mensagem é fala.</summary>
        public TextField Recipient { get; }
        /// <summary>FR-10: o botão dos últimos destinatários.</summary>
        public Button RecipientsButton { get; }
        /// <summary>FR-35: o botão redondo do destino das falas.</summary>
        public Button DestinationButton { get; }
        /// <summary>FR-5: o botão redondo que cicla as alturas.</summary>
        public Button HeightButton { get; }
        /// <summary>FR-38: o ícone do modo de digitação.</summary>
        public Button ModeButton { get; }
        /// <summary>FR-38: a engrenagem, o menu da aba ativa.</summary>
        public Button GearButton { get; }
        /// <summary>FR-38: o cadeado.</summary>
        public Button LockButton { get; }
        /// <summary>FR-5: a borda superior, que se arrasta.</summary>
        public VisualElement ResizeHandle { get; }
        /// <summary>Altura do histórico; a da janela é esta mais as abas e a barra.</summary>
        public float Height { get; private set; }
        /// <summary>FR-6: clique numa aba (índice).</summary>
        public event Action<int> TabClicked;
        /// <summary>FR-6: botão direito numa aba (índice e posição no painel).</summary>
        public event Action<int, Vector2> TabMenuRequested;

        public ChatWindowView(VisualElement layer, IWindowPositionStore positions, VisualTreeAsset tree, StyleSheet styles,
            ChatSkin skin, float height)
        {
            _positions = new AnchoredPositions(positions);
            _skin = skin;
            Root = tree.CloneTree().Q("chat-window");
            if (styles != null) Root.styleSheets.Add(styles);
            Root.style.display = DisplayStyle.None;

            _tabs = Root.Q("chat-tabs");
            Root.Q("chat-history").Add(_history.Scroll);
            Height = height;
            _history.Scroll.style.height = height;

            _bar = Root.Q("chat-bar");
            Recipient = Root.Q<TextField>("chat-recipient");
            Configure(Recipient, RecipientMaxLength);
            Message = Root.Q<TextField>("chat-message");
            Configure(Message, MessageMaxLength);
            RecipientsButton = Root.Q<Button>("chat-recipients");
            DestinationButton = Root.Q<Button>("chat-destination");
            HeightButton = Root.Q<Button>("chat-height");
            ModeButton = Root.Q<Button>("chat-mode");
            GearButton = Root.Q<Button>("chat-gear");
            LockButton = Root.Q<Button>("chat-lock");
            ResizeHandle = Root.Q("chat-resize");

            if (skin != null)
            {
                Paint(_bar, skin.InputBar);
                Paint(Recipient.Q(TextField.textInputUssName), skin.InputLeft);
                Paint(Message.Q(TextField.textInputUssName), skin.InputRight);
                Skin(RecipientsButton, skin.RecipientButtonNormal, skin.RecipientButtonOver, skin.RecipientButtonPressed);
                Skin(DestinationButton, skin.HistoryButtonNormal, skin.HistoryButtonOver, skin.HistoryButtonOver);
                Skin(HeightButton, skin.OptionsButtonNormal, skin.OptionsButtonOver, skin.OptionsButtonOver);
                Skin(GearButton, skin.GearNormal, skin.GearOver, skin.GearOver);
            }

            PaintMode();
            PaintLock();

            // O clique na janela não tira o foco do campo que está sendo digitado, ou a barra sumiria debaixo do ponteiro
            // (FR-2). O clique num campo continua focando.
            Root.RegisterCallback<PointerDownEvent>(KeepTypingFocus, TrickleDown.TrickleDown);

            layer.Add(Root);
            AddMover();

            _history.Hook();
        }

        void KeepTypingFocus(PointerDownEvent evt)
        {
            for (var element = evt.target as VisualElement; element != null && element != Root; element = element.parent)
            {
                if (element == Message || element == Recipient) return;
            }

            Root.focusController?.IgnoreEvent(evt);
        }

        /// <summary>FR-2: a barra de digitação; escondida, a vaga dela fica.</summary>
        public bool BarShown
        {
            get => !_bar.ClassListContains(BarHiddenClass);
            set => _bar.EnableInClassList(BarHiddenClass, !value);
        }

        /// <summary>FR-38: o ícone diz que se pode digitar.</summary>
        public bool ChatMode
        {
            get => _chatMode;
            set
            {
                if (value == _chatMode) return;

                _chatMode = value;
                PaintMode();
            }
        }

        /// <summary>FR-38: trava o lugar (o arrasto); a borda de cima é travada por quem a arrasta.</summary>
        public bool Locked
        {
            get => _locked;
            set
            {
                _locked = value;
                _mover.Enabled = !value;
                PaintLock();
            }
        }

        void PaintMode()
        {
            if (_skin != null) PaintIcon(ModeButton, _chatMode ? _skin.ChatModeOn : _skin.ChatModeOff);
        }

        void PaintLock()
        {
            LockButton.EnableInClassList(LockClosedClass, _locked);
            if (_skin != null) PaintIcon(LockButton, _locked ? _skin.LockClosed : _skin.LockOpen);
        }

        static void PaintIcon(Button button, Sprite sprite)
        {
            if (sprite == null) return;

            button.AddToClassList("chat-button--skinned");
            Paint(button, sprite);
        }

        // Normal, sob o ponteiro e apertado; sem a peça normal, fica a cor do Chat.uss.
        static void Skin(Button button, Sprite normal, Sprite over, Sprite pressed)
        {
            if (normal == null) return;

            PaintIcon(button, normal);
            button.RegisterCallback<PointerEnterEvent>(_ => Paint(button, over));
            button.RegisterCallback<PointerLeaveEvent>(_ => Paint(button, normal));
            button.RegisterCallback<PointerDownEvent>(_ => Paint(button, pressed), TrickleDown.TrickleDown);
            button.RegisterCallback<PointerUpEvent>(_ => Paint(button, over), TrickleDown.TrickleDown);
        }

        /// <summary>Um campo de chat criado em código.</summary>
        public static TextField CreateField(int maxLength)
        {
            var field = new TextField();
            Configure(field, maxLength);
            return field;
        }

        /// <summary>Faz de um campo vindo de UXML um campo de chat.</summary>
        public static void Configure(TextField field, int maxLength)
        {
            field.maxLength = maxLength;
            field.AddToClassList(UiWorldBinder.ChatFieldClass);
            field.AddToClassList("chat-window__field");
            // Voltar ao campo não pode selecionar o que já estava escrito, senão a tecla seguinte o apaga.
            field.textSelection.selectAllOnFocus = false;
            field.textSelection.selectAllOnMouseUp = false;
            field.RegisterValueChangedCallback(evt =>
            {
                string clean = Clean(evt.newValue);
                if (clean != evt.newValue) field.SetValueWithoutNotify(clean);
            });
        }

        // FR-4: Page Up (-1) e Page Down (1).
        public void Page(int direction) => _history.Page(direction);

        // FR-5: a borda de baixo fica onde está e é a de cima que anda. A posição do UiDragMover é o canto de cima e ele não
        // tem como ser movido de fora: troca-se o mover por um que já nasce no lugar novo.
        public void Resize(float height)
        {
            if (height == Height) return;

            var moved = new Vector2(Root.style.left.value.value, Root.style.top.value.value - (height - Height));
            Height = height;
            _history.Scroll.style.height = height;
            Root.RemoveManipulator(_mover);
            _positions.Next = moved;
            AddMover();
            _mover.Enabled = !_locked;
            _positions.Next = null;
        }

        // Só grava o lugar de quem já foi arrastado: a janela nunca movida continua presa ao canto inferior.
        public void SavePosition()
        {
            if (_positions.TryLoad(PositionId, out _))
                _positions.Save(PositionId, new Vector2(Root.style.left.value.value, Root.style.top.value.value));
        }

        void AddMover()
        {
            _mover = new UiDragMover(Root, PositionId, _positions, new Vector2(0f, BottomOfTheArea));
            Root.AddManipulator(_mover);
        }

        public bool Shown
        {
            get => Root.style.display != DisplayStyle.None;
            set
            {
                if (value == Shown) return;
                if (!value)
                {
                    Message.Blur();
                    Recipient.Blur();
                }
                Root.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        // Os botões são reaproveitados: o clique que troca de aba não remove quem o recebeu.
        public void ShowTabs(IReadOnlyList<ChatTab> tabs, int active)
        {
            while (_tabs.childCount > tabs.Count) _tabs.RemoveAt(_tabs.childCount - 1);
            while (_tabs.childCount < tabs.Count) _tabs.Add(CreateTab(_tabs.childCount));
            for (int i = 0; i < tabs.Count; i++)
            {
                var button = (Button)_tabs[i];
                button.text = tabs[i].Name;
                button.EnableInClassList(ActiveTabClass, i == active);
            }
        }

        // Desenhada pelo Chat.uss: as imagens chat_tab_0 e 1 do cliente original têm o nome escrito nelas. Não rouba o foco do
        // campo, e o nome, que o jogador escreve, não vira marcação.
        Button CreateTab(int index)
        {
            var button = new Button(() => TabClicked?.Invoke(index)) { focusable = false, enableRichText = false };
            button.AddToClassList("chat-tab");
            button.AddToClassList("chat-window__tab");
            button.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != (int)MouseButton.RightMouse) return;

                evt.StopPropagation();
                TabMenuRequested?.Invoke(index, evt.position);
            });
            return button;
        }

        // `count`: quantas linhas a aba tem, já com esta.
        public void Add(ChatLine line, int count) => _history.Add(line, count);

        static void Paint(VisualElement element, Sprite sprite)
        {
            if (sprite != null) element.style.backgroundImage = new StyleBackground(sprite);
        }

        public void Clear() => _history.Clear();

        // FR-3: o que se cola vira uma linha só. Quebras e tabulações viram um espaço e os outros controles saem, porque o
        // fio os levaria como estão.
        static string Clean(string text)
        {
            int i = 0;
            while (i < text.Length && !IsDirty(text[i])) i++;
            if (i == text.Length) return text;

            var clean = new StringBuilder(text, 0, i, text.Length);
            for (; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') continue;
                if (IsBreak(c)) clean.Append(' ');
                else if (!char.IsControl(c)) clean.Append(c);
            }
            return clean.ToString();
        }

        static bool IsBreak(char c) => c == '\r' || c == '\n' || c == '\t' || c == '\u2028' || c == '\u2029';

        static bool IsDirty(char c) => char.IsControl(c) || IsBreak(c);

        // As posições de verdade, com a que um mover recém-criado deve assumir sem nada ser gravado.
        sealed class AnchoredPositions : IWindowPositionStore
        {
            readonly IWindowPositionStore _saved;

            public Vector2? Next;

            public AnchoredPositions(IWindowPositionStore saved) => _saved = saved;

            public bool TryLoad(string id, out Vector2 position)
            {
                if (!Next.HasValue) return _saved.TryLoad(id, out position);

                position = Next.Value;
                return true;
            }

            public void Save(string id, Vector2 position) => _saved.Save(id, position);
        }
    }
}
