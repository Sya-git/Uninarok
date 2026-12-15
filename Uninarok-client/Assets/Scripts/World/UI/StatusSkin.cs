using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-1, FR-8, FR-20; PLAN-0027 4.8. Peças de imagem da janela Atributos, vindas do cliente original. Gerado por
    // RoStatusSkinImporter (Data/UI/StatusSkin.asset), nunca editado à mão.
    // Peça nula: a janela usa só o estilo desenhado em Status.uss. Título, fechar e minimizar vêm do UiSkin.
    public sealed class StatusSkin : ScriptableObject
    {
        // Fundo recolhido: w_statwin_bg e statwin0_bg.
        public Sprite Background;
        public Sprite Background0;

        // Fundo com Talentos expandido (w_ex_statwin_bg).
        public Sprite ExpandedBackground;

        // Botão de aumentar (btn_plus_*).
        public Sprite PlusNormal;
        public Sprite PlusOver;
        public Sprite PlusPress;
        public Sprite PlusDisable;
    }
}
