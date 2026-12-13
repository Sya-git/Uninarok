using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-5, FR-10; PLAN-0028 4.5. O menu da conversa: as opções em uma lista com rolagem e os botões OK e
    // Cancelar. Arrastável pelo fundo e pela borda, sem título nem X, com a posição lembrada. Só exibe o que recebe e
    // repassa a escolha: as opções chegam já formatadas, e o teclado é do NpcDialogBinder. Thread principal.
    internal sealed class NpcMenuView
    {
        internal const string PositionId = "NpcDialog.Menu";
        const string SelectedClass = "npc-menu-box__row--selected";

        // Onde a caixa começa sem posição lembrada, em unidades do painel: abaixo da caixa de texto.
        static readonly Vector2 DefaultPosition = new Vector2(40f, 240f);

        readonly VisualElement _box;
        readonly ScrollView _scroll;
        readonly NpcButton _ok, _cancel;
        readonly List<Label> _rows = new List<Label>();
        int _selected = -1;

        // layer: a UiRoot.HudLayer; positions: UiRoot.Positions. skin e styles podem ser nulos.
        public NpcMenuView(VisualElement layer, IWindowPositionStore positions, NpcSkin skin, StyleSheet styles)
        {
            _box = new VisualElement { name = "npc-menu-box" };
            _box.AddToClassList("npc-box");
            _box.AddToClassList("npc-menu-box");
            _box.AddToClassList("ui-blocks-world");
            if (styles != null) _box.styleSheets.Add(styles);

            _scroll = new ScrollView(ScrollViewMode.Vertical) { name = "npc-menu-scroll" };
            _scroll.AddToClassList("npc-menu-box__scroll");
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            // Nem a rolagem nem as partes da barra pegam o foco: as setas e o Enter são do NpcDialogBinder.
            _scroll.Query<VisualElement>().ForEach(element => element.focusable = false);
            _box.Add(_scroll);

            // A linha dos botões não pega o ponteiro: o vazio dela é o fundo da caixa, que arrasta.
            var footer = new VisualElement { name = "npc-menu-footer", pickingMode = PickingMode.Ignore };
            footer.AddToClassList("npc-box__footer");
            _box.Add(footer);

            _ok = new NpcButton("npc-menu-ok", "OK", skin != null ? skin.OkNormal : null,
                skin != null ? skin.OkOver : null, skin != null ? skin.OkPressed : null, Confirm);
            _cancel = new NpcButton("npc-menu-cancel", "Cancel", skin != null ? skin.CancelNormal : null,
                skin != null ? skin.CancelOver : null, skin != null ? skin.CancelPressed : null,
                () => CancelClicked?.Invoke());
            footer.Add(_ok);
            footer.Add(_cancel);

            layer.Add(_box);
            _box.AddManipulator(new UiDragMover(_box, PositionId, positions, DefaultPosition));
            Refresh(NpcPrompt.None, null);
        }

        // A opção escolhida, base 0.
        public event Action<int> Chosen;
        public event Action CancelClicked;

        // -1: menu escondido.
        public int SelectedIndex => _selected;

        internal VisualElement Box => _box;
        internal ScrollView Scroll => _scroll;
        internal IReadOnlyList<Label> Rows => _rows;
        internal VisualElement OkButton => _ok;
        internal VisualElement CancelButton => _cancel;

        // As mesmas opções mantêm a seleção e a rolagem: o modelo também avisa mudanças que não são do menu.
        public void Refresh(NpcPrompt prompt, IReadOnlyList<string> richOptions)
        {
            bool shown = prompt == NpcPrompt.Menu;
            _box.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            if (!shown) Clear();
            else if (!Shows(richOptions)) Fill(richOptions);
        }

        // As setas: anda na lista sem dar a volta e deixa a linha à vista.
        public void MoveSelection(int delta)
        {
            if (_rows.Count == 0) return;

            Select(Mathf.Clamp(_selected + delta, 0, _rows.Count - 1));
            _scroll.ScrollTo(_rows[_selected]);
        }

        // OK (e o Enter): escolhe a linha selecionada.
        public void Confirm()
        {
            if (_selected >= 0) Chosen?.Invoke(_selected);
        }

        bool Shows(IReadOnlyList<string> options)
        {
            if (options.Count != _rows.Count) return false;
            for (int i = 0; i < _rows.Count; i++)
                if (_rows[i].text != options[i]) return false;
            return true;
        }

        void Fill(IReadOnlyList<string> options)
        {
            Clear();
            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                var row = new Label(options[i]) { focusable = false, enableRichText = true };
                row.AddToClassList("npc-menu-box__row");
                row.RegisterCallback<ClickEvent>(e => Clicked(index, e));
                _rows.Add(row);
                _scroll.Add(row);
            }
            if (_rows.Count > 0) Select(0);
        }

        void Clear()
        {
            _selected = -1;
            _rows.Clear();
            _scroll.Clear();
            _scroll.scrollOffset = Vector2.zero;
        }

        // O duplo clique só escolhe na linha que o primeiro clique já selecionou.
        void Clicked(int index, ClickEvent e)
        {
            if (e.button != 0) return;

            bool again = index == _selected;
            Select(index);
            if (again && e.clickCount >= 2) Confirm();
        }

        void Select(int index)
        {
            if (_selected >= 0) _rows[_selected].RemoveFromClassList(SelectedClass);
            _selected = index;
            _rows[index].AddToClassList(SelectedClass);
        }
    }
}
