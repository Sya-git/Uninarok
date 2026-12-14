using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A barra de atalhos na tela (SPEC-0020 FR-2, FR-3, FR-8 a FR-12; PLAN-0020 4.6, D4, D7, D11): o bloco das 4 barras e o bloco
    /// extra, na <see cref="UiRoot.HudLayer"/> (fora do <see cref="UiWindowManager"/>: o Esc não os fecha), cada um movido em
    /// separado. Só desenha o <see cref="HotbarModel"/> e repassa os eventos a ele. Peça nula: o estilo de Hotbar.uss, com as setas
    /// e a versão em texto. Os elementos nascem uma vez; <see cref="Refresh"/> só roda quando algo muda. Thread principal.
    /// </summary>
    public sealed class HotbarView
    {
        public const string BarsId = "hotbar", ExtrasId = "hotbar.extra";   // posições na IWindowPositionStore

        const float BarsWidth = 290f;   // o mesmo de Hotbar.uss
        const float FirstSlotX = 15f, SlotY = 4f, SlotStepX = 29f;
        const float BarStepY = 34f, LastBarHeight = 43f;
        const float FirstExtraX = 4f, SecondExtraX = 33f;

        readonly IWindowPositionStore _positions;
        readonly HotbarSkin _skin;
        readonly SkillIconCache _icons;
        readonly Func<int, string> _names;
        readonly VisualElement[] _frames = new VisualElement[OwnHotkeys.Bars];
        readonly HotbarSlotView[] _slots = new HotbarSlotView[OwnHotkeys.PerTab];
        readonly HotbarButton _version, _close, _fewer, _more;
        readonly Label _versionOne, _versionTwo;   // só sem as imagens
        readonly HotbarTooltip _tooltip;

        UiDragMover _barsMover, _extrasMover;
        HotbarModel _model;
        ItemIconCache _itemIcons;
        ItemDatabase _items;
        bool _inGame = true;
        int _shownVersion = -1, _shownIconVersion = -1, _shownItemIconVersion = -1;
        int _shownRows, _shownTab = -1;

        public HotbarView(UiRoot root, HotbarSkin hotbarSkin, StyleSheet style, SkillIconCache icons, Func<int, string> names,
            ItemIconCache itemIcons = null, ItemDatabase items = null)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            _names = names ?? throw new ArgumentNullException(nameof(names));
            _positions = root.Positions;
            _skin = hotbarSkin;
            _icons = icons;
            _itemIcons = itemIcons;
            _items = items;
            WarnMissing(hotbarSkin);

            Bars = Block("hotbar", "hotbar", style);
            Extras = Block("hotbar-extra", "hotbar-extra", style);

            for (int b = 0; b < _frames.Length; b++) _frames[b] = Frame(b);
            for (int i = 0; i < OwnHotkeys.PerTab; i++)
            {
                var slot = new HotbarSlotView(i, OnSlotClicked, OnSlotRightPressed, OnSlotEntered, OnSlotLeft);
                bool extra = i >= OwnHotkeys.FirstExtra;
                slot.style.left = extra ? (i == OwnHotkeys.FirstExtra ? FirstExtraX : SecondExtraX)
                    : FirstSlotX + i % OwnHotkeys.SlotsPerBar * SlotStepX;
                slot.style.top = SlotY;
                (extra ? Extras : _frames[i / OwnHotkeys.SlotsPerBar]).Add(slot);
                _slots[i] = slot;
                // FR-4: o slot é destino e origem do arrasto de ícone.
                var drag = new SlotDrag(this, i);
                slot.userData = drag;
                root.Drag.MakeDraggable(slot, drag.Begin, drag.DroppedOutside);
            }
            Sprite extraFrame = _skin != null ? _skin.ExtraFrame : null;
            if (extraFrame != null) Extras.style.backgroundImage = new StyleBackground(extraFrame);
            else Extras.AddToClassList("hotbar-extra--plain");

            // FR-8: um botão vertical com "1" em cima e "2" embaixo, a versão atual destacada.
            _version = new HotbarButton("hotbar-version", OnVersion);
            if (_skin == null || _skin.TabOne == null || _skin.TabTwo == null)
            {
                _version.AddToClassList("hotbar-version--plain");
                _versionOne = VersionText("1");
                _versionTwo = VersionText("2");
            }
            Bars.Add(_version);

            UiSkin baseSkin = root.Skin;
            _close = new HotbarButton("hotbar-close", OnClose);
            _close.SetImages("x", baseSkin != null ? baseSkin.CloseNormal : null, baseSkin != null ? baseSkin.CloseHover : null,
                null, null);
            Bars.Add(_close);

            // FR-9: as setas na aba da última barra (o bloco termina nela, por isso ficam presas embaixo).
            var arrows = new VisualElement { name = "hotbar-arrows", pickingMode = PickingMode.Ignore };
            arrows.AddToClassList("hotbar-arrows");
            _fewer = new HotbarButton("hotbar-fewer", OnFewer);
            _fewer.SetImages("▲", _skin != null ? _skin.FewerNormal : null, _skin != null ? _skin.FewerOver : null,
                _skin != null ? _skin.FewerPressed : null, null);
            _more = new HotbarButton("hotbar-more", OnMore);
            _more.SetImages("▼", _skin != null ? _skin.MoreNormal : null, _skin != null ? _skin.MoreOver : null,
                _skin != null ? _skin.MorePressed : null, _skin != null ? _skin.MoreDisabled : null);
            arrows.Add(_fewer);
            arrows.Add(_more);
            Bars.Add(arrows);

            root.HudLayer.Add(Bars);
            root.HudLayer.Add(Extras);
            _tooltip = new HotbarTooltip(root.Overlay);
            if (style != null) _tooltip.Label.styleSheets.Add(style);

            Place(Vector2.zero, Vector2.zero);
            ApplyVisibility();
        }

        /// <summary>O bloco das 4 barras.</summary>
        public VisualElement Bars { get; }

        /// <summary>O bloco dos slots extras.</summary>
        public VisualElement Extras { get; }

        /// <summary>Botão direito num slot com skill: o id da skill (FR-13).</summary>
        public event Action<int> DescriptionRequested;

        /// <summary>Botão direito num slot com item: o id dele (SPEC-0026 FR-18).</summary>
        public event Action<uint> ItemDescriptionRequested;

        // Quem dispara é o botão direito dos slots (PLAN-0020 4.5).
        internal void RequestDescription(int skillId) => DescriptionRequested?.Invoke(skillId);

        // O inventário da sessão (quem põe é o HotbarBinder): diz se o item é identificado e se o arrastado ainda está no índice.
        internal OwnInventory Inventory { get; set; }

        /// <summary>Os dados de item chegam depois de a vista nascer: antes deles os slots de item ficam sem ícone.</summary>
        internal void SetData(ItemDatabase items, ItemIconCache itemIcons)
        {
            _items = items;
            _itemIcons = itemIcons;
            _shownVersion = -1;
            Refresh();
        }

        /// <summary>
        /// Onde cada bloco começa quando não há posição lembrada, em unidades do painel (FR-2, FR-11; quem calcula é o
        /// HotbarBinder). A posição lembrada vale mais.
        /// </summary>
        internal void Place(Vector2 bars, Vector2 extras)
        {
            _barsMover = Mover(Bars, _barsMover, BarsId, bars);
            _extrasMover = Mover(Extras, _extrasMover, ExtrasId, extras);
        }

        /// <summary>Fora do jogo os dois blocos ficam escondidos (FR-2).</summary>
        internal void SetInGame(bool inGame)
        {
            if (_inGame == inGame) return;
            _inGame = inGame;
            ApplyVisibility();
        }

        /// <summary>O tamanho do bloco das barras, também com ele escondido (sem layout), para a posição inicial.</summary>
        internal Vector2 BarsSize => new Vector2(BarsWidth, HeightFor(_model != null ? _model.Rows : 1));

        static float HeightFor(int rows) => BarStepY * (rows - 1) + LastBarHeight;

        // ---- para os testes ----

        internal HotbarSlotView SlotAt(int index) => _slots[index];
        internal VisualElement FrameAt(int bar) => _frames[bar];
        internal VisualElement VersionButton => _version;
        internal VisualElement CloseButton => _close;
        internal VisualElement FewerButton => _fewer;
        internal VisualElement MoreButton => _more;
        internal Label Tooltip => _tooltip.Label;

        // ---- desenho ----

        public void Bind(HotbarModel model)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _shownVersion = -1;
            Refresh();
        }

        /// <summary>Redesenha se a versão do modelo ou a dos ícones mudou (senão, nada).</summary>
        public void Refresh()
        {
            if (_model == null) return;
            int iconVersion = _icons != null ? _icons.Version : 0;
            int itemIconVersion = _itemIcons != null ? _itemIcons.Version : 0;
            if (_model.Version == _shownVersion && iconVersion == _shownIconVersion && itemIconVersion == _shownItemIconVersion)
                return;
            _shownVersion = _model.Version;
            _shownIconVersion = iconVersion;
            _shownItemIconVersion = itemIconVersion;

            ApplyVisibility();
            ApplyRows(_model.Rows);
            ApplyTab(_model.Tab);
            _fewer.style.display = _model.CanFewer ? DisplayStyle.Flex : DisplayStyle.None;
            _more.SetAvailable(_model.CanMore);

            for (int i = 0; i < _slots.Length; i++)
            {
                ref readonly HotbarSlot slot = ref _model.Slot(i);
                _slots[i].Bind(in slot, IconOf(in slot));
            }
        }

        // O ícone da skill ou do item do slot; nulo: vazio ou ainda não carregado.
        Sprite IconOf(in HotbarSlot slot)
        {
            Sprite icon = null;
            if (slot.SkillId != 0) _icons?.TryGet(slot.SkillId, out icon);
            else if (slot.ItemId != 0) _itemIcons?.TryGet(slot.ItemId, Identified(slot.ItemId), out icon);
            return icon;
        }

        // PLAN-0026 4.8: vale a instância de menor índice; sem nenhuma, identificado.
        bool Identified(uint itemId)
        {
            if (Inventory == null) return true;
            for (int index = OwnInventory.FirstIndex; index < OwnInventory.FirstIndex + OwnInventory.Capacity; index++)
                if (Inventory.TryGet((ushort)index, out var item) && item.ItemId == itemId) return item.Identified;
            return true;
        }

        void ApplyVisibility()
        {
            bool shown = _inGame && _model != null && _model.Shown;
            StyleEnum<DisplayStyle> display = shown ? new StyleEnum<DisplayStyle>(StyleKeyword.Null)
                : new StyleEnum<DisplayStyle>(DisplayStyle.None);
            Bars.style.display = display;
            Extras.style.display = display;
            if (!shown) _tooltip.Hide();
        }

        // Só a última barra visível tem a moldura com a aba; a altura do bloco segue (o UiDragMover refaz o clamp).
        void ApplyRows(int rows)
        {
            if (rows == _shownRows) return;
            _shownRows = rows;

            for (int b = 0; b < _frames.Length; b++)
            {
                VisualElement frame = _frames[b];
                bool last = b == rows - 1;
                frame.style.display = b < rows ? DisplayStyle.Flex : DisplayStyle.None;
                frame.EnableInClassList("hotbar-bar--last", last);
                Sprite sprite = _skin != null ? (last ? _skin.LastBarFrame : _skin.BarFrame) : null;
                frame.EnableInClassList("hotbar-bar--plain", sprite == null);
                frame.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground();
            }
            Bars.style.height = HeightFor(rows);
        }

        void ApplyTab(int tab)
        {
            if (tab == _shownTab) return;
            _shownTab = tab;

            if (_versionOne != null)
            {
                _versionOne.EnableInClassList("hotbar-version__text--current", tab == 0);
                _versionTwo.EnableInClassList("hotbar-version__text--current", tab == 1);
                return;
            }
            _version.style.backgroundImage = new StyleBackground(tab == 0 ? _skin.TabOne : _skin.TabTwo);
        }

        // ---- montagem ----

        static VisualElement Block(string blockName, string cls, StyleSheet style)
        {
            var block = new VisualElement { name = blockName };
            block.AddToClassList(cls);
            block.AddToClassList("ui-blocks-world");
            if (style != null) block.styleSheets.Add(style);
            return block;
        }

        // A moldura não pega o ponteiro: o fundo dela é o próprio bloco, que é a área de arrasto (FR-2).
        VisualElement Frame(int bar)
        {
            var frame = new VisualElement { name = "hotbar-bar-" + bar, pickingMode = PickingMode.Ignore };
            frame.AddToClassList("hotbar-bar");
            frame.style.top = BarStepY * bar;
            Bars.Add(frame);
            return frame;
        }

        Label VersionText(string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("hotbar-version__text");
            _version.Add(label);
            return label;
        }

        UiDragMover Mover(VisualElement block, UiDragMover old, string id, Vector2 defaultPosition)
        {
            if (old != null) block.RemoveManipulator(old);
            var mover = new UiDragMover(block, id, _positions, defaultPosition);
            block.AddManipulator(mover);
            return mover;
        }

        // A mesma regra da base (PLAN-0018 4.5): um LogWarning por peça ausente, uma vez. Sem skin, todas estão ausentes.
        static void WarnMissing(HotbarSkin skin)
        {
            bool has = skin != null;
            Warn(has ? skin.BarFrame : null, "shortcut_frame_item_2");
            Warn(has ? skin.LastBarFrame : null, "shortcut_frame_item");
            Warn(has ? skin.ExtraFrame : null, "quickslot");
            Warn(has ? skin.TabOne : null, "shortcut_1_bts");
            Warn(has ? skin.TabTwo : null, "shortcut_2_bts");
            Warn(has ? skin.FewerNormal : null, "btn_minus_normal");
            Warn(has ? skin.FewerOver : null, "btn_minus_over");
            Warn(has ? skin.FewerPressed : null, "btn_minus_press");
            Warn(has ? skin.MoreNormal : null, "btn_plus_normal");
            Warn(has ? skin.MoreOver : null, "btn_plus_over");
            Warn(has ? skin.MorePressed : null, "btn_plus_press");
            Warn(has ? skin.MoreDisabled : null, "btn_plus_disable");
        }

        static void Warn(Sprite piece, string source)
        {
            if (piece == null) Debug.LogWarning($"[HotbarSkin] Imagem ausente: {source}. Usando o estilo simples.");
        }

        // ---- eventos ----

        // FR-1: o clique usa a skill, como a tecla.
        void OnSlotClicked(int index) => _model?.Use(index);

        // FR-13: não esvazia o slot.
        void OnSlotRightPressed(int index)
        {
            if (_model == null) return;
            ref readonly HotbarSlot slot = ref _model.Slot(index);
            if (slot.SkillId != 0) RequestDescription(slot.SkillId);
            else if (slot.ItemId != 0) ItemDescriptionRequested?.Invoke(slot.ItemId);
        }

        void OnSlotEntered(int index, Vector2 position)
        {
            if (_model == null) return;
            ref readonly HotbarSlot slot = ref _model.Slot(index);
            string name = slot.SkillId != 0 ? _names(slot.SkillId)
                : slot.ItemId != 0 ? _items?.Name(slot.ItemId, Identified(slot.ItemId)) : null;
            _tooltip.Show(index, in slot, name, position);
        }

        void OnSlotLeft() => _tooltip.Hide();

        void OnVersion()
        {
            if (_model == null) return;
            _model.SelectTab(1 - _model.Tab);
            Refresh();
        }

        void OnClose()
        {
            _model?.Close();
            Refresh();
        }

        void OnFewer()
        {
            _model?.Fewer();
            Refresh();
        }

        void OnMore()
        {
            _model?.More();
            Refresh();
        }

        /// <summary>
        /// O arrasto de um slot (FR-4, FR-6; PLAN-0020 4.5): destino de uma skill da janela, de um item do inventário
        /// (SPEC-0026 FR-18) ou de outro slot, e origem quando tem skill ou item. O que muda é o modelo; a vista se refaz no Sync
        /// seguinte.
        /// </summary>
        sealed class SlotDrag : IUiDropTarget
        {
            readonly HotbarView _view;
            readonly HotbarSlotPayload _payload;

            public SlotDrag(HotbarView view, int index)
            {
                _view = view;
                _payload = new HotbarSlotPayload { Index = index };
            }

            public (Sprite icon, object payload) Begin()
            {
                HotbarModel model = _view._model;
                if (model == null) return default;
                ref readonly HotbarSlot slot = ref model.Slot(_payload.Index);
                if (slot.SkillId == 0 && slot.ItemId == 0) return default;   // vazio

                _view._tooltip.Hide();
                return (_view.IconOf(in slot), _payload);
            }

            // Solto fora de toda a interface; sobre outra janela não chega aqui.
            public void DroppedOutside(object payload) => _view._model?.Clear(_payload.Index);

            public bool Accepts(object payload)
            {
                HotbarModel model = _view._model;
                if (model == null) return false;
                if (payload is SkillDragPayload skill) return model.Accepts(skill.SkillId);
                if (payload is ItemDragPayload item) return StillThere(item) && model.AcceptsItem(item.Index);
                return payload is HotbarSlotPayload other && other.Index != _payload.Index;
            }

            public void Drop(object payload)
            {
                if (payload is SkillDragPayload skill) _view._model.Assign(_payload.Index, skill.SkillId, skill.Level);
                else if (payload is ItemDragPayload item) _view._model.AssignItem(_payload.Index, item.Index);
                else if (payload is HotbarSlotPayload other) _view._model.Swap(other.Index, _payload.Index);
            }

            // O índice pode ter mudado de item durante o arrasto.
            bool StillThere(ItemDragPayload drag) =>
                _view.Inventory == null || _view.Inventory.TryGet(drag.Index, out var item) && item.ItemId == drag.ItemId;
        }

        /// <summary>Botão de imagem por estado; sem a imagem normal, um quadro com o texto. As outras caem na anterior.</summary>
        sealed class HotbarButton : VisualElement
        {
            Sprite _normal, _over, _pressed, _disabled;
            bool _hover, _down;

            public HotbarButton(string cls, Action clicked)
            {
                name = cls;
                AddToClassList("hotbar-button");
                AddToClassList(cls);

                RegisterCallback<PointerEnterEvent>(_ => { _hover = true; Paint(); });
                RegisterCallback<PointerLeaveEvent>(_ => { _hover = false; _down = false; Paint(); });
                RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { _down = true; Paint(); } });
                RegisterCallback<PointerUpEvent>(_ => { _down = false; Paint(); });
                RegisterCallback<ClickEvent>(e => { if (e.button == 0 && enabledSelf) clicked(); });
            }

            public void SetImages(string fallback, Sprite normal, Sprite over, Sprite pressed, Sprite disabled)
            {
                if (normal == null)
                {
                    AddToClassList("hotbar-button--plain");
                    var label = new Label(fallback) { pickingMode = PickingMode.Ignore };
                    label.AddToClassList("hotbar-button__text");
                    Add(label);
                    return;
                }
                _normal = normal;
                _over = over != null ? over : normal;
                _pressed = pressed != null ? pressed : _over;
                _disabled = disabled != null ? disabled : normal;
                Paint();
            }

            public void SetAvailable(bool available)
            {
                if (enabledSelf == available) return;
                SetEnabled(available);
                _hover = false;
                _down = false;
                Paint();
            }

            void Paint()
            {
                if (_normal == null) return;
                style.backgroundImage = new StyleBackground(!enabledSelf ? _disabled : _down ? _pressed : _hover ? _over : _normal);
            }
        }
    }
}
