using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela de inventário na tela (SPEC-0026 FR-3 a FR-5, FR-7, FR-12, FR-17; PLAN-0026 4.6): coluna das quatro abas, grade em
    /// pool com rolagem e rodapé com peso, espaços, trava e alça de redimensionar. Só desenha o
    /// <see cref="InventoryWindowModel"/> e repassa os eventos a ele. Peça de skin nula: o estilo simples de Inventory.uss.
    /// Thread principal.
    /// </summary>
    public sealed class InventoryView
    {
        public const string WindowId = "inventory";

        const int SlotSize = 32;                     // o mesmo de Inventory.uss
        const int TabsWidth = 21, PlainTabsWidth = 34;
        const int TabsHeight = 134;                  // a altura das imagens tab_pri_*
        const int TabCount = 4;
        const byte AmmoType = 10;                    // tipo no fio (PLAN-0026 H9)
        static readonly string[] TabTexts = { "Item", "Equip", "Etc", "Fav" };

        readonly InventorySkin _skin;
        readonly bool _skinnedTabs;
        readonly VisualElement _tabs;
        readonly VisualElement[] _tabAreas = new VisualElement[TabCount];
        readonly ScrollView _grid;
        readonly List<InventorySlotView> _slots = new List<InventorySlotView>();
        readonly Label _weight, _count;
        readonly Button _lock;
        readonly VisualElement _resize;

        ItemDatabase _items;
        ItemIconCache _icons;
        InventoryWindowModel _model;
        OwnInventory _inventory;
        OwnStatus _status;

        int _shownSlots;
        int _shownModelVersion = -1, _shownInventoryVersion = -1, _shownStatusVersion = -1, _shownIconVersion = -1;
        InventoryTab? _shownTab;
        long _shownWeight = -1, _shownMaxWeight = -1;
        int _shownCount = -1, _shownLimit = -1;

        public InventoryView(UiRoot root, InventorySkin skin, StyleSheet style, ItemIconCache icons, ItemDatabase items)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            _skin = skin;
            _icons = icons;
            _items = items;
            WarnMissing(skin);

            Window = new UiWindow(WindowId, "Inventário", root.Skin) { ShowMinimize = true };
            Window.AddToClassList("inventory-window");
            if (style != null) Window.styleSheets.Add(style);
            Window.MinimizeClicked += OnMinimize;

            var body = new VisualElement { name = "inventory-body" };
            body.AddToClassList("inventory-body");
            Window.Content.Add(body);

            _skinnedTabs = skin != null && skin.TabItem != null && skin.TabEquip != null && skin.TabEtc != null && skin.TabFav != null;
            _tabs = new VisualElement { name = "inventory-tabs" };
            _tabs.AddToClassList("inventory-tabs");
            _tabs.style.width = _skinnedTabs ? TabsWidth : PlainTabsWidth;
            _tabs.style.height = TabsHeight;
            body.Add(_tabs);
            for (int i = 0; i < TabCount; i++) _tabAreas[i] = TabArea((InventoryTab)i);

            _grid = new ScrollView(ScrollViewMode.Vertical) { name = "inventory-grid" };
            _grid.AddToClassList("inventory-grid");
            _grid.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _grid.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            _grid.contentContainer.style.flexDirection = FlexDirection.Row;
            _grid.contentContainer.style.flexWrap = Wrap.Wrap;
            // Na descida, antes da rolagem própria do ScrollView: um passo da roda é uma linha.
            _grid.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
            body.Add(_grid);

            var footer = new VisualElement { name = "inventory-footer" };
            footer.AddToClassList("inventory-footer");
            Window.Footer.Add(footer);

            FooterIcon(footer, skin != null ? skin.WeightIcon : null, "Peso");
            _weight = FooterText(footer, "inventory-weight");
            FooterIcon(footer, skin != null ? skin.CountIcon : null, "Itens");
            _count = FooterText(footer, "inventory-count");

            _lock = new Button(OnLock) { name = "inventory-lock", focusable = false };
            _lock.AddToClassList("inventory-lock");
            if (skin == null || skin.DropLockOn == null || skin.DropLockOff == null) _lock.AddToClassList("inventory-lock--plain");
            footer.Add(_lock);

            _resize = new VisualElement { name = "inventory-resize" };
            _resize.AddToClassList("inventory-resize");
            Sprite handle = skin != null ? skin.ResizeHandle : null;
            if (handle != null) _resize.style.backgroundImage = new StyleBackground(handle);
            else _resize.AddToClassList("inventory-resize--plain");
            _resize.AddManipulator(new UiResizer(new Vector2(SlotSize, SlotSize),
                new Vector2Int(InventoryWindowModel.MinColumns, InventoryWindowModel.MinRows),
                new Vector2Int(InventoryWindowModel.MaxColumns, InventoryWindowModel.MaxRows), CurrentSize, OnResized));
            footer.Add(_resize);
        }

        public UiWindow Window { get; }

        public void Bind(InventoryWindowModel model, OwnInventory inventory, OwnStatus status)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _status = status ?? throw new ArgumentNullException(nameof(status));
            _shownModelVersion = -1;
            Refresh();
        }

        /// <summary>Os dados de item que só chegaram depois de a janela nascer (PLAN-0026 4.7): redesenha com eles.</summary>
        internal void SetData(ItemDatabase items, ItemIconCache icons)
        {
            _items = items;
            _icons = icons;
            _shownModelVersion = -1;
            Refresh();
        }

        /// <summary>Redesenha se uma das versões mudou (senão, só compara inteiros).</summary>
        public void Refresh()
        {
            if (_model == null) return;
            _model.Sync(_inventory);
            int iconVersion = _icons != null ? _icons.Version : 0;
            bool content = _model.Version != _shownModelVersion || _inventory.Version != _shownInventoryVersion ||
                           iconVersion != _shownIconVersion;
            if (!content && _status.Version == _shownStatusVersion) return;
            _shownModelVersion = _model.Version;
            _shownInventoryVersion = _inventory.Version;
            _shownIconVersion = iconVersion;
            _shownStatusVersion = _status.Version;

            if (content)
            {
                ApplySize();
                ApplyTab();
                BindSlots();
                ApplyLock();
                Window.Collapsed = _model.Collapsed;
            }
            BindFooter();
        }

        // ---- para os testes ----

        internal int SlotCount => _shownSlots;
        internal InventorySlotView SlotAt(int position) => _slots[position];
        internal VisualElement TabHeader(InventoryTab tab) => _tabAreas[(int)tab];
        internal ScrollView Grid => _grid;
        internal Label WeightLabel => _weight;
        internal Label CountLabel => _count;
        internal Button LockButton => _lock;
        internal VisualElement ResizeHandle => _resize;

        // ---- desenho ----

        // A largura fica fixa na janela para ela não encolher até o título quando minimizada.
        void ApplySize()
        {
            int gridWidth = _model.Columns * SlotSize;
            Window.style.width = gridWidth + (_skinnedTabs ? TabsWidth : PlainTabsWidth);
            _grid.style.width = gridWidth;
            _grid.style.height = _model.Rows * SlotSize;
        }

        void ApplyTab()
        {
            InventoryTab tab = _model.Tab;
            if (_shownTab == tab) return;
            _shownTab = tab;
            _grid.scrollOffset = Vector2.zero;

            for (int i = 0; i < TabCount; i++) _tabAreas[i].EnableInClassList("inventory-tab--selected", i == (int)tab);
            if (!_skinnedTabs) return;
            Sprite column = tab == InventoryTab.Item ? _skin.TabItem
                : tab == InventoryTab.Equip ? _skin.TabEquip
                : tab == InventoryTab.Etc ? _skin.TabEtc
                : _skin.TabFav;
            _tabs.style.backgroundImage = new StyleBackground(column);
        }

        // PLAN-0026 4.6: a grade cheia, ou linhas inteiras para os itens que passam dela.
        void BindSlots()
        {
            int columns = _model.Columns;
            int count = _model.Count;
            int shown = Math.Max(columns * _model.Rows, (count + columns - 1) / columns * columns);

            while (_slots.Count < shown)
            {
                var slot = new InventorySlotView(_skin) { name = "inventory-slot-" + _slots.Count };
                _slots.Add(slot);
                _grid.contentContainer.Add(slot);
            }
            for (int i = 0; i < _slots.Count; i++)
                _slots[i].style.display = i < shown ? DisplayStyle.Flex : DisplayStyle.None;
            _shownSlots = shown;

            for (int i = 0; i < shown; i++)
            {
                Sprite icon = null;
                int amount = 0;
                bool isNew = false;
                if (i < count)
                {
                    ushort index = _model.IndexAt(i);
                    if (_inventory.TryGet(index, out var item))
                    {
                        _icons?.TryGet(item.ItemId, item.Identified, out icon);
                        // FR-5: empilhável é tudo o que não se veste, mais a munição.
                        if (!item.Equippable || item.Type == AmmoType) amount = item.Amount;
                        isNew = _model.IsNew(index);
                    }
                }
                _slots[i].Bind(icon, amount, isNew);
            }
        }

        void ApplyLock()
        {
            bool locked = _model.DropLocked;
            _lock.EnableInClassList("inventory-lock--on", locked);
            Sprite sprite = _skin == null ? null : locked ? _skin.DropLockOn : _skin.DropLockOff;
            bool plain = _lock.ClassListContains("inventory-lock--plain");
            _lock.style.backgroundImage = !plain ? new StyleBackground(sprite) : new StyleBackground();
            _lock.text = plain ? (locked ? "T" : "L") : string.Empty;   // travado ou livre
        }

        // Os textos só são refeitos quando o número muda: a versão do status sobe também com HP e SP.
        void BindFooter()
        {
            if (_status.Weight != _shownWeight || _status.MaxWeight != _shownMaxWeight)
            {
                _shownWeight = _status.Weight;
                _shownMaxWeight = _status.MaxWeight;
                _weight.text = _status.WeightText();
            }
            OwnStatus.WeightColour colour = _status.WeightColourFor(_inventory.OverweightPercent);
            _weight.EnableInClassList("inventory-weight--orange", colour == OwnStatus.WeightColour.Orange);
            _weight.EnableInClassList("inventory-weight--red", colour == OwnStatus.WeightColour.Red);

            int count = _inventory.Count;
            if (count == _shownCount && _inventory.Limit == _shownLimit) return;
            _shownCount = count;
            _shownLimit = _inventory.Limit;
            _count.text = $"{count} / {_shownLimit}";
        }

        // ---- montagem ----

        // Cada área cobre um quarto da coluna; o desenho das abas é a imagem única da coluna.
        VisualElement TabArea(InventoryTab tab)
        {
            var area = new VisualElement { name = "inventory-tab-" + tab };
            area.AddToClassList("inventory-tab");
            if (!_skinnedTabs)
            {
                area.AddToClassList("inventory-tab--plain");
                var label = new Label(TabTexts[(int)tab]) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("inventory-tab__text");
                area.Add(label);
            }
            area.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.button != 0 || _model == null) return;
                _model.SelectTab(tab);
                Refresh();
            });
            _tabs.Add(area);
            return area;
        }

        static void FooterIcon(VisualElement footer, Sprite sprite, string text)
        {
            if (sprite == null)
            {
                var label = new Label(text) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("inventory-footer__text");
                footer.Add(label);
                return;
            }

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("inventory-footer__icon");
            icon.style.width = sprite.rect.width;
            icon.style.height = sprite.rect.height;
            icon.style.backgroundImage = new StyleBackground(sprite);
            footer.Add(icon);
        }

        static Label FooterText(VisualElement footer, string labelName)
        {
            var label = new Label { name = labelName, pickingMode = PickingMode.Ignore };
            label.AddToClassList("inventory-footer__text");
            label.AddToClassList("inventory-footer__value");
            footer.Add(label);
            return label;
        }

        // Um LogWarning por peça ausente, uma vez por janela (ela nasce uma vez). Sem skin, todas estão ausentes.
        static void WarnMissing(InventorySkin skin)
        {
            bool has = skin != null;
            Warn(has ? skin.TabItem : null, "tab_pri_01");
            Warn(has ? skin.TabEquip : null, "tab_pri_02");
            Warn(has ? skin.TabEtc : null, "tab_pri_03");
            Warn(has ? skin.TabFav : null, "tab_pri_04");
            Warn(has ? skin.Slot : null, "itemwin_mid");
            Warn(has ? skin.NewItem : null, "new_item");
            Warn(has ? skin.DropLockOn : null, "item_drop_lock_on");
            Warn(has ? skin.DropLockOff : null, "item_drop_lock_off");
            Warn(has ? skin.WeightIcon : null, "icon_weight");
            Warn(has ? skin.CountIcon : null, "icon_num");
            Warn(has ? skin.ResizeHandle : null, "btn_comparison_resize");
        }

        static void Warn(Sprite piece, string source)
        {
            if (piece == null) Debug.LogWarning($"[InventorySkin] Imagem ausente: {source}. Usando o estilo simples.");
        }

        // ---- eventos ----

        void OnMinimize()
        {
            if (_model == null) return;
            _model.ToggleCollapsed();
            Refresh();
        }

        void OnLock()
        {
            if (_model == null) return;
            _model.ToggleDropLock();
            Refresh();
        }

        Vector2Int CurrentSize() => _model != null ? new Vector2Int(_model.Columns, _model.Rows)
            : new Vector2Int(InventoryWindowModel.MinColumns, InventoryWindowModel.MinRows);

        void OnResized(Vector2Int size)
        {
            if (_model == null) return;
            _model.Resize(size.x, size.y);
            Refresh();
        }

        // A linha de cima vai para o múltiplo seguinte do slot, sem passar das linhas que existem.
        void OnWheel(WheelEvent evt)
        {
            evt.StopImmediatePropagation();
            if (_model == null || evt.delta.y == 0f) return;

            int last = _shownSlots / _model.Columns - _model.Rows;
            int row = Mathf.RoundToInt(_grid.scrollOffset.y / SlotSize) + (evt.delta.y > 0f ? 1 : -1);
            _grid.scrollOffset = new Vector2(0f, Mathf.Clamp(row, 0, last) * SlotSize);
        }
    }
}
