using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-3, FR-4, FR-10; PLAN-0028 4.5. A caixa de texto da conversa: a fala com rolagem e o botão Avançar ou
    // Fechar. Arrastável pelo fundo e pela borda, sem título nem X, com a posição lembrada. Só exibe o que recebe e
    // repassa os cliques: o texto chega já formatado e quem assina o modelo é o NpcDialogBinder. Thread principal.
    internal sealed class NpcTextBoxView
    {
        internal const string PositionId = "NpcDialog.Text";

        // Onde a caixa começa sem posição lembrada, em unidades do painel.
        static readonly Vector2 DefaultPosition = new Vector2(40f, 60f);

        readonly VisualElement _box;
        readonly ScrollView _scroll;
        readonly Label _label;
        readonly NpcButton _next, _close;
        readonly Action _scrollToEnd;

        // layer: a UiRoot.HudLayer; positions: UiRoot.Positions. skin e styles podem ser nulos.
        public NpcTextBoxView(VisualElement layer, IWindowPositionStore positions, NpcSkin skin, StyleSheet styles)
        {
            _box = new VisualElement { name = "npc-text-box" };
            _box.AddToClassList("npc-box");
            _box.AddToClassList("npc-text-box");
            _box.AddToClassList("ui-blocks-world");
            if (styles != null) _box.styleSheets.Add(styles);

            _scroll = new ScrollView(ScrollViewMode.Vertical) { name = "npc-text-scroll" };
            _scroll.AddToClassList("npc-text-box__scroll");
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            // Nem a rolagem nem as partes da barra pegam o foco: as setas e o Espaço são do NpcDialogBinder.
            _scroll.Query<VisualElement>().ForEach(element => element.focusable = false);
            _box.Add(_scroll);

            _label = new Label { name = "npc-text", pickingMode = PickingMode.Ignore, enableRichText = true };
            _label.AddToClassList("npc-text-box__text");
            _scroll.Add(_label);

            // A linha dos botões não pega o ponteiro: o vazio dela é o fundo da caixa, que arrasta.
            var footer = new VisualElement { name = "npc-text-footer", pickingMode = PickingMode.Ignore };
            footer.AddToClassList("npc-box__footer");
            _box.Add(footer);

            _next = new NpcButton("npc-next", "Next", skin != null ? skin.NextNormal : null,
                skin != null ? skin.NextOver : null, skin != null ? skin.NextPressed : null,
                () => NextClicked?.Invoke());
            _close = new NpcButton("npc-close", "Close", skin != null ? skin.CloseNormal : null,
                skin != null ? skin.CloseOver : null, skin != null ? skin.ClosePressed : null,
                () => CloseClicked?.Invoke());
            footer.Add(_next);
            footer.Add(_close);

            // A altura do texto só é conhecida depois do layout; a rolagem vai ao fim na atualização seguinte, quando a
            // barra já tem o novo limite.
            _scrollToEnd = ScrollToEnd;
            _label.RegisterCallback<GeometryChangedEvent>(_ => _scroll.schedule.Execute(_scrollToEnd));

            layer.Add(_box);
            _box.AddManipulator(new UiDragMover(_box, PositionId, positions, DefaultPosition));
            Refresh(false, "", NpcPrompt.None);
        }

        public event Action NextClicked;
        public event Action CloseClicked;

        internal VisualElement Box => _box;
        internal ScrollView Scroll => _scroll;
        internal Label Text => _label;
        internal VisualElement NextButton => _next;
        internal VisualElement CloseButton => _close;

        // Avançar e Fechar mostram a caixa mesmo sem fala antes (0x00B5 sozinho), senão não haveria o botão.
        public void Refresh(bool boxOpen, string richText, NpcPrompt prompt)
        {
            bool next = prompt == NpcPrompt.Next, close = prompt == NpcPrompt.Close;
            _label.text = richText;
            _next.style.display = next ? DisplayStyle.Flex : DisplayStyle.None;
            _close.style.display = close ? DisplayStyle.Flex : DisplayStyle.None;
            _box.style.display = boxOpen || next || close ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void ScrollToEnd() => _scroll.scrollOffset = new Vector2(0f, _scroll.verticalScroller.highValue);
    }
}
