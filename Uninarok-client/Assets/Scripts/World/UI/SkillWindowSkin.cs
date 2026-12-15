using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0019 FR-1, FR-4, FR-9; PLAN-0019 4.7. Peças de imagem da janela de skills, vindas do cliente original. Gerado
    // por RoSkillWindowSkinImporter (Data/UI/SkillWindowSkin.asset), nunca editado à mão. Peça nula: a janela usa só o
    // estilo desenhado em SkillWindow.uss.
    public sealed class SkillWindowSkin : ScriptableObject
    {
        // Fundo da célula sem skill (no_skill).
        public Sprite EmptyCell;

        // Setas de nível (arw_*). A seta esquerda com ponteiro em cima é ArrowRightOn espelhada no USS.
        public Sprite ArrowLeft;
        public Sprite ArrowRight;
        public Sprite ArrowRightOn;

        // Botão "Lv UP" da lista (skill_up_a/b/c): normal, ponteiro em cima, pressionado.
        public Sprite LevelUp;
        public Sprite LevelUpOver;
        public Sprite LevelUpPressed;

        // Barra de rolagem da lista: setas e trilho (scroll0up/mid/down) e polegar (scroll0bar_up/mid/down).
        public Sprite ScrollUp;
        public Sprite ScrollTrack;
        public Sprite ScrollDown;
        public Sprite ThumbTop;
        public Sprite ThumbMid;
        public Sprite ThumbBottom;

        // Relógio da janela de descrição de skill, que abre a "Informação de Conjuração" (skilldelayinfo/btn_sd_*): normal, ponteiro
        // em cima, pressionado.
        public Sprite CastInfo;
        public Sprite CastInfoOver;
        public Sprite CastInfoPressed;

        // Botão de texto em três partes (esquerda, meio, direita), um vetor por estado. Se uma parte falta, o elemento
        // do estado fica com a posição nula e usa o quadro desenhado.
        public Sprite[] ButtonNormal = new Sprite[3];
        public Sprite[] ButtonOver = new Sprite[3];
        public Sprite[] ButtonPressed = new Sprite[3];
        public Sprite[] ButtonDisabled = new Sprite[3];
    }
}
