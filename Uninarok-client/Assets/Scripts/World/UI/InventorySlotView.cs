using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Um slot da grade do inventário (SPEC-0026 FR-5, FR-7; PLAN-0026 4.6): destaque de novo, ícone e quantidade. Os elementos
    /// nascem uma vez; <see cref="Bind"/> só escreve o que mudou.
    /// </summary>
    public sealed class InventorySlotView : VisualElement
    {
        readonly VisualElement _highlight;
        readonly VisualElement _icon;
        readonly Label _amount;
        Sprite _shownSprite;
        int _shownAmount;

        internal InventorySlotView(InventorySkin skin)
        {
            AddToClassList("inventory-slot");
            Sprite background = skin != null ? skin.Slot : null;
            if (background != null) style.backgroundImage = new StyleBackground(background);
            else AddToClassList("inventory-slot--plain");

            _highlight = Part("inventory-slot__new", new VisualElement());
            Sprite highlight = skin != null ? skin.NewItem : null;
            if (highlight != null) _highlight.style.backgroundImage = new StyleBackground(highlight);
            else _highlight.AddToClassList("inventory-slot__new--plain");

            _icon = Part("inventory-slot__icon", new VisualElement());
            _amount = Part("inventory-slot__amount", new Label());
            SetDisplay(_highlight, false);
            SetDisplay(_icon, false);
        }

        /// <summary>O índice do servidor do item mostrado; 0: slot vazio.</summary>
        internal ushort Index { get; set; }
        /// <summary>O payload do arrasto deste slot, reaproveitado (PLAN-0026 4.6).</summary>
        internal ItemDragPayload Payload { get; } = new ItemDragPayload();

        internal VisualElement Icon => _icon;
        internal VisualElement Highlight => _highlight;
        internal Label AmountLabel => _amount;

        /// <summary><paramref name="amount"/> 0: sem número (slot vazio ou equipamento).</summary>
        internal void Bind(Sprite icon, int amount, bool isNew)
        {
            if (!ReferenceEquals(icon, _shownSprite))
            {
                _shownSprite = icon;
                _icon.style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground();
            }
            SetDisplay(_icon, icon != null);
            SetDisplay(_highlight, isNew);

            if (amount == _shownAmount) return;
            _shownAmount = amount;
            _amount.text = amount > 0 ? SkillWindowView.Number(amount) : string.Empty;
        }

        T Part<T>(string cls, T element) where T : VisualElement
        {
            element.AddToClassList(cls);
            element.pickingMode = PickingMode.Ignore;
            Add(element);
            return element;
        }

        static void SetDisplay(VisualElement element, bool on)
        {
            DisplayStyle want = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != want) element.style.display = want;
        }
    }
}
