using System;

namespace Uninarok.World
{
    /// <summary>
    /// O estado da janela de inventário, sem cena (SPEC-0026 FR-2 a FR-5, FR-7, FR-12, FR-14; PLAN-0026 4.4).
    /// Stub da T4.1: o comportamento é da T4.4.
    /// </summary>
    public sealed class InventoryWindowModel
    {
        public const int MinColumns = 6, MaxColumns = 9, MinRows = 3, MaxRows = 8;

        public InventoryWindowModel(IInventoryPrefs prefs) => throw new NotImplementedException("T4.4");

        public InventoryTab Tab => throw new NotImplementedException("T4.4");
        public void SelectTab(InventoryTab tab) => throw new NotImplementedException("T4.4");
        public int Columns => throw new NotImplementedException("T4.4");
        public int Rows => throw new NotImplementedException("T4.4");
        public void Resize(int columns, int rows) => throw new NotImplementedException("T4.4");
        public bool Collapsed => throw new NotImplementedException("T4.4");
        public void ToggleCollapsed() => throw new NotImplementedException("T4.4");
        public bool DropLocked => throw new NotImplementedException("T4.4");
        public void ToggleDropLock() => throw new NotImplementedException("T4.4");

        /// <summary>Itens da aba atual.</summary>
        public int Count => throw new NotImplementedException("T4.4");

        /// <summary>O índice do servidor na posição dada da aba atual, em ordem de índice.</summary>
        public ushort IndexAt(int position) => throw new NotImplementedException("T4.4");

        public bool IsNew(ushort index) => throw new NotImplementedException("T4.4");
        public void MarkNew(ushort index) => throw new NotImplementedException("T4.4");
        public void ClearNew() => throw new NotImplementedException("T4.4");
        public int Version => throw new NotImplementedException("T4.4");

        /// <summary>Atualiza a partir do inventário; sem mudança, só compara inteiros.</summary>
        public bool Sync(OwnInventory inventory) => throw new NotImplementedException("T4.4");
    }
}
