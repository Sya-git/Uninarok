using System;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>Um slot da janela Equipamentos: ícone, nome e destaque (SPEC-0027 FR-2, FR-6; PLAN-0027 4.6).</summary>
    [UxmlElement]
    public sealed partial class EquipSlotView : VisualElement
    {
        public EquipSlot Slot => throw new NotImplementedException();

        // ---- para os testes ----

        internal VisualElement Icon => throw new NotImplementedException();
        internal Label NameLabel => throw new NotImplementedException();
    }
}
