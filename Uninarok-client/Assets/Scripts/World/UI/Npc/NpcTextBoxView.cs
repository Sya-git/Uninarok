using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-3, FR-4, FR-10; PLAN-0028 4.5. A caixa (NpcTextBox.uxml) de texto da conversa: a fala com rolagem e o botão Avançar ou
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

        // layer: a UiRoot.HudLayer; positions: UiRoot.Positions; tree: NpcTextBox.uxml. skin e styles podem ser nulos.
        public NpcTextBoxView(VisualElement layer, IWindowPositionStore positions, NpcSkin skin, StyleSheet styles,
            VisualTreeAsset tree)
        {
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            TemplateContainer template = tree.CloneTree();
            _box = template.Q("npc-text-box");
            if (styles != null) _box.styleSheets.Add(styles);

            _scroll = _box.Q<ScrollView>("npc-text-scroll");
            // Nem a rolagem nem as partes da barra pegam o foco: as setas e o Espaço são do NpcDialogBinder.
            _scroll.Query<VisualElement>().ForEach(element => element.focusable = false);

            _label = _box.Q<Label>("npc-text");

            _next = _box.Q<NpcButton>("npc-next");
            _next.Init(skin != null ? skin.NextNormal : null, skin != null ? skin.NextOver : null,
                skin != null ? skin.NextPressed : null, () => NextClicked?.Invoke());
            _close = _box.Q<NpcButton>("npc-close");
            _close.Init(skin != null ? skin.CloseNormal : null, skin != null ? skin.CloseOver : null,
                skin != null ? skin.ClosePressed : null, () => CloseClicked?.Invoke());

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

        // Texto que cabe na área fica no topo: o highValue vem negativo (menos a folga) e levaria o texto ao rodapé.
        void ScrollToEnd() => _scroll.scrollOffset = new Vector2(0f, Mathf.Max(0f, _scroll.verticalScroller.highValue));
    }
}
