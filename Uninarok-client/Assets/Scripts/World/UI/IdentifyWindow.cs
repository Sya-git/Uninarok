using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela de identificação (SPEC-0026 FR-16; PLAN-0026 4.11): uma linha por item da <c>IdentifyList</c>, OK e Cancelar.
    /// Uma <see cref="UiWindow"/> criada uma vez e reaproveitada. Não é modal, não captura o teclado e não liga trava. Fechar
    /// por qualquer caminho com a lista aberta a cancela. A hierarquia vem de IdentifyWindow.uxml e de IdentifyRow.uxml. Thread
    /// principal.
    /// </summary>
    public sealed class IdentifyWindow : IDisposable
    {
        public const string WindowId = "inventory.identify";
        const string SelectedClass = "identify__row--selected";

        sealed class Row
        {
            public VisualElement Root, Icon;
            public Label Name;
            public ushort Index;
            public uint ItemId;
        }

        readonly UiWindowManager _windows;
        readonly ItemDatabase _items;
        readonly ItemIconCache _icons;
        readonly VisualTreeAsset _rowTree;
        readonly UiWindow _window;
        readonly ScrollView _list;
        readonly Button _ok, _cancel;
        readonly List<Row> _rows = new List<Row>();
        // Índices já postos em linha: a lista vem do servidor e pode repetir, e cada item aparece uma vez.
        readonly bool[] _listed = new bool[OwnInventory.Capacity];

        OwnInventory _inventory;
        IReadOnlyList<ushort> _shownList;
        int _shownInventoryVersion, _shownIconVersion;
        int _rowCount;
        ushort _selected;   // 0: nenhuma linha

        /// <param name="windows">gerenciador onde a janela é registrada (o do <c>UiRoot</c>)</param>
        /// <param name="position">posição inicial, em pixels de painel</param>
        public IdentifyWindow(UiWindowManager windows, UiSkin skin, StyleSheet style, VisualTreeAsset windowTree,
            VisualTreeAsset rowTree, OwnInventory inventory, ItemDatabase items, ItemIconCache icons, Vector2 position)
        {
            if (windowTree == null) throw new ArgumentNullException(nameof(windowTree));
            if (rowTree == null) throw new ArgumentNullException(nameof(rowTree));
            _rowTree = rowTree;
            _windows = windows ?? throw new ArgumentNullException(nameof(windows));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _items = items ?? throw new ArgumentNullException(nameof(items));
            _icons = icons;

            _window = new UiWindow(WindowId, "Identificar", skin);
            _window.AddToClassList("identify");
            if (style != null) _window.styleSheets.Add(style);

            TemplateContainer template = windowTree.CloneTree();
            _list = template.Q<ScrollView>("identify-list");
            _window.Content.Add(_list);

            VisualElement buttons = template.Q("identify-buttons");
            _window.Footer.Add(buttons);
            _ok = buttons.Q<Button>("identify-ok");
            _ok.clicked += OnOk;
            _cancel = buttons.Q<Button>("identify-cancel");
            _cancel.clicked += () => _windows.Close(_window);

            _windows.Add(_window, position);
            _windows.Closed += OnClosed;
        }

        /// <summary>
        /// Abre, atualiza ou fecha conforme <c>IdentifyList</c>. Lista nova abre na frente com a primeira linha selecionada; sem
        /// linha que sirva, a lista é cancelada. Sem mudança, só compara.
        /// </summary>
        public void Refresh()
        {
            IReadOnlyList<ushort> list = _inventory.IdentifyList;
            if (list == null)
            {
                _shownList = null;
                _windows.Close(_window);
                return;
            }

            int iconVersion = _icons != null ? _icons.Version : 0;
            bool newList = !ReferenceEquals(list, _shownList);
            if (!newList && _inventory.Version == _shownInventoryVersion)
            {
                if (iconVersion == _shownIconVersion) return;
                _shownIconVersion = iconVersion;
                for (int i = 0; i < _rowCount; i++) BindIcon(_rows[i]);
                return;
            }

            _shownList = list;
            _shownInventoryVersion = _inventory.Version;
            _shownIconVersion = iconVersion;
            if (newList) _selected = 0;
            BindRows(list);
            if (_rowCount == 0)
            {
                _inventory.CancelIdentify();   // o IdentifyChanged volta aqui e fecha
                return;
            }

            if (newList) _windows.Open(_window);
        }

        /// <summary>Outra sessão: passa a olhar o inventário dela.</summary>
        internal void Bind(OwnInventory inventory)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _shownList = null;
        }

        public void Dispose() => _windows.Closed -= OnClosed;

        // ---- para os testes ----

        internal UiWindow Window => _window;
        internal int RowCount => _rowCount;
        internal VisualElement RowAt(int position) => _rows[position].Root;
        internal string RowText(int position) => _rows[position].Name.text;
        internal ushort SelectedIndex => _selected;
        internal Button OkButton => _ok;
        internal Button CancelButton => _cancel;

        // ---- linhas ----

        // Só entra o índice que ainda tem item não identificado, uma vez: no máximo uma linha por posição do inventário.
        void BindRows(IReadOnlyList<ushort> list)
        {
            Array.Clear(_listed, 0, _listed.Length);
            _rowCount = 0;
            bool keepsSelection = false;
            for (int i = 0; i < list.Count; i++)
            {
                ushort index = list[i];
                if (!_inventory.TryGet(index, out var item) || item.Identified || _listed[index - OwnInventory.FirstIndex]) continue;
                _listed[index - OwnInventory.FirstIndex] = true;

                Row row = _rowCount < _rows.Count ? _rows[_rowCount] : NewRow();
                _rowCount++;
                row.Index = index;
                row.ItemId = item.ItemId;
                row.Name.text = _items.Name(item.ItemId, false);
                row.Root.style.display = DisplayStyle.Flex;
                BindIcon(row);
                keepsSelection |= index == _selected;
            }

            for (int i = _rowCount; i < _rows.Count; i++) _rows[i].Root.style.display = DisplayStyle.None;
            Select(keepsSelection ? _selected : _rowCount > 0 ? _rows[0].Index : (ushort)0);
        }

        Row NewRow()
        {
            VisualElement root = _rowTree.CloneTree().Q(className: "identify__row");
            var row = new Row
            {
                Root = root, Icon = root.Q(className: "identify__icon"), Name = root.Q<Label>(className: "identify__name"),
            };
            row.Root.RegisterCallback<PointerDownEvent>(_ => Select(row.Index));
            _rows.Add(row);
            _list.contentContainer.Add(row.Root);
            return row;
        }

        void BindIcon(Row row)
        {
            Sprite icon = null;
            _icons?.TryGet(row.ItemId, false, out icon);
            row.Icon.style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground();
        }

        void Select(ushort index)
        {
            _selected = index;
            for (int i = 0; i < _rowCount; i++) _rows[i].Root.EnableInClassList(SelectedClass, _rows[i].Index == index);
        }

        // Com o envio recusado (mapa carregando) a lista segue, e a janela também.
        void OnOk()
        {
            if (_selected != 0) _inventory.ChooseIdentify(_selected);
        }

        // Cancelar, X, Esc e CloseAll. Depois de escolher ou descartar a lista já é nula, e nada é enviado.
        void OnClosed(UiWindow closed)
        {
            if (ReferenceEquals(closed, _window)) _inventory.CancelIdentify();
        }
    }
}
