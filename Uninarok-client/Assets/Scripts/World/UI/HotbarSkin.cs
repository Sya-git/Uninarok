using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0020 FR-3, FR-8, FR-9; PLAN-0020 4.6 e D8. Peças de imagem da barra de atalhos, vindas do cliente original.
    // Gerado por RoHotbarSkinImporter (Data/UI/HotbarSkin.asset), nunca editado à mão. Peça nula: a barra usa só o
    // estilo desenhado em Hotbar.uss. O botão de fechar vem do UiSkin.
    public sealed class HotbarSkin : ScriptableObject
    {
        // Moldura das barras que não são a última, da última visível (com a aba das setas) e do bloco extra.
        public Sprite BarFrame;
        public Sprite LastBarFrame;
        public Sprite ExtraFrame;

        // Botão de versão, com a versão 1 ou a 2 destacada.
        public Sprite TabOne;
        public Sprite TabTwo;

        // Seta para cima (uma barra a menos).
        public Sprite FewerNormal;
        public Sprite FewerOver;
        public Sprite FewerPressed;

        // Seta para baixo (uma barra a mais).
        public Sprite MoreNormal;
        public Sprite MoreOver;
        public Sprite MorePressed;
        public Sprite MoreDisabled;
    }
}
