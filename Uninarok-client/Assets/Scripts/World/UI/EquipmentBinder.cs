using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-1, FR-5, FR-6, FR-10 a FR-12; PLAN-0027 4.6. Liga a janela Equipamentos ao jogo (objeto da cena Bootstrap).
    // O campo BonusSkin entra com o tipo EquipBonusSkin, na F6. Thread principal.
    [DefaultExecutionOrder(973)]
    [DisallowMultipleComponent]
    public sealed class EquipmentBinder : MonoBehaviour
    {
        public WorldBootstrap World;
        public UiWorldBinder Ui;          // ShortcutsAllowed
        public UiRoot Root;
        public OwnInput Input;
        public InventoryBinder Inventory; // descrição do item vestido
        public StyleSheet Style;          // Equipment.uss
        public EquipmentSkin Skin;        // Data/UI/EquipmentSkin.asset
        public VisualTreeAsset WindowTree, BonusTree;

        /// <summary>Abre a janela, ou fecha se já está aberta (FR-1).</summary>
        public void ToggleWindow() => throw new NotImplementedException();

        // ---- para os testes ----

        // Antes de ativar o componente: troca as fontes do jogo (sessão, ação, atalhos, preferências e dados de item).
        internal void UseSources(WorldSession session, InputAction action, Func<bool> hotkeys, IEquipmentPrefs prefs,
            ItemDatabase items) => throw new NotImplementedException();

        internal void UsePortrait(EquipmentPortrait portrait) => throw new NotImplementedException();

        internal EquipmentView View => throw new NotImplementedException();
        internal EquipmentWindowModel Model => throw new NotImplementedException();
    }
}
