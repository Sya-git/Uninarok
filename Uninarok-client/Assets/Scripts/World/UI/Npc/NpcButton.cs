using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-4, FR-5; PLAN-0028 4.5 e 4.7. Botão das caixas da conversa: as três imagens do NpcSkin, no tamanho
    // delas, ou um rótulo simples se a normal faltar. Declarado nos .uxml (o rótulo vem de lá; com a imagem, o código o
    // tira). Não recebe foco, para o UI Toolkit não o acionar com Enter ou Espaço por fora do caminho do NpcDialogBinder.
    [UxmlElement]
    public sealed partial class NpcButton : VisualElement
    {
        Sprite _normal, _over, _pressed;
        Action _clicked;
        bool _hover, _down;

        public NpcButton()
        {
            focusable = false;
            RegisterCallback<ClickEvent>(e => { if (e.button == 0) _clicked?.Invoke(); });
            RegisterCallback<PointerEnterEvent>(_ => { _hover = true; Paint(); });
            RegisterCallback<PointerLeaveEvent>(_ => { _hover = false; _down = false; Paint(); });
            RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { _down = true; Paint(); } });
            RegisterCallback<PointerUpEvent>(_ => { _down = false; Paint(); });
        }

        // Transitório (os .uxml do menu e da entrada ainda não existem): monta o botão em código, como antes.
        internal NpcButton(string buttonName, string fallback, Sprite normal, Sprite over, Sprite pressed, Action clicked)
            : this()
        {
            name = buttonName;
            AddToClassList("npc-button");
            var label = new Label(fallback) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("npc-button__text");
            Add(label);
            Init(normal, over, pressed, clicked);
        }

        /// <summary>Liga o clique e põe as imagens da skin; uma vez, logo depois de clonar.</summary>
        internal void Init(Sprite normal, Sprite over, Sprite pressed, Action clicked)
        {
            _clicked = clicked;
            if (normal == null)
            {
                AddToClassList("npc-button--plain");
                return;
            }

            // Com a imagem, o rótulo de reserva sai.
            Clear();
            _normal = normal;
            _over = over != null ? over : normal;
            _pressed = pressed != null ? pressed : _over;
            style.width = normal.rect.width;
            style.height = normal.rect.height;
            Paint();
        }

        void Paint()
        {
            if (_normal == null) return;
            style.backgroundImage = new StyleBackground(_down ? _pressed : _hover ? _over : _normal);
        }
    }
}
