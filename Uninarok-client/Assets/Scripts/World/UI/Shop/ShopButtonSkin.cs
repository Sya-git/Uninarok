using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    // SPEC-0029 FR-1, FR-2; PLAN-0029 4.6. Troca o rótulo de um botão da loja pelas imagens do ShopSkin (normal, hover e
    // pressionado). Peça normal nula: o botão fica como o UXML o descreve (rótulo simples). Usado pela escolha e pelas janelas.
    internal static class ShopButtonSkin
    {
        public static void Apply(Button button, Sprite normal, Sprite over, Sprite pressed)
        {
            if (normal == null) return;

            Sprite hover = over != null ? over : normal;
            Sprite down = pressed != null ? pressed : hover;
            bool isOver = false, isDown = false;

            button.text = string.Empty;
            button.style.width = normal.rect.width;
            button.style.height = normal.rect.height;
            button.style.minWidth = 0f;
            button.style.borderTopWidth = button.style.borderBottomWidth = 0f;
            button.style.borderLeftWidth = button.style.borderRightWidth = 0f;
            button.style.backgroundColor = Color.clear;

            void Paint() => button.style.backgroundImage = new StyleBackground(isDown ? down : isOver ? hover : normal);

            button.RegisterCallback<PointerEnterEvent>(_ => { isOver = true; Paint(); });
            button.RegisterCallback<PointerLeaveEvent>(_ => { isOver = false; isDown = false; Paint(); });
            button.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { isDown = true; Paint(); } });
            button.RegisterCallback<PointerUpEvent>(_ => { isDown = false; Paint(); });
            Paint();
        }
    }
}
