using System;
using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0025 FR-4, FR-6, FR-7, FR-9; PLAN-0025 4.3. Peças de imagem da janela de informações básicas e do menu, vindas do
    // cliente original. Gerado por RoBasicInfoSkinImporter (Data/UI/BasicInfoSkin.asset), nunca editado à mão.
    // Peça nula: a janela usa só o estilo desenhado em BasicInfo.uss. Título e minimizar vêm do UiSkin.
    public sealed class BasicInfoSkin : ScriptableObject
    {
        // Barra em três partes: as pontas e o meio que estica.
        [Serializable]
        public struct BarPieces
        {
            public Sprite Left;
            public Sprite Mid;
            public Sprite Right;
        }

        [Serializable]
        public struct ArrowPieces
        {
            public Sprite Normal;
            public Sprite Over;
            public Sprite Press;
        }

        // Alert e AlertPress são as imagens "_new"; só status, inventário e skills as têm.
        [Serializable]
        public struct ButtonPieces
        {
            public Sprite Normal;
            public Sprite Press;
            public Sprite Alert;
            public Sprite AlertPress;
        }

        // Fundo da forma completa e da compacta.
        public Sprite Background;
        public Sprite CompactBackground;

        // Barra de HP, SP e EXP: normal (gzeblue), baixa (gzered) e trilho (gze_bg).
        public BarPieces Bar;
        public BarPieces LowBar;
        public BarPieces BarTrack;

        // Fundo do menu e a seta de mostrar e esconder (bt_menu_* e bt_menu_close_*).
        public Sprite MenuBackground;
        public ArrowPieces MenuArrow;
        public ArrowPieces MenuArrowClose;

        // Um por GameMenuButton, no índice do valor do enum.
        public ButtonPieces[] Buttons = new ButtonPieces[GameMenuButtons.Count];
    }
}
