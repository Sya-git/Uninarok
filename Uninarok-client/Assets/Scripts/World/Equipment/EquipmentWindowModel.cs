using System;
using UnityEngine;

namespace Uninarok.World
{
    /// <summary>
    /// O estado da janela Equipamentos, sem cena (SPEC-0027 FR-2 a FR-4, FR-6, FR-11; PLAN-0027 4.4). Sem alocação depois de
    /// criado. Thread principal.
    /// </summary>
    public sealed class EquipmentWindowModel
    {
        const int EquipTab = 0, SpecialTab = 1;

        readonly IEquipmentPrefs _prefs;
        readonly ushort[] _indices = new ushort[EquipSlots.Count];
        int _inventoryVersion = -1; // nenhuma versão lida ainda

        public EquipmentWindowModel(IEquipmentPrefs prefs)
        {
            _prefs = prefs ?? throw new ArgumentNullException(nameof(prefs));
            int tab = prefs.Tab;
            if (IsTab(tab)) Tab = tab;
            else Debug.LogWarning($"[Equipment] aba lembrada inválida ({tab}); usando o padrão");
            Collapsed = prefs.Collapsed;
        }

        /// <summary>0: <c>Equip</c>; 1: <c>Especial</c>.</summary>
        public int Tab { get; private set; }

        /// <summary>Aba fora da faixa volta ao padrão.</summary>
        public void SelectTab(int tab)
        {
            if (!IsTab(tab)) tab = EquipTab;
            if (tab == Tab) return;
            Tab = tab;
            _prefs.Tab = tab;
            Version++;
        }

        public bool Collapsed { get; private set; }

        public void ToggleCollapsed()
        {
            Collapsed = !Collapsed;
            _prefs.Collapsed = Collapsed;
            Version++;
        }

        /// <summary>Muda com a aba, o minimizado e cada versão nova do inventário.</summary>
        public int Version { get; private set; }

        /// <summary>O índice do item vestido no slot; 0: vazio.</summary>
        public ushort IndexAt(EquipSlot slot) => _indices[(int)slot];

        /// <summary>Atualiza a partir do inventário; sem mudança, só compara inteiros. Verdadeiro: releu o inventário.</summary>
        public bool Sync(OwnInventory inventory)
        {
            if (inventory.Version == _inventoryVersion) return false;
            _inventoryVersion = inventory.Version;
            Array.Clear(_indices, 0, _indices.Length);
            for (int index = OwnInventory.FirstIndex; index < OwnInventory.FirstIndex + OwnInventory.Capacity; index++)
            {
                if (!inventory.TryGet((ushort)index, out var item) || item.WornAt == 0) continue;
                // Vários bits em WornAt: o item aparece em todos os slots (FR-4).
                for (int slot = 0; slot < EquipSlots.Count; slot++)
                    if ((item.WornAt & EquipSlots.Mask((EquipSlot)slot)) != 0) _indices[slot] = item.Index;
            }
            Version++;
            return true;
        }

        /// <summary>Verdadeiro: a <c>Location</c> do item cobre o slot e ele não está vestido.</summary>
        public bool Accepts(in InventoryItem item, EquipSlot slot) =>
            item.WornAt == 0 && (item.Location & EquipSlots.Mask(slot)) != 0;

        static bool IsTab(int tab) => tab == EquipTab || tab == SpecialTab;
    }
}
