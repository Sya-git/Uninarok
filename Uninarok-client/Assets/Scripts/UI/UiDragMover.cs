using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0018 FR-1; PLAN-0018 4.1. Move um elemento arrastando o alvo, mantém-no inteiro na área (o pai dele) e lembra a
    // posição. Só reage a eventos: nada por frame.
    public sealed class UiDragMover : PointerManipulator
    {
        readonly VisualElement _moved;
        readonly string _positionId;
        readonly IWindowPositionStore _store;

        VisualElement _area;
        Vector2 _position;
        Vector2 _startPosition;
        Vector2 _startPointer;
        int _pointerId;
        bool _dragging;
        bool _hasMoved;
        bool _enabled = true;

        public UiDragMover(VisualElement moved, string positionId, IWindowPositionStore store, Vector2 defaultPosition)
        {
            _moved = moved ?? throw new ArgumentNullException(nameof(moved));
            _positionId = positionId ?? throw new ArgumentNullException(nameof(positionId));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });

            _moved.style.position = Position.Absolute;
            Apply(store.TryLoad(positionId, out Vector2 saved) ? saved : defaultPosition);
        }

        // Desliga só o arrasto; o elemento continua preso na área.
        public bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                if (!value) EndDrag();
            }
        }

        // SPEC-0031 FR-23: põe o elemento em outro lugar (dentro da área) sem gravar a posição.
        public void MoveTo(Vector2 position) => Apply(Clamped(position));

        // Solta o ponteiro e salva, se o arrasto moveu o elemento.
        internal void EndDrag()
        {
            if (!_dragging) return;

            _dragging = false;
            if (target.HasPointerCapture(_pointerId)) target.ReleasePointer(_pointerId);
            if (_hasMoved) _store.Save(_positionId, _position);
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
            _moved.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _moved.RegisterCallback<AttachToPanelEvent>(OnAttach);
            _moved.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            if (_moved.panel != null) HookArea();
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            EndDrag();
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
            _moved.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _moved.UnregisterCallback<AttachToPanelEvent>(OnAttach);
            _moved.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            UnhookArea();
        }

        void OnAttach(AttachToPanelEvent evt) => HookArea();

        void OnDetach(DetachFromPanelEvent evt) => UnhookArea();

        void HookArea()
        {
            UnhookArea();
            _area = _moved.parent;
            _area?.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        void UnhookArea()
        {
            _area?.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _area = null;
        }

        // A área ou o próprio elemento mudou de tamanho. Não salva a posição.
        void OnGeometryChanged(GeometryChangedEvent evt)
        {
            Vector2 clamped = Clamped(_position);
            if (clamped != _position) Apply(clamped);
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            // Só o próprio alvo inicia o arrasto: filhos como botões e slots não movem o bloco.
            if (!_enabled || _dragging || evt.target != target || !CanStartManipulation(evt)) return;

            _dragging = true;
            _hasMoved = false;
            _pointerId = evt.pointerId;
            _startPointer = evt.position;
            _startPosition = _position;
            target.CapturePointer(_pointerId);
            evt.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (!_dragging || evt.pointerId != _pointerId) return;

            Vector2 position = Clamped(_startPosition + ((Vector2)evt.position - _startPointer));
            if (position != _position)
            {
                Apply(position);
                _hasMoved = true;
            }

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

        // Sem layout calculado (fora do painel ou escondido), a posição fica como está.
        Vector2 Clamped(Vector2 position)
        {
            if (_area == null) return position;

            Vector2 size = _moved.layout.size;
            Vector2 area = _area.layout.size;
            // Comparações com NaN são falsas.
            bool laidOut = size.x > 0f && size.y > 0f && area.x > 0f && area.y > 0f;
            return laidOut ? UiWindowManager.Clamp(position, size, area) : position;
        }

        void Apply(Vector2 position)
        {
            _position = position;
            _moved.style.left = position.x;
            _moved.style.top = position.y;
        }
    }
}
