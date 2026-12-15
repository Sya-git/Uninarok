using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-5; PLAN-0022 4.6. Arrasta a borda superior da janela (o alvo): para cima, mais alta. Quem recebe a altura
    // pedida prende-a nos limites; `released` sai uma vez, no fim do arrasto. Só reage a eventos: nada por frame.
    internal sealed class ChatHeightDrag : PointerManipulator
    {
        readonly Func<float> _current;
        readonly Action<float> _resized;
        readonly Action _released;

        float _startHeight;
        float _startY;
        int _pointerId;
        bool _dragging;

        public ChatHeightDrag(Func<float> current, Action<float> resized, Action released)
        {
            _current = current;
            _resized = resized;
            _released = released;
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            EndDrag();
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            if (_dragging || !CanStartManipulation(evt)) return;

            _dragging = true;
            _pointerId = evt.pointerId;
            _startY = evt.position.y;
            _startHeight = _current();
            target.CapturePointer(_pointerId);
            // Não deixa o arrasto da janela começar.
            evt.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (!_dragging || evt.pointerId != _pointerId) return;

            _resized(_startHeight + (_startY - evt.position.y));
            evt.StopPropagation();
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (!_dragging || evt.pointerId != _pointerId || !CanStopManipulation(evt)) return;

            EndDrag();
            evt.StopPropagation();
        }

        void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == _pointerId) EndDrag();
        }

        void EndDrag()
        {
            if (!_dragging) return;

            _dragging = false;
            if (target.HasPointerCapture(_pointerId)) target.ReleasePointer(_pointerId);
            _released();
        }
    }
}
