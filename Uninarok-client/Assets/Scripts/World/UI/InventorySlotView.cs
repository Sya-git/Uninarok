using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Um slot da grade do inventário (SPEC-0026 FR-5, FR-7; PLAN-0026 4.6): destaque de novo, ícone e quantidade. Os elementos
    /// nascem uma vez, de InventorySlot.uxml; <see cref="Bind"/> só escreve o que mudou.
    /// </summary>
    [UxmlElement]
    public sealed partial class InventorySlotView : VisualElement
    {
        VisualElement _highlight;
        VisualElement _icon;
        Label _amount;
        Sprite _shownSprite;
        int _shownAmount;

        /// <summary>Liga os elementos do template e põe as peças da skin; uma vez, logo depois de clonar.</summary>
        internal void Init(InventorySkin skin)
        {
            _highlight = this.Q("slot-new");
            _icon = this.Q("slot-icon");
            _amount = this.Q<Label>("slot-amount");

            Sprite background = skin != null ? skin.Slot : null;
            if (background != null)
            {
                RemoveFromClassList("inventory-slot--plain");
                style.backgroundImage = new StyleBackground(background);
            }

            Sprite highlight = skin != null ? skin.NewItem : null;
            if (highlight != null)
            {
                _highlight.RemoveFromClassList("inventory-slot__new--plain");
                _highlight.style.backgroundImage = new StyleBackground(highlight);
            }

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

        static void SetDisplay(VisualElement element, bool on)
        {
            DisplayStyle want = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != want) element.style.display = want;
        }
    }
}
