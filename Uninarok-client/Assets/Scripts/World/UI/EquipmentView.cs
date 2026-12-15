using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela Equipamentos na tela (SPEC-0027 FR-1 a FR-7, FR-10 a FR-12; PLAN-0027 4.6). Desenha o
    /// <see cref="EquipmentWindowModel"/> e avisa por evento os pedidos. A hierarquia vem de EquipmentWindow.uxml; peça de skin
    /// nula: o estilo simples de Equipment.uss. Thread principal.
    /// </summary>
    public sealed class EquipmentView
    {
        public const string WindowId = "equipment";

        const string PlainBackgroundClass = "equipment-background--plain";
        const string SelectedTabClass = "equip-tab--selected";
        const string TargetClass = "equip-slot--target";
        const int TabCount = 2;

        readonly UiRoot _root;
        readonly EquipmentSkin _skin;
        readonly EquipSlotView[] _slots = new EquipSlotView[EquipSlots.Count];
        readonly VisualElement[] _tabHeaders = new VisualElement[TabCount];
        readonly VisualElement[] _panels = new VisualElement[TabCount];
        readonly VisualElement _background;
        readonly Image _portrait;
        readonly Toggle _showEquip;
        readonly Button _bonus;
        readonly HotbarTooltip _tooltip;

        ItemDatabase _items;
        ItemIconCache _icons;
        EquipmentWindowModel _model;
        OwnInventory _inventory;
        OwnAttributes _attributes;

        int _shownModelVersion = -1, _shownIconVersion = -1, _shownAttributesVersion = -1;
        int _shownTab = -1;
        object _shownDrag;              // o payload do arrasto que o destaque mostra; nulo: sem destaque
        int _shownDragVersion = -1;

        public EquipmentView(UiRoot root, EquipmentSkin skin, StyleSheet style, VisualTreeAsset windowTree,
            ItemIconCache icons, ItemDatabase items)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (windowTree == null) throw new ArgumentNullException(nameof(windowTree));
            _root = root;
            _skin = skin;
            _icons = icons;
            _items = items;
            WarnMissing(skin);

            Window = new UiWindow(WindowId, "Equipamentos", root.Skin) { ShowMinimize = true };
            Window.AddToClassList("equipment-window");
            if (style != null) Window.styleSheets.Add(style);
            Window.MinimizeClicked += OnMinimize;

            TemplateContainer template = windowTree.CloneTree();
            VisualElement body = template.Q("equipment-body");
            VisualElement footer = template.Q("equipment-footer");
            Window.Content.Add(body);
            Window.Footer.Add(footer);

            _background = body.Q("equipment-background");
            _portrait = body.Q<Image>("equipment-portrait");
            _panels[0] = body.Q("equipment-panel-equip");
            _panels[1] = body.Q("equipment-panel-special");
            _tabHeaders[0] = TabHeaderArea(body, "equipment-tab-equip", 0);
            _tabHeaders[1] = TabHeaderArea(body, "equipment-tab-special", 1);
            body.Query<EquipSlotView>().ForEach(InitSlot);

            _showEquip = footer.Q<Toggle>("equipment-show");
            _showEquip.RegisterValueChangedCallback(OnShowEquip);
            _bonus = footer.Q<Button>("equipment-bonus");
            _bonus.clicked += () => BonusClicked?.Invoke();

            // O UI Toolkit em execução não desenha o tooltip: o texto do botão vai no mesmo Label da barra (FR-12).
            _tooltip = new HotbarTooltip(template.Q<Label>("hotbar-tooltip"), root.Overlay);
            if (style != null) _tooltip.Label.styleSheets.Add(style);
            _bonus.RegisterCallback<PointerEnterEvent>(evt => _tooltip.Show(_bonus.tooltip, evt.position));
            _bonus.RegisterCallback<PointerMoveEvent>(evt => _tooltip.Show(_bonus.tooltip, evt.position));
            _bonus.RegisterCallback<PointerLeaveEvent>(_ => _tooltip.Hide());
            // Janela fechada ou minimizada com o ponteiro parado no botão: não há PointerLeave.
            Window.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (!IsShown(_bonus)) _tooltip.Hide();
            });
        }

        public UiWindow Window { get; }
        public Image PortraitImage => _portrait;

        public void Bind(EquipmentWindowModel model, OwnInventory inventory, OwnAttributes attributes)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            _shownModelVersion = -1;
            _shownAttributesVersion = -1;
            _shownDragVersion = -1;
            Refresh();
        }

        /// <summary>Os dados de item que só chegaram depois de a janela nascer: redesenha com eles.</summary>
        internal void SetData(ItemDatabase items, ItemIconCache icons)
        {
            _items = items;
            _icons = icons;
            _shownModelVersion = -1;
            Refresh();
        }

        /// <summary>Redesenha se uma das versões ou o arrasto mudou (senão, só compara inteiros e a referência).</summary>
        public void Refresh()
        {
            if (_model == null) return;

            _model.Sync(_inventory);   // sobe model.Version a cada versão nova do inventário
            int iconVersion = _icons != null ? _icons.Version : 0;
            if (_model.Version != _shownModelVersion || iconVersion != _shownIconVersion)
            {
                _shownModelVersion = _model.Version;
                _shownIconVersion = iconVersion;
                ApplyTab();
                BindSlots();
                Window.Collapsed = _model.Collapsed;
            }

            // Antes da saída pela versão dos atributos: o arrasto começa e acaba sem mudar versão nenhuma.
            object drag = _root.Drag.ActivePayload;
            if (!ReferenceEquals(drag, _shownDrag) || _model.Version != _shownDragVersion) Highlight(drag);

            if (_attributes.Version == _shownAttributesVersion) return;
            _shownAttributesVersion = _attributes.Version;
            // Sem notificar: o que veio do jogo não volta como pedido (FR-10).
            _showEquip.SetValueWithoutNotify(_attributes.ShowEquip);
        }

        /// <summary>Duplo clique num slot (FR-6).</summary>
        public event Action<ushort> UnequipRequested;

        /// <summary>Botão direito num slot (FR-6).</summary>
        public event Action<ushort> DescriptionRequested;

        /// <summary>Item do inventário solto num slot (FR-6).</summary>
        public event Action<ushort, EquipSlot> EquipRequested;

        /// <summary>A caixa <c>Show Equip</c> mudada pelo jogador (FR-10).</summary>
        public event Action<bool> ShowEquipChanged;

        /// <summary>Botão <c>Bônus de Equip</c> do rodapé (FR-12).</summary>
        public event Action BonusClicked;

        // ---- para os testes ----

        internal EquipSlotView SlotAt(EquipSlot slot) => _slots[(int)slot];
        internal VisualElement TabHeader(int tab) => _tabHeaders[tab];
        /// <summary>O elemento que leva a imagem de fundo da aba.</summary>
        internal VisualElement Background => _background;
        internal Toggle ShowEquipToggle => _showEquip;
        internal Button BonusButton => _bonus;
        internal Label Tooltip => _tooltip.Label;

        // ---- desenho ----

        void ApplyTab()
        {
            int tab = _model.Tab;
            if (tab == _shownTab) return;
            _shownTab = tab;

            for (int i = 0; i < TabCount; i++)
            {
                _tabHeaders[i].EnableInClassList(SelectedTabClass, i == tab);
                _panels[i].style.display = i == tab ? DisplayStyle.Flex : DisplayStyle.None;
            }

            Sprite background = _skin == null ? null : tab == 0 ? _skin.Background : _skin.SpecialBackground;
            _background.EnableInClassList(PlainBackgroundClass, background == null);
            _background.style.backgroundImage = background != null ? new StyleBackground(background) : new StyleBackground();
        }

        // O nome e o ícone só são refeitos quando o item do slot muda (EquipSlotView).
        void BindSlots()
        {
            for (int i = 0; i < EquipSlots.Count; i++)
            {
                ushort index = _model.IndexAt((EquipSlot)i);
                // Sem os dados de item ainda, o slot fica vazio.
                if (index == 0 || _items == null || !_inventory.TryGet(index, out var item))
                {
                    _slots[i].Unbind();
                    continue;
                }

                Sprite icon = null;
                _icons?.TryGet(item.ItemId, item.Identified, out icon);
                _slots[i].Bind(_items, in item, icon);
            }
        }

        // ---- cliques e arrasto (FR-6) ----

        // Os slots vêm do UXML e nascem uma vez: os callbacks e o destino do arrasto também.
        void InitSlot(EquipSlotView slot)
        {
            _slots[(int)slot.Slot] = slot;
            slot.userData = new SlotTarget(this, slot.Slot);
            slot.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 1 && TryIndexAt(slot.Slot, out ushort index)) DescriptionRequested?.Invoke(index);
            });
            slot.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.button == 0 && evt.clickCount == 2 && TryIndexAt(slot.Slot, out ushort index))
                    UnequipRequested?.Invoke(index);
            });
        }

        bool TryIndexAt(EquipSlot slot, out ushort index)
        {
            index = _model != null ? _model.IndexAt(slot) : (ushort)0;
            return index != 0;
        }

        // O índice pode ter sido esvaziado ou reocupado durante o arrasto: aí o gesto não vale para o item novo.
        bool Fits(object payload, EquipSlot slot) =>
            _model != null && payload is ItemDragPayload drag && _inventory.TryGet(drag.Index, out var item) &&
            item.ItemId == drag.ItemId && _model.Accepts(in item, slot);

        void Highlight(object drag)
        {
            _shownDrag = drag;
            _shownDragVersion = _model.Version;
            for (int i = 0; i < EquipSlots.Count; i++) _slots[i].EnableInClassList(TargetClass, Fits(drag, (EquipSlot)i));
        }

        // Um LogWarning por peça ausente, uma vez por janela (ela nasce uma vez).
        static void WarnMissing(EquipmentSkin skin)
        {
            bool has = skin != null;
            Warn(has ? skin.Background : null, "equipwin_bg2");
            Warn(has ? skin.SpecialBackground : null, "equipwin_special");
        }

        static void Warn(Sprite piece, string source)
        {
            if (piece == null) Debug.LogWarning($"[EquipmentSkin] Imagem ausente: {source}. Usando o estilo simples.");
        }

        static bool IsShown(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        // ---- montagem e eventos da janela ----

        VisualElement TabHeaderArea(VisualElement body, string elementName, int tab)
        {
            VisualElement header = body.Q(elementName);
            header.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.button != 0 || _model == null) return;
                _model.SelectTab(tab);
                Refresh();
            });
            return header;
        }

        void OnMinimize()
        {
            if (_model == null) return;
            _model.ToggleCollapsed();
            Refresh();
        }

        void OnShowEquip(ChangeEvent<bool> evt)
        {
            ShowEquipChanged?.Invoke(evt.newValue);
            // A caixa mostra o que o jogo guarda: pedido que não saiu não a deixa mudada (FR-7).
            if (_attributes != null) _showEquip.SetValueWithoutNotify(_attributes.ShowEquip);
        }

        /// <summary>Um slot como destino do arrasto do inventário.</summary>
        sealed class SlotTarget : IUiDropTarget
        {
            readonly EquipmentView _view;
            readonly EquipSlot _slot;

            public SlotTarget(EquipmentView view, EquipSlot slot)
            {
                _view = view;
                _slot = slot;
            }

            public bool Accepts(object payload) => _view.Fits(payload, _slot);

            public void Drop(object payload) => _view.EquipRequested?.Invoke(((ItemDragPayload)payload).Index, _slot);
        }
    }
}
