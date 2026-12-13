using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-4, FR-5; PLAN-0028 4.5 e 4.7. Botão das caixas da conversa: as três imagens do NpcSkin, no tamanho
    // delas, ou um rótulo simples se a normal faltar. Não recebe foco, para o UI Toolkit não o acionar com Enter ou
    // Espaço por fora do caminho do NpcDialogBinder.
    internal sealed class NpcButton : VisualElement
    {
        readonly Sprite _normal, _over, _pressed;
        bool _hover, _down;

        public NpcButton(string buttonName, string fallback, Sprite normal, Sprite over, Sprite pressed, Action clicked)
        {
            name = buttonName;
            focusable = false;
            AddToClassList("npc-button");
            RegisterCallback<ClickEvent>(e => { if (e.button == 0) clicked(); });

            if (normal == null)
            {
                AddToClassList("npc-button--plain");
                var label = new Label(fallback) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("npc-button__text");
                Add(label);
                return;
            }

            _normal = normal;
            _over = over != null ? over : normal;
            _pressed = pressed != null ? pressed : _over;
            style.width = normal.rect.width;
            style.height = normal.rect.height;
            RegisterCallback<PointerEnterEvent>(_ => { _hover = true; Paint(); });
            RegisterCallback<PointerLeaveEvent>(_ => { _hover = false; _down = false; Paint(); });
            RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { _down = true; Paint(); } });
            RegisterCallback<PointerUpEvent>(_ => { _down = false; Paint(); });
            Paint();
        }

        void Paint() => style.backgroundImage = new StyleBackground(_down ? _pressed : _hover ? _over : _normal);
    }
}
