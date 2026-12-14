using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0026 FR-3; PLAN-0026 4.5, D9. Redimensiona em passos de uma célula pela alça no canto inferior direito (o alvo).
    // Só reage a eventos: nada por frame.
    public sealed class UiResizer : PointerManipulator
    {
        readonly Vector2 _cell;
        readonly Vector2Int _min;
        readonly Vector2Int _max;
        readonly Func<Vector2Int> _current;
        readonly Action<Vector2Int> _resized;

        Vector2Int _startSize;
        Vector2Int _size;
        Vector2 _startPointer;
        int _pointerId;
        bool _dragging;

        public UiResizer(Vector2 cell, Vector2Int min, Vector2Int max, Func<Vector2Int> current, Action<Vector2Int> resized)
        {
            _cell = cell;
            _min = min;
            _max = max;
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _resized = resized ?? throw new ArgumentNullException(nameof(resized));
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
        }

        // O tamanho inicial somado às células arrastadas (arredondadas), preso em min..max por eixo.
        internal static Vector2Int Steps(Vector2Int start, Vector2 delta, Vector2 cell, Vector2Int min, Vector2Int max) =>
            new Vector2Int(
                Mathf.Clamp(start.x + Mathf.RoundToInt(delta.x / cell.x), min.x, max.x),
                Mathf.Clamp(start.y + Mathf.RoundToInt(delta.y / cell.y), min.y, max.y));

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
            _startPointer = evt.position;
            _startSize = _size = _current();
            target.CapturePointer(_pointerId);
            // Não deixa o arrasto da janela começar.
            evt.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (!_dragging || evt.pointerId != _pointerId) return;

            Vector2Int size = Steps(_startSize, (Vector2)evt.position - _startPointer, _cell, _min, _max);
            evt.StopPropagation();
            if (size == _size) return;

            _size = size;
            _resized(size);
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
        }
    }
}
