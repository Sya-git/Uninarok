using UnityEngine.UIElements;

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

        [UxmlAttribute("equip-slot")]
        public EquipSlot Slot { get; private set; }

        // ---- para os testes ----

        internal VisualElement Icon => _icon ??= this.Q("slot-icon");
        internal Label NameLabel => _name ??= this.Q<Label>("slot-name");
    }
}
