using System;

namespace Uninarok.World
{
    /// <summary>
    /// O estado da janela Equipamentos, sem cena (SPEC-0027 FR-2 a FR-4, FR-6, FR-11; PLAN-0027 4.4).
    /// Esqueleto da T3.1: a implementação entra na T3.2.
    /// </summary>
    public sealed class EquipmentWindowModel
    {
        public EquipmentWindowModel(IEquipmentPrefs prefs) => throw new NotImplementedException();

        /// <summary>0: <c>Equip</c>; 1: <c>Especial</c>.</summary>
        public int Tab => throw new NotImplementedException();

        public void SelectTab(int tab) => throw new NotImplementedException();

        public bool Collapsed => throw new NotImplementedException();

        public void ToggleCollapsed() => throw new NotImplementedException();

        public int Version => throw new NotImplementedException();

        /// <summary>O índice do item vestido no slot; 0: vazio.</summary>
        public ushort IndexAt(EquipSlot slot) => throw new NotImplementedException();

        /// <summary>Atualiza a partir do inventário; sem mudança, só compara inteiros.</summary>
        public bool Sync(OwnInventory inventory) => throw new NotImplementedException();

        /// <summary>Verdadeiro: a <c>Location</c> do item cobre o slot e ele não está vestido.</summary>
        public bool Accepts(in InventoryItem item, EquipSlot slot) => throw new NotImplementedException();
    }
}
