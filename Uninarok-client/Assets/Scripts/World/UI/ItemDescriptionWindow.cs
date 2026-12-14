using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Networking.Data;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela de descrição de um item (SPEC-0026 FR-9; PLAN-0026 4.7): ilustração, nome completo, descrição e, em equipamento
    /// identificado, os quatro encaixes. Uma <see cref="UiWindow"/>, criada e registrada na construção (o binder só a constrói na
    /// primeira descrição); não fecha junto com o inventário. Thread principal. Alocar ao abrir é aceito (ação do jogador).
    /// </summary>
    public sealed class ItemDescriptionWindow : IDisposable
    {
        public const string WindowId = "item.description";

        readonly UiWindowManager _windows;
        readonly InventorySkin _skin;
        readonly ItemDatabase _items;
        readonly ItemIconCache _icons;

        readonly UiWindow _window;
        readonly Label _title;
        readonly VisualElement _illustration;
        readonly ScrollView _scroll;
        readonly List<Label> _lines = new List<Label>(16);
        readonly VisualElement _cardRow;
        readonly VisualElement[] _cardSlots = new VisualElement[ItemCards.Count];
        readonly VisualElement[] _cardIcons = new VisualElement[ItemCards.Count];
        readonly uint[] _cardIds = new uint[ItemCards.Count];   // 0: sem carta no encaixe
        readonly HotbarTooltip _tooltip;

        AsyncOperationHandle<Sprite> _load;   // a ilustração mostrada; default: nenhuma
        int _key;
        int _shownIconVersion;

        /// <param name="windows">gerenciador onde a janela é registrada (o do <c>UiRoot</c>)</param>
        /// <param name="position">posição inicial, em pixels de painel</param>
        public ItemDescriptionWindow(UiWindowManager windows, UiSkin skin, InventorySkin inventorySkin, StyleSheet style,
            ItemDatabase items, ItemIconCache icons, Vector2 position)
        {
            _windows = windows ?? throw new ArgumentNullException(nameof(windows));
            _items = items ?? throw new ArgumentNullException(nameof(items));
            _icons = icons;
            _skin = inventorySkin;
            WarnMissing(inventorySkin != null ? inventorySkin.EmptyCardSlot : null, "empty_card_slot");
            WarnMissing(inventorySkin != null ? inventorySkin.DisabledCardSlot : null, "disable_card_slot");

            _window = new UiWindow(WindowId, string.Empty, skin);
            _window.AddToClassList("item-desc");
            if (style != null) _window.styleSheets.Add(style);
            _title = _window.Q<Label>("window-title");

            var body = new VisualElement { name = "item-desc-body" };
            body.AddToClassList("item-desc__body");
            _window.Content.Add(body);

            _illustration = new VisualElement { name = "item-desc-illustration" };
            _illustration.AddToClassList("item-desc__illustration");
            body.Add(_illustration);

            _scroll = new ScrollView(ScrollViewMode.Vertical) { name = "item-desc-scroll" };
            _scroll.AddToClassList("item-desc__scroll");
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            body.Add(_scroll);

            _cardRow = new VisualElement { name = "item-desc-cards" };
            _cardRow.AddToClassList("item-desc__cards");
            _window.Content.Add(_cardRow);

            // O tooltip vive dentro da própria janela, que é quem limita a posição dele.
            _tooltip = new HotbarTooltip(_window);
            for (int i = 0; i < ItemCards.Count; i++) NewCardSlot(i);

            _windows.Add(_window, position);
            _windows.Closed += OnClosed;
        }

        /// <summary>
        /// Mostra o item, ou fecha se a janela está aberta com a mesma <paramref name="key"/>; outra chave troca o conteúdo.
        /// </summary>
        /// <param name="key">quem pediu: o índice no inventário, ou <c>-itemId</c> vindo da barra</param>
        /// <param name="equipment">arma ou armadura: identificado, mostra os encaixes</param>
        public void Toggle(int key, uint itemId, bool identified, int refine, in ItemCards cards, bool equipment)
        {
            if (_window.IsOpen && key == _key)
            {
                _windows.Close(_window);
                return;
            }

            _key = key;
            _title.text = _items.FullName(itemId, identified, refine);
            ShowIllustration(_items.Illustration(itemId, identified));
            ShowLines(_items.Description(itemId, identified));
            ShowCards(itemId, in cards, equipment && identified);
            _windows.Open(_window);
        }

        /// <summary>Redesenha os ícones das cartas que chegaram depois; sem mudança, só compara um inteiro.</summary>
        internal void RefreshIcons()
        {
            if (!_window.IsOpen || _icons == null || _icons.Version == _shownIconVersion) return;
            BindCardIcons();
        }

        public void Dispose()
        {
            _windows.Closed -= OnClosed;
            ReleaseIllustration();
        }

        // ---- para os testes ----

        internal UiWindow Window => _window;
        internal string TitleText => _title.text;
        internal VisualElement Illustration => _illustration;
        internal VisualElement CardRow => _cardRow;
        internal VisualElement CardSlot(int index) => _cardSlots[index];
        internal Label Tooltip => _tooltip.Label;
        internal int LineCount
        {
            get
            {
                int n = 0;
                foreach (Label line in _lines)
                    if (line.style.display == DisplayStyle.Flex) n++;
                return n;
            }
        }
        internal string LineText(int index) => _lines[index].text;

        // ---- conteúdo ----

        void ShowLines(IReadOnlyList<string> lines)
        {
            while (_lines.Count < lines.Count)
            {
                var label = new Label { enableRichText = true };
                label.AddToClassList("item-desc__line");
                _lines.Add(label);
                _scroll.contentContainer.Add(label);
            }
            for (int i = 0; i < _lines.Count; i++)
            {
                bool used = i < lines.Count;
                if (used) _lines[i].text = SkillDescriptionWindow.Decode(lines[i]);
                _lines[i].style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
            }
            _scroll.scrollOffset = Vector2.zero;
        }

        // Carta presente, encaixe livre (até SlotCount) ou desabilitado. Item forjado, criado ou de pet não tem cartas; um valor que
        // não é item conhecido (o ovo de pet não traz o marcador) também não vira carta.
        void ShowCards(uint itemId, in ItemCards cards, bool show)
        {
            _tooltip.Hide();
            _cardRow.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            int slots = show ? _items.SlotCount(itemId) : 0;
            for (int i = 0; i < ItemCards.Count; i++)
            {
                uint card = show && !cards.Special ? cards[i] : 0;
                if (card != 0 && !IsKnown(card)) card = 0;
                _cardIds[i] = card;

                VisualElement slot = _cardSlots[i];
                bool free = card == 0 && i < slots;
                bool disabled = card == 0 && !free;
                slot.EnableInClassList("item-desc__card--filled", card != 0);
                slot.EnableInClassList("item-desc__card--free", free);
                slot.EnableInClassList("item-desc__card--disabled", disabled);
                Sprite background = _skin == null ? null : disabled ? _skin.DisabledCardSlot : _skin.EmptyCardSlot;
                slot.style.backgroundImage = background != null ? new StyleBackground(background) : new StyleBackground();
                slot.EnableInClassList("item-desc__card--plain", background == null);
            }
            BindCardIcons();
        }

        // O ItemDatabase devolve "#id" para o que não está na tabela.
        bool IsKnown(uint itemId) => _items.Name(itemId, true) != "#" + itemId;

        void BindCardIcons()
        {
            _shownIconVersion = _icons != null ? _icons.Version : 0;
            for (int i = 0; i < ItemCards.Count; i++)
            {
                Sprite icon = null;
                if (_cardIds[i] != 0) _icons?.TryGet(_cardIds[i], true, out icon);
                _cardIcons[i].style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground();
            }
        }

        void NewCardSlot(int index)
        {
            var slot = new VisualElement { name = "item-desc-card-" + index };
            slot.AddToClassList("item-desc__card");
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("item-desc__card-icon");
            slot.Add(icon);
            slot.RegisterCallback<PointerEnterEvent>(evt => HoverCard(index, evt.position));
            slot.RegisterCallback<PointerMoveEvent>(evt => HoverCard(index, evt.position));
            slot.RegisterCallback<PointerLeaveEvent>(_ => _tooltip.Hide());
            _cardSlots[index] = slot;
            _cardIcons[index] = icon;
            _cardRow.Add(slot);
        }

        void HoverCard(int index, Vector2 panelPosition) =>
            _tooltip.Show(_cardIds[index] != 0 ? _items.Name(_cardIds[index], true) : null, panelPosition);

        // ---- ilustração: carregada ao mostrar, solta ao trocar ou fechar ----

        void ShowIllustration(AssetReferenceSprite reference)
        {
            ReleaseIllustration();
            _illustration.style.display = reference != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (reference == null) return;

            // Pela chave, com handle próprio: AssetReference.LoadAssetAsync só aceita uma carga por instância.
            object key = reference.RuntimeKey;
            _load = Addressables.LoadAssetAsync<Sprite>(key);
            _load.Completed += done =>
            {
                if (!done.Equals(_load)) return;   // já trocada
                if (done.Status == AsyncOperationStatus.Succeeded && done.Result != null)
                    _illustration.style.backgroundImage = new StyleBackground(done.Result);
                else Debug.LogWarning($"[ItemDescription] ilustração {key} não carregou: " + done.OperationException?.Message);
            };
        }

        void ReleaseIllustration()
        {
            _illustration.style.backgroundImage = new StyleBackground();
            if (!_load.IsValid()) return;
            AsyncOperationHandle<Sprite> load = _load;
            _load = default;
            Addressables.Release(load);
        }

        void OnClosed(UiWindow closed)
        {
            if (!ReferenceEquals(closed, _window)) return;
            _tooltip.Hide();
            ReleaseIllustration();
        }

        static void WarnMissing(Sprite piece, string source)
        {
            if (piece == null) Debug.LogWarning($"[InventorySkin] Imagem ausente: {source}. Usando o estilo simples.");
        }
    }
}
