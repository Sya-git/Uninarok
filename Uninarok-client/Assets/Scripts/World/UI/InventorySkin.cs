using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0026 FR-1, FR-9, FR-12, FR-17; PLAN-0026 4.9. Peças de imagem da janela de inventário e da descrição de item,
    // vindas do cliente original. Gerado por RoInventorySkinImporter (Data/UI/InventorySkin.asset), nunca editado à mão.
    // Peça nula: a janela usa só o estilo desenhado em Inventory.uss. Título, fechar e minimizar vêm do UiSkin.
    public sealed class InventorySkin : ScriptableObject
    {
        // Coluna inteira das quatro abas, uma imagem por aba selecionada (a ordem na coluna é a do InventoryTab).
        public Sprite TabItem;
        public Sprite TabEquip;
        public Sprite TabEtc;
        public Sprite TabFav;

        // Fundo de um slot da grade e destaque de item novo.
        public Sprite Slot;
        public Sprite NewItem;

        // Botão da trava de descarte (FR-12), ligada e desligada.
        public Sprite DropLockOn;
        public Sprite DropLockOff;

        // Ícones do rodapé (FR-17): peso e espaços usados.
        public Sprite WeightIcon;
        public Sprite CountIcon;

        // Alça de redimensionar no canto inferior direito.
        public Sprite ResizeHandle;

        // Encaixes da descrição (FR-9): livre e desabilitado.
        public Sprite EmptyCardSlot;
        public Sprite DisabledCardSlot;
    }
}
