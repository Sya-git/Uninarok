using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0029 FR-2; PLAN-0029 4.9. Peças de imagem da loja de NPC, vindas do cliente original: a alça de tamanho, o título azul
    // (titlebar_*, as mesmas peças do grupo) e a barra de rolagem (scroll0*, as mesmas da janela de skills). Gerado por
    // RoShopSkinImporter (Data/UI/ShopSkin.asset), nunca editado à mão. Os botões são desenhados no Shop.uss (as imagens do
    // cliente não trazem o texto em português). Peça nula: vale o estilo simples do USS.
    public sealed class ShopSkin : ScriptableObject
    {
        // Alça de tamanho cinza das quatro janelas (btn_resize, peça única).
        public Sprite ResizeHandle;

        // Título azul de 17 px (basic_interface/titlebar_left, _mid, _right).
        public Sprite TitleLeft;
        public Sprite TitleMid;
        public Sprite TitleRight;

        // Barra de rolagem: setas e trilho (scroll0up/mid/down, 13 x 13) e polegar (scroll0bar_up/mid/down, 13 x 4).
        public Sprite ScrollUp;
        public Sprite ScrollTrack;
        public Sprite ScrollDown;
        public Sprite ThumbTop;
        public Sprite ThumbMid;
        public Sprite ThumbBottom;
    }
}
