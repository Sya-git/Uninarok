using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0029 FR-2; PLAN-0029 4.9. Peças de imagem da loja de NPC, vindas do cliente original: os quatro botões (normal,
    // hover _a e pressionado _b) e a alça de tamanho. Gerado por RoShopSkinImporter (Data/UI/ShopSkin.asset), nunca editado
    // à mão. Moldura, título e rodapé das janelas vêm da UiSkin; os fundos, do Shop.uss. Peça nula: rótulo simples.
    public sealed class ShopSkin : ScriptableObject
    {
        // Comprar.
        public Sprite BuyNormal;
        public Sprite BuyOver;
        public Sprite BuyPressed;

        // Vender.
        public Sprite SellNormal;
        public Sprite SellOver;
        public Sprite SellPressed;

        // Confirmar o carrinho.
        public Sprite OkNormal;
        public Sprite OkOver;
        public Sprite OkPressed;

        // Desistir.
        public Sprite CancelNormal;
        public Sprite CancelOver;
        public Sprite CancelPressed;

        // Alça de tamanho das janelas de lista (peça única).
        public Sprite ResizeHandle;
    }
}
