using UnityEngine;

namespace Uninarok.World
{
    /// <summary>
    /// O estado da janela de inventário, sem cena (SPEC-0026 FR-2 a FR-5, FR-7, FR-12, FR-14; PLAN-0026 4.4). A lista é a da
    /// aba atual, do inventário visto no último <see cref="Sync"/>. Sem alocação depois de criado. Thread principal.
    /// </summary>
    public sealed class InventoryWindowModel
    {
        public const int MinColumns = 6, MaxColumns = 9, MinRows = 3, MaxRows = 8;
        const InventoryTab DefaultTab = InventoryTab.Item; // D11
        const int DefaultColumns = 7, DefaultRows = 4;

        readonly IInventoryPrefs _prefs;
        readonly ushort[] _indices = new ushort[OwnInventory.Capacity];
        /// <summary>Uma marca de novo por índice do servidor, a partir de <see cref="OwnInventory.FirstIndex"/>.</summary>
        readonly bool[] _new = new bool[OwnInventory.Capacity];

        OwnInventory _inventory;
        int _inventoryVersion;

        public InventoryWindowModel(IInventoryPrefs prefs)
        {
            _prefs = prefs;
            Tab = (InventoryTab)Remembered(prefs.Tab, (int)InventoryTab.Item, (int)InventoryTab.Fav, (int)DefaultTab, "aba");
            Columns = Remembered(prefs.Columns, MinColumns, MaxColumns, DefaultColumns, "colunas");
            Rows = Remembered(prefs.Rows, MinRows, MaxRows, DefaultRows, "linhas");
            Collapsed = prefs.Collapsed;
            DropLocked = prefs.DropLocked;
        }

        public InventoryTab Tab { get; private set; }

        public void SelectTab(InventoryTab tab)
        {
            if (tab == Tab) return;
            Tab = tab;
            _prefs.Tab = (int)tab;
            if (_inventory != null) Rebuild();
            Version++;
        }

        public int Columns { get; private set; }
        public int Rows { get; private set; }

        /// <summary>Prende o pedido nas faixas (FR-3).</summary>
        public void Resize(int columns, int rows)
        {
            columns = Mathf.Clamp(columns, MinColumns, MaxColumns);
            rows = Mathf.Clamp(rows, MinRows, MaxRows);
            if (columns == Columns && rows == Rows) return;
            Columns = columns;
            Rows = rows;
            _prefs.Columns = columns;
            _prefs.Rows = rows;
            Version++;
        }

        public bool Collapsed { get; private set; }

        public void ToggleCollapsed()
        {
            Collapsed = !Collapsed;
            _prefs.Collapsed = Collapsed;
            Version++;
        }

        public bool DropLocked { get; private set; }

        public void ToggleDropLock()
        {
            DropLocked = !DropLocked;
            _prefs.DropLocked = DropLocked;
            Version++;
        }

        /// <summary>Itens da aba atual.</summary>
        public int Count { get; private set; }

        /// <summary>O índice do servidor na posição dada da aba atual, em ordem de índice.</summary>
        public ushort IndexAt(int position) => _indices[position];

        public bool IsNew(ushort index) => InRange(index) && _new[index - OwnInventory.FirstIndex];

        public void MarkNew(ushort index)
        {
            if (!InRange(index) || _new[index - OwnInventory.FirstIndex]) return;
            _new[index - OwnInventory.FirstIndex] = true;
            Version++;
        }

        public void ClearNew()
        {
            bool any = false;
            for (int i = 0; i < _new.Length; i++)
            {
                any |= _new[i];
                _new[i] = false;
            }
            if (any) Version++;
        }

        public int Version { get; private set; }

        /// <summary>Atualiza a partir do inventário; sem mudança, só compara inteiros.</summary>
        public bool Sync(OwnInventory inventory)
        {
            if (ReferenceEquals(inventory, _inventory) && inventory.Version == _inventoryVersion) return false;
            _inventory = inventory;
            _inventoryVersion = inventory.Version;
            Rebuild();
            Version++;
            return true;
        }

        // A lista da aba atual, em ordem de índice (FR-4, FR-5); índice vazio perde a marca de novo (FR-7).
        void Rebuild()
        {
            Count = 0;
            for (int i = 0; i < OwnInventory.Capacity; i++)
            {
                ushort index = (ushort)(OwnInventory.FirstIndex + i);
                if (!_inventory.TryGet(index, out var item)) _new[i] = false;
                else if (item.Listed && item.Tab == Tab) _indices[Count++] = index;
            }
        }

        static bool InRange(ushort index) =>
            index >= OwnInventory.FirstIndex && index < OwnInventory.FirstIndex + OwnInventory.Capacity;

        static int Remembered(int value, int min, int max, int fallback, string name)
        {
            if (value >= min && value <= max) return value;
            Debug.LogWarning($"[Inventory] {name}: valor lembrado {value} fora da faixa; usando {fallback}");
            return fallback;
        }
    }
}
