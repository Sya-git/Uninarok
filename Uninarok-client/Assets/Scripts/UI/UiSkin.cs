using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0018 FR-4; PLAN-0018 4.5. Imagens do cliente original, uma por peça, sem 9-slice
    // (texture/유저인터페이스/basic_interface/). Peça nula: fica o estilo simples de Assets/UI/Window.uss.
    public sealed class UiSkin : ScriptableObject
    {
        // Barra de título: o meio estica na largura.
        public Sprite TitleLeft;
        public Sprite TitleMid;
        public Sprite TitleRight;

        // Rodapé: o meio estica na largura.
        public Sprite FooterLeft;
        public Sprite FooterMid;
        public Sprite FooterRight;

        // Ícone à esquerda do título: normal e ponteiro em cima.
        public Sprite TitleIconNormal;
        public Sprite TitleIconHover;

        // Botões da barra de título: normal e ponteiro em cima.
        public Sprite CloseNormal;
        public Sprite CloseHover;
        public Sprite MinimizeNormal;
        public Sprite MinimizeHover;

        // Fundo de um slot.
        public Sprite Slot;

        // Botão com o texto na própria imagem (btn_close).
        public Sprite ButtonNormal;
        public Sprite ButtonHover;
        public Sprite ButtonPressed;

        // Dá a um elemento a aparência de slot; sem skin ou sem a imagem, um quadro simples. Chamar uma vez por elemento.
        public static void ApplySlot(VisualElement element, UiSkin skin)
        {
            element.AddToClassList("ui-slot");
            if (skin == null || skin.Slot == null) return;

            element.AddToClassList("ui-slot--skinned");
            SetSize(element, skin.Slot);
            element.style.backgroundImage = new StyleBackground(skin.Slot);
        }

        // Dá a um botão as imagens de btn_close. Com a imagem, o texto do botão fica invisível (vem na imagem); sem ela,
        // o botão é simples e mostra o texto. Chamar uma vez por elemento.
        public static void ApplyButton(VisualElement button, UiSkin skin)
        {
            button.AddToClassList("ui-button");
            if (skin == null) return;

            ApplyStates(button, "ui-button--skinned", skin.ButtonNormal, skin.ButtonHover, skin.ButtonPressed);
        }

        // Põe as três peças atrás do conteúdo da barra. Sem alguma delas, a barra inteira fica no estilo simples.
        internal static void ApplyStrip(VisualElement bar, string skinnedClass, Sprite left, Sprite mid, Sprite right)
        {
            if (left == null || mid == null || right == null) return;

            bar.AddToClassList(skinnedClass);
            bar.style.height = mid.rect.height;

            VisualElement leftPiece = Piece("piece-left", left);
            leftPiece.style.left = 0f;
            leftPiece.style.width = left.rect.width;

            VisualElement midPiece = Piece("piece-mid", mid);
            midPiece.style.left = left.rect.width;
            midPiece.style.right = right.rect.width;

            VisualElement rightPiece = Piece("piece-right", right);
            rightPiece.style.right = 0f;
            rightPiece.style.width = right.rect.width;

            bar.Insert(0, leftPiece);
            bar.Insert(1, midPiece);
            bar.Insert(2, rightPiece);
        }

        // Troca a imagem conforme o ponteiro. Sem a imagem normal, o elemento não muda; as outras caem na anterior.
        internal static void ApplyStates(VisualElement element, string skinnedClass, Sprite normal, Sprite hover,
            Sprite pressed)
        {
            if (normal == null) return;
            if (hover == null) hover = normal;
            if (pressed == null) pressed = hover;

            element.AddToClassList(skinnedClass);
            SetSize(element, normal);

            bool over = false;
            bool down = false;
            void Refresh() => element.style.backgroundImage = new StyleBackground(down ? pressed : over ? hover : normal);
            Refresh();

            element.RegisterCallback<PointerEnterEvent>(_ => { over = true; Refresh(); });
            element.RegisterCallback<PointerLeaveEvent>(_ => { over = false; Refresh(); });
            // Trickle down: o Clickable do botão interrompe a propagação no próprio elemento.
            element.RegisterCallback<PointerDownEvent>(evt => { down = evt.button == 0; Refresh(); },
                TrickleDown.TrickleDown);
            element.RegisterCallback<PointerUpEvent>(_ => { down = false; Refresh(); }, TrickleDown.TrickleDown);
            element.RegisterCallback<PointerCaptureOutEvent>(_ => { down = false; Refresh(); });
        }

        // Um LogWarning por peça ausente. Sem skin, todas estão ausentes.
        internal static void WarnMissing(UiSkin skin)
        {
            bool has = skin != null;
            Warn(has ? skin.TitleLeft : null, "skill_upbar_left");
            Warn(has ? skin.TitleMid : null, "skill_upbar_mid");
            Warn(has ? skin.TitleRight : null, "skill_upbar_right");
            Warn(has ? skin.FooterLeft : null, "skill_botbar_left");
            Warn(has ? skin.FooterMid : null, "skill_botbar_mid");
            Warn(has ? skin.FooterRight : null, "skill_botbar_right");
            Warn(has ? skin.TitleIconNormal : null, "sys_base_off");
            Warn(has ? skin.TitleIconHover : null, "sys_base_on");
            Warn(has ? skin.CloseNormal : null, "sys_close_off");
            Warn(has ? skin.CloseHover : null, "sys_close_on");
            Warn(has ? skin.MinimizeNormal : null, "sys_mini_off");
            Warn(has ? skin.MinimizeHover : null, "sys_mini_on");
            Warn(has ? skin.Slot : null, "itemwin_mid");
            Warn(has ? skin.ButtonNormal : null, "btn_close");
            Warn(has ? skin.ButtonHover : null, "btn_close_a");
            Warn(has ? skin.ButtonPressed : null, "btn_close_b");
        }

        static void Warn(Sprite piece, string source)
        {
            if (piece == null) Debug.LogWarning($"[UiSkin] Imagem ausente: {source}. Usando o estilo simples.");
        }

        // Decorativa: não pega o ponteiro, para o arrasto continuar começando na própria barra.
        static VisualElement Piece(string pieceName, Sprite sprite)
        {
            var piece = new VisualElement { name = pieceName, pickingMode = PickingMode.Ignore };
            piece.AddToClassList("ui-window__piece");
            piece.style.backgroundImage = new StyleBackground(sprite);
            return piece;
        }

        static void SetSize(VisualElement element, Sprite sprite)
        {
            element.style.width = sprite.rect.width;
            element.style.height = sprite.rect.height;
        }
    }
}
