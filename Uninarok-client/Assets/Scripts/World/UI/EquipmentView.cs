using System;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela Equipamentos na tela (SPEC-0027 FR-1 a FR-7, FR-10 a FR-12; PLAN-0027 4.6). Desenha o
    /// <see cref="EquipmentWindowModel"/> e avisa por evento os pedidos. Thread principal.
    /// </summary>
    public sealed class EquipmentView
    {
        public EquipmentView(UiRoot root, EquipmentSkin skin, StyleSheet style, VisualTreeAsset windowTree,
            ItemIconCache icons, ItemDatabase items) => throw new NotImplementedException();

        public UiWindow Window => throw new NotImplementedException();
        public Image PortraitImage => throw new NotImplementedException();

        public void Bind(EquipmentWindowModel model, OwnInventory inventory, OwnAttributes attributes) =>
            throw new NotImplementedException();

        public void Refresh() => throw new NotImplementedException();

        /// <summary>Duplo clique num slot (FR-6).</summary>
        public event Action<ushort> UnequipRequested
        {
            add => throw new NotImplementedException();
            remove => throw new NotImplementedException();
        }

        /// <summary>Botão direito num slot (FR-6).</summary>
        public event Action<ushort> DescriptionRequested
        {
            add => throw new NotImplementedException();
            remove => throw new NotImplementedException();
        }

        /// <summary>Item do inventário solto num slot (FR-6).</summary>
        public event Action<ushort, EquipSlot> EquipRequested
        {
            add => throw new NotImplementedException();
            remove => throw new NotImplementedException();
        }

        /// <summary>A caixa <c>Show Equip</c> mudada pelo jogador (FR-10).</summary>
        public event Action<bool> ShowEquipChanged
        {
            add => throw new NotImplementedException();
            remove => throw new NotImplementedException();
        }

        /// <summary>Botão <c>Bônus de Equip</c> do rodapé (FR-12).</summary>
        public event Action BonusClicked
        {
            add => throw new NotImplementedException();
            remove => throw new NotImplementedException();
        }

        // ---- para os testes ----

        internal EquipSlotView SlotAt(EquipSlot slot) => throw new NotImplementedException();
        internal VisualElement TabHeader(int tab) => throw new NotImplementedException();
        /// <summary>O elemento que leva a imagem de fundo da aba.</summary>
        internal VisualElement Background => throw new NotImplementedException();
        internal Toggle ShowEquipToggle => throw new NotImplementedException();
        internal Button BonusButton => throw new NotImplementedException();
    }
}
