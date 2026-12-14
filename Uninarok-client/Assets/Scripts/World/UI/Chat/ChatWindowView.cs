using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-1, FR-3, FR-6, FR-7; PLAN-0022 4.6. A janela do chat: um bloco da HudLayer, fora do UiWindowManager (sem X,
    // o Esc não a fecha), com as abas, o histórico rolável e o campo de mensagem. Arrasta pela borda e pela sobra das faixas; o
    // histórico fica com o ponteiro, para a roda do mouse. As cores estão no Chat.uss;
    // as imagens vêm do ChatSkin, e a peça que faltar fica com o desenho do Chat.uss.
    internal sealed class ChatWindowView
    {
        public const string PositionId = "chat";
        public const int MessageMaxLength = 100;

        // Passa de qualquer área: o UiDragMover prende o bloco ao pé da tela quando o layout sai (canto inferior esquerdo).
        const float BottomOfTheArea = 100000f;

        readonly VisualElement _tabs;
        readonly ScrollView _scroll;
        readonly VisualElement _lines;
        readonly AnchoredPositions _positions;
        UiDragMover _mover;
        // FR-4: a lista está no fim e acompanha as linhas novas; quem sobe para ler desliga.
        bool _follow = true;

        public VisualElement Root { get; }
        public TextField Message { get; }
        /// <summary>FR-5: o botão que cicla as alturas.</summary>
        public Button HeightButton { get; }
        /// <summary>FR-5: a borda superior, que se arrasta.</summary>
        public VisualElement ResizeHandle { get; }
        /// <summary>Altura do histórico; a da janela é esta mais a barra e as margens.</summary>
        public float Height { get; private set; }
        /// <summary>FR-6: clique numa aba (índice).</summary>
        public event Action<int> TabClicked;
        /// <summary>FR-6: botão direito numa aba (índice e posição no painel).</summary>
        public event Action<int, Vector2> TabMenuRequested;

        public ChatWindowView(VisualElement layer, IWindowPositionStore positions, StyleSheet styles, ChatSkin skin,
            float height)
        {
            _positions = new AnchoredPositions(positions);
            Root = new VisualElement { name = "chat-window" };
            Root.AddToClassList("chat-window");
            Root.AddToClassList("ui-blocks-world");
            if (styles != null) Root.styleSheets.Add(styles);
            Root.style.display = DisplayStyle.None;

            // Sem pegar o ponteiro: o espaço que sobra ao lado das abas ainda arrasta a janela.
            _tabs = new VisualElement { name = "chat-tabs", pickingMode = PickingMode.Ignore };
            _tabs.AddToClassList("chat-window__tabs");
            Root.Add(_tabs);

            var history = new VisualElement { name = "chat-history", pickingMode = PickingMode.Ignore };
            Root.Add(history);
            if (skin != null) history.Add(Frame(skin));

            // O ScrollView pega o ponteiro para ter a roda do mouse. Sem foco: as setas e o Page Up não são da navegação dele, e a
            // barra não aparece (ela estreitaria as linhas e moveria o texto).
            _scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                name = "chat-scroll",
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                focusable = false,
            };
            _scroll.contentContainer.focusable = false;
            _scroll.contentContainer.AddToClassList("chat-window__content");
            _lines = new VisualElement { name = "chat-lines", pickingMode = PickingMode.Ignore };
            _lines.AddToClassList("chat-window__lines");
            _scroll.Add(_lines);
            history.Add(_scroll);
            Height = height;
            _scroll.style.height = height;

            Message = new TextField { maxLength = MessageMaxLength };
            Message.AddToClassList(UiWorldBinder.ChatFieldClass);
            Message.AddToClassList("chat-window__field");
            // Voltar ao campo não pode selecionar o que já estava escrito, senão a tecla seguinte o apaga.
            Message.textSelection.selectAllOnFocus = false;
            Message.textSelection.selectAllOnMouseUp = false;
            Message.RegisterValueChangedCallback(evt =>
            {
                string clean = Clean(evt.newValue);
                if (clean != evt.newValue) Message.SetValueWithoutNotify(clean);
            });
            var bar = new VisualElement { name = "chat-bar", pickingMode = PickingMode.Ignore };
            bar.AddToClassList("chat-window__bar");
            bar.Add(Message);
            HeightButton = CreateHeightButton(skin);
            bar.Add(HeightButton);
            Root.Add(bar);
            if (skin != null)
            {
                Paint(bar, skin.InputMid);
                Paint(Message.Q(TextField.textInputUssName), skin.InputRight);
            }

            // Por último, para ficar por cima do histórico.
            ResizeHandle = new VisualElement { name = "chat-resize" };
            ResizeHandle.AddToClassList("chat-window__resize");
            Root.Add(ResizeHandle);

            layer.Add(Root);
            AddMover();

            // Só valor que muda passa por aqui: linhas novas aumentam o fim sem mexer no valor, e a lista continua "no fim".
            _scroll.verticalScroller.valueChanged += value => _follow = value >= _scroll.verticalScroller.highValue - 1f;
            // Depois de o Root estar no painel: o ScrollView já registrou os dele, e o fim da lista chega atualizado.
            _scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => StickToBottom());
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => StickToBottom());
        }

        // FR-4: Page Up (-1) e Page Down (1) andam uma altura do histórico.
        public void Page(int direction) =>
            _scroll.scrollOffset += new Vector2(0f, direction * _scroll.contentViewport.layout.height);

        void StickToBottom()
        {
            if (_follow) ScrollToBottom();
        }

        void ScrollToBottom() => _scroll.scrollOffset = new Vector2(0f, _scroll.verticalScroller.highValue);

        // FR-5: a borda de baixo fica onde está e é a de cima que anda. A posição do UiDragMover é o canto de cima e ele não
        // tem como ser movido de fora: troca-se o mover por um que já nasce no lugar novo.
        public void Resize(float height)
        {
            if (height == Height) return;

            var moved = new Vector2(Root.style.left.value.value, Root.style.top.value.value - (height - Height));
            Height = height;
            _scroll.style.height = height;
            Root.RemoveManipulator(_mover);
            _positions.Next = moved;
            AddMover();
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

        // O botão estreito da barra (dialog_btn0 a 2); sem as peças, o desenho do Chat.uss. Não rouba o foco do campo.
        static Button CreateHeightButton(ChatSkin skin)
        {
            var button = new Button { name = "chat-height", focusable = false };
            button.AddToClassList("chat-window__height");
            if (skin == null || skin.BarButtonNormal == null) return button;

            button.AddToClassList("chat-window__height--skinned");
            Paint(button, skin.BarButtonNormal);
            button.RegisterCallback<PointerEnterEvent>(_ => Paint(button, skin.BarButtonOver));
            button.RegisterCallback<PointerLeaveEvent>(_ => Paint(button, skin.BarButtonNormal));
            button.RegisterCallback<PointerDownEvent>(_ => Paint(button, skin.BarButtonPressed), TrickleDown.TrickleDown);
            button.RegisterCallback<PointerUpEvent>(_ => Paint(button, skin.BarButtonOver), TrickleDown.TrickleDown);
            return button;
        }

        public bool Shown
        {
            get => Root.style.display != DisplayStyle.None;
            set
            {
                if (value == Shown) return;
                if (!value) Message.Blur();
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
                button.EnableInClassList("chat-window__tab--active", i == active);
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

        // `count`: quantas linhas a aba tem, já com esta. O que passa disso sai pela frente, e o último rótulo que sai é o da nova.
        public void Add(ChatLine line, int count)
        {
            Label label = null;
            while (_lines.childCount >= count && _lines.childCount > 0) label = RemoveOldest();
            label ??= new Label { pickingMode = PickingMode.Ignore };
            Fill(label, line);
            _lines.Add(label);
        }

        // Com o jogador lendo, o que sai de cima puxaria o texto: o deslocamento recua a altura que saiu (D2).
        Label RemoveOldest()
        {
            var label = (Label)_lines[0];
            float height = label.layout.height;
            _lines.RemoveAt(0);
            if (!_follow && height > 0f) _scroll.scrollOffset -= new Vector2(0f, height);
            return label;
        }

        static void Fill(Label label, ChatLine line)
        {
            // Texto de jogador não vira marcação; o do servidor tem os códigos de cor convertidos.
            label.enableRichText = line.Markup;
            label.text = line.Markup ? RoColorText.ToRichText(line.Text) : line.Text;
            // O rótulo pode vir de outra linha: a classe do tipo e a cor são trocadas.
            if (label.userData is string previous) label.RemoveFromClassList(previous);
            string kind = KindClass(line.Kind);
            label.userData = kind;
            label.AddToClassList("chat-window__line");
            label.AddToClassList(kind);
            // A cor pedida pelo servidor vence a do tipo.
            label.style.color = line.Color is uint rgb
                ? (StyleColor)(Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255)
                : StyleKeyword.Null;
        }

        static string KindClass(ChatKind kind) => kind switch
        {
            ChatKind.OwnTalk => "chat-window__line--own",
            ChatKind.Whisper => "chat-window__line--whisper",
            ChatKind.Notice => "chat-window__line--notice",
            ChatKind.Gain => "chat-window__line--gain",
            ChatKind.Error => "chat-window__line--error",
            _ => "chat-window__line--talk",
        };

        // O fundo do histórico (chatwin1_*): as laterais têm largura fixa e o miolo estica.
        static VisualElement Frame(ChatSkin skin)
        {
            var frame = new VisualElement { name = "chat-frame", pickingMode = PickingMode.Ignore };
            frame.AddToClassList("chat-window__frame");
            AddPiece(frame, "chat-window__frame-side", skin.WindowLeft);
            AddPiece(frame, "chat-window__frame-mid", skin.WindowMid);
            AddPiece(frame, "chat-window__frame-side", skin.WindowRight);
            return frame;
        }

        static void AddPiece(VisualElement frame, string style, Sprite sprite)
        {
            var piece = new VisualElement { pickingMode = PickingMode.Ignore };
            piece.AddToClassList(style);
            Paint(piece, sprite);
            frame.Add(piece);
        }

        static void Paint(VisualElement element, Sprite sprite)
        {
            if (sprite != null) element.style.backgroundImage = new StyleBackground(sprite);
        }

        // Outra aba, outra sessão: a lista recomeça no fim.
        public void Clear()
        {
            if (_lines.childCount == 0) return;

            _lines.Clear();
            ScrollToBottom();
            _follow = true;
        }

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
