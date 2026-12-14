using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-2, FR-33; PLAN-0022 4.5. Em cada campo de chat, na descida do evento: o campo não vê as teclas que são do
    // jogo (Enter e Esc são das pilhas; o TextField desfaria o texto no Esc e sairia do foco no Enter) nem a navegação do
    // UI Toolkit.
    internal sealed class ChatFieldKeys : Manipulator
    {
        // Só no campo principal: com conversa de NPC aberta, Espaço e setas são dela (FR-33). Nulo nos outros campos.
        readonly Func<bool> _npcDialogOpen;

        public ChatFieldKeys(Func<bool> npcDialogOpen = null) => _npcDialogOpen = npcDialogOpen;

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            target.RegisterCallback<NavigationMoveEvent>(Swallow, TrickleDown.TrickleDown);
            target.RegisterCallback<NavigationSubmitEvent>(Swallow, TrickleDown.TrickleDown);
            target.RegisterCallback<NavigationCancelEvent>(Swallow, TrickleDown.TrickleDown);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<NavigationMoveEvent>(Swallow, TrickleDown.TrickleDown);
            target.UnregisterCallback<NavigationSubmitEvent>(Swallow, TrickleDown.TrickleDown);
            target.UnregisterCallback<NavigationCancelEvent>(Swallow, TrickleDown.TrickleDown);
        }

        // Uma tecla chega em dois eventos: um com o keyCode e outro só com o caractere.
        void OnKeyDown(KeyDownEvent evt)
        {
            bool swallow;
            switch (evt.keyCode)
            {
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                case KeyCode.Escape:
                case KeyCode.Tab:
                case KeyCode.PageUp:
                case KeyCode.PageDown:
                    swallow = true;
                    break;
                case KeyCode.Space:
                case KeyCode.UpArrow:
                case KeyCode.DownArrow:
                case KeyCode.LeftArrow:
                case KeyCode.RightArrow:
                    swallow = NpcDialogOpen;
                    break;
                default:
                    char c = evt.character;
                    swallow = c == '\n' || c == '\r' || c == '\t' || (c == ' ' && NpcDialogOpen);
                    break;
            }
            if (swallow) Swallow(evt);
        }

        bool NpcDialogOpen => _npcDialogOpen != null && _npcDialogOpen();

        void Swallow(EventBase evt)
        {
            evt.StopPropagation();
            (target as VisualElement)?.focusController?.IgnoreEvent(evt);
        }
    }
}
