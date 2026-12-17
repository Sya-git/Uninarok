using UnityEngine;

namespace Uninarok.UI
{
    // SPEC-0031 FR-1, FR-17, FR-23; PLAN-0031 4.12. Título próprio de uma janela: as três peças que trocam as da UiSkin e,
    // opcionalmente, o fechar e o minimizar em texto ("X" e "-"), sem imagem. Sem este estilo, a janela fica como sempre.
    public sealed class UiTitleStyle
    {
        public UiTitleStyle(Sprite left, Sprite mid, Sprite right, bool textButtons)
        {
            Left = left;
            Mid = mid;
            Right = right;
            TextButtons = textButtons;
        }

        public Sprite Left { get; }
        public Sprite Mid { get; }
        public Sprite Right { get; }
        public bool TextButtons { get; }

        public bool HasPieces => Left != null && Mid != null && Right != null;
    }
}
