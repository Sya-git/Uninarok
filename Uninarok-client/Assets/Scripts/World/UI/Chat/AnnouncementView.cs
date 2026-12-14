using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-14; PLAN-0022 4.6. O anúncio em letras grandes no topo do Overlay, um só por vez: o novo substitui o
    // anterior e recomeça o tempo. Não pega o ponteiro. Thread principal.
    internal sealed class AnnouncementView
    {
        readonly Label _label;
        readonly IVisualElementScheduledItem _expiry;

        public AnnouncementView(VisualElement layer, StyleSheet styles)
        {
            _label = new Label { name = "chat-announcement", pickingMode = PickingMode.Ignore };
            _label.AddToClassList("chat-announcement");
            if (styles != null) _label.styleSheets.Add(styles);
            layer.Add(_label);
            _expiry = _label.schedule.Execute(Hide);
            Hide();
        }

        // `rgb`: a cor 0xRRGGBB pedida pelo servidor. Os códigos ^RRGGBB do texto são convertidos, como na linha do chat.
        public void Show(string text, uint rgb, float seconds)
        {
            _label.text = RoColorText.ToRichText(text);
            _label.style.color = ChatHistoryView.ToColor(rgb);
            _label.style.display = DisplayStyle.Flex;
            _expiry.ExecuteLater((long)(seconds * 1000f));
        }

        public void Hide()
        {
            _expiry?.Pause();
            _label.style.display = DisplayStyle.None;
        }

        public void Dispose() => _label.RemoveFromHierarchy();
    }
}
