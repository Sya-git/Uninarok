using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Um botão de imagem por estado da barra de atalhos (SPEC-0020 FR-8 a FR-10; PLAN-0020 4.6), declarado em Hotbar.uxml.
    /// Sem a imagem normal fica o quadro com o texto do .uxml; as outras imagens caem na anterior.
    /// </summary>
    [UxmlElement]
    public sealed partial class HotbarButton : VisualElement
    {
        Sprite _normal, _over, _pressed, _disabled;
        bool _hover, _down;

        public HotbarButton()
        {
            RegisterCallback<PointerEnterEvent>(_ => { _hover = true; Paint(); });
            RegisterCallback<PointerLeaveEvent>(_ => { _hover = false; _down = false; Paint(); });
            RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { _down = true; Paint(); } });
            RegisterCallback<PointerUpEvent>(_ => { _down = false; Paint(); });
            RegisterCallback<ClickEvent>(e => { if (e.button == 0 && enabledSelf) Clicked?.Invoke(); });
        }

        internal event Action Clicked;

        internal void SetImages(Sprite normal, Sprite over, Sprite pressed, Sprite disabled)
        {
            if (normal == null) return;

            RemoveFromClassList("hotbar-button--plain");
            this.Q(className: "hotbar-button__text")?.RemoveFromHierarchy();
            _normal = normal;
            _over = over != null ? over : normal;
            _pressed = pressed != null ? pressed : _over;
            _disabled = disabled != null ? disabled : normal;
            Paint();
        }

        internal void SetAvailable(bool available)
        {
            if (enabledSelf == available) return;
            SetEnabled(available);
            _hover = false;
            _down = false;
            Paint();
        }

        void Paint()
        {
            if (_normal == null) return;
            style.backgroundImage = new StyleBackground(!enabledSelf ? _disabled : _down ? _pressed : _hover ? _over : _normal);
        }
    }
}
