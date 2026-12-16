using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0018 FR-7; PLAN-0018 4.6. Implementado por quem recebe um ícone arrastado e posto no userData do elemento.
    public interface IUiDropTarget
    {
        bool Accepts(object payload);
        void Drop(object payload);
    }

    // SPEC-0018 FR-7; PLAN-0018 4.6. O único arrasto de ícone, exposto pelo UiRoot. Um gesto por vez, com o botão esquerdo.
    // Só reage a eventos: nada por frame.
    public sealed class UiIconDrag
    {
        const float Threshold = 4f; // unidades de painel
        const string BlocksWorldClass = "ui-blocks-world";
        const int LeftButtonMask = 1;

        enum State
        {
            Idle,
            Pressed,  // apertado na origem, ainda abaixo do limiar
            Declined, // begin sem payload: o gesto segue como clique comum
            Dragging
        }

        // O fantasma também é quem captura o ponteiro durante o arrasto: a origem perde a captura (o Clickable de um
        // botão desiste do clique) e o arrasto não depende do que a tela faça com o conteúdo dela.
        readonly VisualElement _ghost;

        State _state;
        VisualElement _source;
        VisualElement _captor; // o elemento apertado, até o arrasto começar
        Func<(Sprite icon, object payload)> _begin;
        object _payload;
        Action<object> _droppedOutside;
        Vector2 _startPointer;
        Vector2 _ghostSize;
        int _pointerId;

        VisualElement _panelRoot;
        bool _swallowClick;

        // SPEC-0027 FR-6 (PLAN-0027 D16): o que está sendo arrastado, para quem destaca destinos; nulo sem arrasto.
        internal object ActivePayload => _payload;

        internal UiIconDrag(VisualElement overlay)
        {
            _ghost = new VisualElement { name = "icon-drag-ghost", pickingMode = PickingMode.Ignore };
            _ghost.style.position = Position.Absolute;
            _ghost.style.display = DisplayStyle.None;
            _ghost.RegisterCallback<PointerMoveEvent>(OnDragMove);
            _ghost.RegisterCallback<PointerUpEvent>(OnDragUp);
            _ghost.RegisterCallback<PointerCaptureOutEvent>(OnDragCaptureOut);
            overlay.Add(_ghost);
        }

        // Torna arrastável este elemento (e o que ele contém). Chamar uma vez por elemento. begin só é chamado quando o
        // arrasto começa; payload nulo não arrasta. droppedOutside: solto fora de qualquer elemento da interface.
        public void MakeDraggable(VisualElement source, Func<(Sprite icon, object payload)> begin,
            Action<object> droppedOutside = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (begin == null) throw new ArgumentNullException(nameof(begin));

            // Trickle down: o Clickable de um botão interrompe a propagação no próprio elemento.
            source.RegisterCallback<PointerDownEvent>(evt => OnPress(source, begin, droppedOutside, evt),
                TrickleDown.TrickleDown);
            source.RegisterCallback<DetachFromPanelEvent>(_ => Abandon(source));
            // Janela fechada ou origem escondida no meio do gesto.
            source.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (_source == source && !IsShown(source)) Abandon(source);
            });
        }

        void OnPress(VisualElement source, Func<(Sprite icon, object payload)> begin, Action<object> droppedOutside,
            PointerDownEvent evt)
        {
            if (_state == State.Dragging || evt.button != 0) return;
            // Com outro gesto em aberto no mesmo ponteiro, o novo aperto vale mais: o antigo perdeu o PointerUp.
            if (_state != State.Idle && evt.pointerId != _pointerId) return;

            Reset();
            _state = State.Pressed;
            _source = source;
            _begin = begin;
            _droppedOutside = droppedOutside;
            _pointerId = evt.pointerId;
            _startPointer = evt.position;
            // Captura o próprio elemento apertado (a origem ou um filho dela), para o ClickEvent dele continuar igual.
            // Os eventos capturados não passam pelos ancestrais: por isso o gesto é acompanhado nele.
            _captor = (VisualElement)evt.target;
            _captor.RegisterCallback<PointerMoveEvent>(OnPressedMove, TrickleDown.TrickleDown);
            _captor.RegisterCallback<PointerUpEvent>(OnPressedUp, TrickleDown.TrickleDown);
            _captor.RegisterCallback<PointerCaptureOutEvent>(OnPressedCaptureOut);
            _captor.CapturePointer(_pointerId);
        }

        void OnPressedMove(PointerMoveEvent evt)
        {
            if (_state != State.Pressed || evt.pointerId != _pointerId) return;

            if ((evt.pressedButtons & LeftButtonMask) == 0)
            {
                Reset();
                return;
            }

            Vector2 position = evt.position;
            if ((position - _startPointer).sqrMagnitude < Threshold * Threshold) return;

            VisualElement source = _source;
            _state = State.Declined; // vale também se o begin lançar
            (Sprite icon, object payload) = _begin();
            // Fora do painel do Overlay não há como mostrar o fantasma nem receber o ponteiro.
            if (payload == null || _state != State.Declined || source.panel == null || source.panel != _ghost.panel)
            {
                return;
            }

            StopTracking();
            _state = State.Dragging;
            _payload = payload;
            WatchPanel(source.panel.visualTree);
            ShowGhost(icon, position);
            _ghost.CapturePointer(_pointerId);
        }

        void OnPressedUp(PointerUpEvent evt)
        {
            if (evt.pointerId != _pointerId || (evt.pressedButtons & LeftButtonMask) != 0) return;

            VisualElement captor = _captor;
            Reset();
            if (captor != null && captor.HasPointerCapture(evt.pointerId)) captor.ReleasePointer(evt.pointerId);
        }

        void OnPressedCaptureOut(PointerCaptureOutEvent evt)
        {
            // O evento de um filho também passa por aqui: só vale o de quem capturamos.
            if (evt.pointerId == _pointerId && evt.target == _captor) Reset();
        }

        void OnDragMove(PointerMoveEvent evt)
        {
            if (_state != State.Dragging || evt.pointerId != _pointerId) return;

            evt.StopPropagation();
            // Com outro botão apertado, soltar o esquerdo chega como movimento, não como PointerUp.
            if ((evt.pressedButtons & LeftButtonMask) == 0) Release(evt.position);
            else if (IsShown(_source)) MoveGhost(evt.position);
            else End();
        }

        void OnDragUp(PointerUpEvent evt)
        {
            if (_state != State.Dragging || evt.pointerId != _pointerId ||
                (evt.pressedButtons & LeftButtonMask) != 0)
            {
                return;
            }

            evt.StopPropagation();
            Release(evt.position);
        }

        // Captura perdida: o arrasto acaba sem soltar em lugar nenhum.
        void OnDragCaptureOut(PointerCaptureOutEvent evt)
        {
            if (_state == State.Dragging && evt.pointerId == _pointerId) End();
        }

        void Release(Vector2 position)
        {
            bool shown = IsShown(_source);
            IPanel panel = _ghost.panel;
            object payload = _payload;
            Action<object> droppedOutside = _droppedOutside;
            // Antes de avisar a tela, que pode reconstruir tudo ou lançar.
            End();
            if (!shown || panel == null) return;

            bool overUi = false;
            for (VisualElement element = panel.Pick(position); element != null; element = element.parent)
            {
                if (element.userData is IUiDropTarget dropTarget)
                {
                    if (dropTarget.Accepts(payload)) dropTarget.Drop(payload);
                    return;
                }

                overUi |= element.ClassListContains(BlocksWorldClass);
            }

            if (!overUi) droppedOutside?.Invoke(payload);
        }

        void Abandon(VisualElement source)
        {
            if (_state == State.Idle || _source != source) return;

            if (_state == State.Dragging)
            {
                End();
                return;
            }

            VisualElement captor = _captor;
            Reset();
            if (captor != null && captor.HasPointerCapture(_pointerId)) captor.ReleasePointer(_pointerId);
        }

        // Encerra o arrasto: esconde o fantasma e solta o ponteiro.
        void End()
        {
            Reset();
            _ghost.style.display = DisplayStyle.None;
            _ghost.style.backgroundImage = StyleKeyword.Null;
            if (_ghost.HasPointerCapture(_pointerId)) _ghost.ReleasePointer(_pointerId);
        }

        void StopTracking()
        {
            if (_captor == null) return;

            _captor.UnregisterCallback<PointerMoveEvent>(OnPressedMove, TrickleDown.TrickleDown);
            _captor.UnregisterCallback<PointerUpEvent>(OnPressedUp, TrickleDown.TrickleDown);
            _captor.UnregisterCallback<PointerCaptureOutEvent>(OnPressedCaptureOut);
            _captor = null;
        }

        void Reset()
        {
            StopTracking();
            _state = State.Idle;
            _source = null;
            _begin = null;
            _payload = null;
            _droppedOutside = null;
        }

        void ShowGhost(Sprite icon, Vector2 pointer)
        {
            _ghostSize = icon != null ? icon.rect.size : Vector2.zero;
            _ghost.style.width = _ghostSize.x;
            _ghost.style.height = _ghostSize.y;
            _ghost.style.backgroundImage = icon != null ? new StyleBackground(icon) : StyleKeyword.Null;
            _ghost.style.display = DisplayStyle.Flex;
            MoveGhost(pointer);
        }

        // Centrado no cursor.
        void MoveGhost(Vector2 pointer)
        {
            Vector2 at = _ghost.parent.WorldToLocal(pointer) - _ghostSize * 0.5f;
            _ghost.style.left = at.x;
            _ghost.style.top = at.y;
        }

        void WatchPanel(VisualElement panelRoot)
        {
            _swallowClick = true;
            if (_panelRoot == panelRoot) return;

            _panelRoot?.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
            _panelRoot?.UnregisterCallback<PointerDownEvent>(OnAnyPress, TrickleDown.TrickleDown);
            _panelRoot?.UnregisterCallback<PointerCaptureEvent>(OnAnyCapture, TrickleDown.TrickleDown);
            _panelRoot = panelRoot;
            _panelRoot.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
            _panelRoot.RegisterCallback<PointerDownEvent>(OnAnyPress, TrickleDown.TrickleDown);
            _panelRoot.RegisterCallback<PointerCaptureEvent>(OnAnyCapture, TrickleDown.TrickleDown);
        }

        // Soltar depois de arrastar não é clique: o ClickEvent daquele PointerUp para na descida pelo painel, até o
        // próximo aperto.
        void OnClick(ClickEvent evt)
        {
            if (_swallowClick && evt.pointerId == _pointerId) evt.StopImmediatePropagation();
        }

        void OnAnyPress(PointerDownEvent evt)
        {
            _swallowClick = false;
            // Captura solta antes de o fantasma recebê-la: não há PointerCaptureOut, e o arrasto ficaria preso.
            if (_state == State.Dragging && !_ghost.HasPointerCapture(_pointerId)) End();
        }

        // Outro elemento tomou o ponteiro, mesmo antes de o fantasma recebê-lo (aí não há PointerCaptureOut).
        void OnAnyCapture(PointerCaptureEvent evt)
        {
            if (_state == State.Dragging && evt.pointerId == _pointerId && evt.target != _ghost) End();
        }

        // Sem display: none nela nem num ancestral.
        static bool IsShown(VisualElement element)
        {
            if (element?.panel == null) return false;

            for (; element != null; element = element.parent)
            {
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            }

            return true;
        }
    }
}
