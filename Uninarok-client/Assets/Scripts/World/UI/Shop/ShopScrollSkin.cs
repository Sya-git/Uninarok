using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    // SPEC-0029 FR-2; PLAN-0029 4.6 (T4.6). Põe no Scroller vertical de uma ScrollView as imagens da barra de rolagem do cliente
    // original (setas, trilho e polegar do ShopSkin). O tamanho e as cores de reserva vêm do Shop.uss (.shop-scroller); sem uma
    // das peças, a barra fica com as cores do USS (--plain). As peças têm cantos transparentes: o USS não põe cor azul atrás delas. Uma vez por ScrollView, ao criar a janela.
    internal static class ShopScrollSkin
    {
        public static void Apply(ScrollView list, ShopSkin skin)
        {
            Scroller scroller = list.verticalScroller;
            scroller.AddToClassList("shop-scroller");
            // Sem alguma das peças, as cores de reserva do USS (--plain) valem para a barra inteira.
            if (skin == null || skin.ScrollUp == null || skin.ScrollDown == null || skin.ScrollTrack == null || skin.ThumbMid == null)
            {
                scroller.AddToClassList("shop-scroller--plain");
                if (skin == null) return;
            }

            Paint(scroller.lowButton, skin.ScrollUp);
            Paint(scroller.highButton, skin.ScrollDown);
            Paint(scroller.slider.Q(className: "unity-base-slider__tracker"), skin.ScrollTrack);

            VisualElement thumb = scroller.slider.Q(className: "unity-base-slider__dragger");
            if (thumb == null) return;
            Paint(thumb, skin.ThumbMid);
            if (skin.ThumbTop != null) thumb.Add(Cap(skin.ThumbTop, "shop-scroller__cap--top"));
            if (skin.ThumbBottom != null) thumb.Add(Cap(skin.ThumbBottom, "shop-scroller__cap--bottom"));
        }

        static void Paint(VisualElement element, Sprite sprite)
        {
            if (element != null && sprite != null) element.style.backgroundImage = new StyleBackground(sprite);
        }

        // As pontas do polegar não pegam o ponteiro: o arrasto é do polegar.
        static VisualElement Cap(Sprite sprite, string position)
        {
            var cap = new VisualElement { pickingMode = PickingMode.Ignore };
            cap.AddToClassList("shop-scroller__cap");
            cap.AddToClassList(position);
            cap.style.backgroundImage = new StyleBackground(sprite);
            return cap;
        }
    }
}
