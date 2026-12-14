using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-2, FR-3, FR-33; PLAN-0022 4.5. Em cada campo de chat, na descida do evento: o campo não vê as teclas que são do
    // jogo (Enter e Esc são das pilhas; o TextField desfaria o texto no Esc e sairia do foco no Enter) nem a navegação do
    // UI Toolkit. As setas para cima e para baixo percorrem as linhas enviadas (FR-3).
    internal sealed class ChatFieldKeys : Manipulator
    {
        // Só no campo principal: com conversa de NPC aberta, Espaço e setas são dela (FR-33). Nulo nos outros campos.
        readonly Func<bool> _npcDialogOpen;

        // As linhas enviadas, da mais antiga à mais nova. Nulo no campo sem histórico.
        readonly Func<IReadOnlyList<string>> _sent;
        // FR-10: o que o Tab faz; nulo no campo que não tem par.
        readonly Action _tab;
        // Quantas linhas atrás da mais nova está no campo (0: o rascunho), o texto posto pelas setas e o que havia antes delas.
        int _back;
        string _shown, _draft;

        public ChatFieldKeys(Func<bool> npcDialogOpen = null, Func<IReadOnlyList<string>> sent = null, Action tab = null)
        {
            _npcDialogOpen = npcDialogOpen;
            _sent = sent;
            _tab = tab;
        }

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
                    swallow = true;
                    break;
                case KeyCode.Tab:
                    swallow = true;
                    _tab?.Invoke();
                    break;
                case KeyCode.PageUp:
                case KeyCode.PageDown:
                    swallow = true;
                    break;
                case KeyCode.UpArrow:
                case KeyCode.DownArrow:
                    // Com conversa de NPC aberta as setas são dela e o campo não muda.
                    swallow = NpcDialogOpen || Browse(evt.keyCode == KeyCode.UpArrow ? 1 : -1);
                    break;
                case KeyCode.Space:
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

        // Um passo para a mais antiga (1) ou para a mais nova (-1); falso quando o campo não tem histórico.
        bool Browse(int step)
        {
            if (_sent == null || !(target is TextField field)) return false;
            IReadOnlyList<string> lines = _sent();
            if (lines == null) return false;

            // Texto digitado ou enviado desde a última seta: recomeça da mais nova.
            if (field.value != _shown) _back = 0;
            int back = Mathf.Clamp(_back + step, 0, lines.Count);
            if (back == _back) return true;

            if (_back == 0) _draft = field.value;
            _back = back;
            _shown = back == 0 ? _draft : lines[lines.Count - back];
            field.value = _shown;
            field.SelectRange(_shown.Length, _shown.Length);
            return true;
        }

        void Swallow(EventBase evt)
        {
            evt.StopPropagation();
            (target as VisualElement)?.focusController?.IgnoreEvent(evt);
        }
    }
}
