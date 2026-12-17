using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-4, FR-7, FR-11; PLAN-0022 4.6 e D2. O histórico rolável da janela do chat e das 1:1: um rótulo por linha,
    // reusados em anel. Quem está no fim acompanha as linhas novas; quem subiu para ler não vê o texto se mover.
    internal sealed class ChatHistoryView
    {
        readonly VisualElement _lines;
        // FR-4: a lista está no fim e acompanha as linhas novas; quem sobe para ler desliga.
        bool _follow = true;

        public ScrollView Scroll { get; }
        public int Count => _lines.childCount;

        // scroll: o declarado num UXML; null, o histórico cria o seu (a janela do chat, que só tem a vaga dele).
        public ChatHistoryView(ScrollView scroll = null)
        {
            // O ScrollView pega o ponteiro para ter a roda do mouse. Sem foco: as setas e o Page Up não são da navegação dele, e a
            // barra não aparece (ela estreitaria as linhas e moveria o texto).
            Scroll = scroll ?? new ScrollView(ScrollViewMode.Vertical) { name = "chat-scroll" };
            Scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            Scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            Scroll.focusable = false;
            Scroll.contentContainer.focusable = false;
            Scroll.contentContainer.AddToClassList("chat-window__content");
            _lines = new VisualElement { name = "chat-lines", pickingMode = PickingMode.Ignore };
            _lines.AddToClassList("chat-window__lines");
            Scroll.Add(_lines);
        }

        /// <summary>Uma vez, já com o <see cref="Scroll"/> no painel: o ScrollView registrou os dele, e o fim chega atualizado.</summary>
        public void Hook()
        {
            // Só valor que muda passa por aqui: linhas novas aumentam o fim sem mexer no valor, e a lista continua "no fim".
            Scroll.verticalScroller.valueChanged += value => _follow = value >= Scroll.verticalScroller.highValue - 1f;
            Scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => StickToBottom());
            Scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => StickToBottom());
        }

        // FR-4: Page Up (-1) e Page Down (1) andam uma altura do histórico.
        public void Page(int direction) =>
            Scroll.scrollOffset += new Vector2(0f, direction * Scroll.contentViewport.layout.height);

        void StickToBottom()
        {
            if (_follow) ScrollToBottom();
        }

        void ScrollToBottom() => Scroll.scrollOffset = new Vector2(0f, Scroll.verticalScroller.highValue);

        // `count`: quantas linhas ficam, já com esta. O que passa disso sai pela frente, e o último rótulo que sai é o da nova.
        public void Add(ChatLine line, int count)
        {
            Label label = null;
            while (_lines.childCount >= count && _lines.childCount > 0) label = RemoveOldest();
            label ??= new Label { pickingMode = PickingMode.Ignore };
            Fill(label, line);
            _lines.Add(label);
        }

        // Outra aba, outra sessão, outra conversa: a lista recomeça no fim.
        public void Clear()
        {
            if (_lines.childCount == 0) return;

            _lines.Clear();
            ScrollToBottom();
            _follow = true;
        }

        // Com o jogador lendo, o que sai de cima puxaria o texto: o deslocamento recua a altura que saiu (D2).
        Label RemoveOldest()
        {
            var label = (Label)_lines[0];
            float height = label.layout.height;
            _lines.RemoveAt(0);
            if (!_follow && height > 0f) Scroll.scrollOffset -= new Vector2(0f, height);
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
            label.style.color = line.Color is uint rgb ? (StyleColor)ToColor(rgb) : StyleKeyword.Null;
        }

        // 0xRRGGBB do servidor.
        internal static Color ToColor(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static string KindClass(ChatKind kind) => kind switch
        {
            ChatKind.OwnTalk => "chat-window__line--own",
            ChatKind.Whisper => "chat-window__line--whisper",
            ChatKind.Notice => "chat-window__line--notice",
            ChatKind.Gain => "chat-window__line--gain",
            ChatKind.Error => "chat-window__line--error",
            ChatKind.Party => "chat-window__line--party",
            _ => "chat-window__line--talk",
        };
    }
}
