using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.ClientData;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Um slot da janela Equipamentos: ícone, nome e destaque (SPEC-0027 FR-2, FR-6; PLAN-0027 4.6). Os elementos e o
    /// <see cref="Slot"/> vêm de EquipmentWindow.uxml; o destaque é a classe <c>equip-slot--target</c>.
    /// </summary>
    [UxmlElement]
    public sealed partial class EquipSlotView : VisualElement
    {
        VisualElement _icon;
        Label _name;
        Sprite _shownSprite;
        uint _shownItemId;       // 0: vazio
        bool _shownIdentified;
        int _shownRefine;

        [UxmlAttribute("equip-slot")]
        public EquipSlot Slot { get; private set; }

        /// <summary>Mostra o item; o nome só é remontado quando o item, a identificação ou o refino mudam.</summary>
        internal void Bind(ItemDatabase items, in InventoryItem item, Sprite icon)
        {
            SetIcon(icon);
            if (item.ItemId == _shownItemId && item.Identified == _shownIdentified && item.Refine == _shownRefine) return;
            _shownItemId = item.ItemId;
            _shownIdentified = item.Identified;
            _shownRefine = item.Refine;
            NameLabel.text = items.FullName(item.ItemId, item.Identified, item.Refine);
        }

        /// <summary>Slot vazio: sem ícone e sem nome.</summary>
        internal void Unbind()
        {
            SetIcon(null);
            if (_shownItemId == 0) return;
            _shownItemId = 0;
            NameLabel.text = string.Empty;
        }

        void SetIcon(Sprite icon)
        {
            if (ReferenceEquals(icon, _shownSprite)) return;
            _shownSprite = icon;
            Icon.style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground();
        }

        // ---- para os testes ----

        internal VisualElement Icon => _icon ??= this.Q("slot-icon");
        internal Label NameLabel => _name ??= this.Q<Label>("slot-name");
    }
}
