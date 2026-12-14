using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-1, FR-3, FR-7; PLAN-0022 4.6. A janela mínima do chat: um bloco da HudLayer, fora do UiWindowManager (sem X, o
    // Esc não a fecha), com as linhas e o campo de mensagem. Arrasta pela borda e pelas linhas. As cores estão no Chat.uss;
    // as imagens vêm do ChatSkin, e a peça que faltar fica com o desenho do Chat.uss.
    internal sealed class ChatWindowView
    {
        public const string PositionId = "chat";
        public const int MessageMaxLength = 100;

        // Passa de qualquer área: o UiDragMover prende o bloco ao pé da tela quando o layout sai (canto inferior esquerdo).
        const float BottomOfTheArea = 100000f;

        readonly VisualElement _lines;

        public VisualElement Root { get; }
        public TextField Message { get; }

        public ChatWindowView(VisualElement layer, IWindowPositionStore positions, StyleSheet styles, ChatSkin skin)
        {
            Root = new VisualElement { name = "chat-window" };
            Root.AddToClassList("chat-window");
            Root.AddToClassList("ui-blocks-world");
            if (styles != null) Root.styleSheets.Add(styles);
            Root.style.display = DisplayStyle.None;

            var history = new VisualElement { name = "chat-history", pickingMode = PickingMode.Ignore };
            Root.Add(history);
            if (skin != null) history.Add(Frame(skin));

            // Sem pegar o ponteiro: o clique nas linhas chega à janela, que é o que se arrasta.
            _lines = new VisualElement { name = "chat-lines", pickingMode = PickingMode.Ignore };
            _lines.AddToClassList("chat-window__lines");
            history.Add(_lines);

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
            Root.Add(bar);
            if (skin != null)
            {
                Paint(bar, skin.InputMid);
                Paint(Message.Q(TextField.textInputUssName), skin.InputRight);
            }

            layer.Add(Root);
            Root.AddManipulator(new UiDragMover(Root, PositionId, positions, new Vector2(0f, BottomOfTheArea)));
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

        public void Add(ChatLine line)
        {
            // Texto de jogador não vira marcação; o do servidor tem os códigos de cor convertidos.
            var label = new Label(line.Markup ? RoColorText.ToRichText(line.Text) : line.Text)
            {
                enableRichText = line.Markup,
                pickingMode = PickingMode.Ignore,
            };
            label.AddToClassList("chat-window__line");
            label.AddToClassList(KindClass(line.Kind));
            // A cor pedida pelo servidor vence a do tipo.
            if (line.Color is uint rgb) label.style.color = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            _lines.Add(label);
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

        // Fica com as `count` linhas mais novas.
        public void Trim(int count)
        {
            while (_lines.childCount > count) _lines.RemoveAt(0);
        }

        public void Clear()
        {
            if (_lines.childCount > 0) _lines.Clear();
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
    }
}
