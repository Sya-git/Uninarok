using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0018 FR-1, FR-3; PLAN-0018 4.1. Dono das janelas de uma camada. A ordem na tela é a ordem dos filhos da camada.
    public sealed class UiWindowManager
    {
        readonly VisualElement _layer;
        readonly IWindowPositionStore _store;
        readonly List<UiWindow> _windows = new List<UiWindow>();

        // A camada cobre a área em que as janelas podem ficar.
        public UiWindowManager(VisualElement layer, IWindowPositionStore store)
        {
            _layer = layer ?? throw new ArgumentNullException(nameof(layer));
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        // X, Esc, Close e CloseAll
        public event Action<UiWindow> Closed;

        // A janela entra fechada. A posição guardada vale mais que a padrão.
        public void Add(UiWindow window, Vector2 defaultPosition)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));
            foreach (UiWindow other in _windows)
            {
                if (other.Id == window.Id) throw new ArgumentException("Id de janela repetido: " + window.Id, nameof(window));
            }

            window.AttachMover(new UiDragMover(window, window.Id, _store, defaultPosition));
            window.CloseRequested += Close;
            _windows.Add(window);
            _layer.Add(window);
        }

        // Abre (se preciso) e traz para a frente.
        public void Open(UiWindow window)
        {
            if (!_windows.Contains(window)) throw new ArgumentException("Janela não adicionada.", nameof(window));

            window.SetOpen(true);
            window.BringToFront();
        }

        public void Close(UiWindow window)
        {
            if (window == null || !window.IsOpen) return;

            window.SetOpen(false);
            Closed?.Invoke(window);
        }

        // false: nenhuma aberta
        public bool CloseFront()
        {
            for (int i = _layer.childCount - 1; i >= 0; i--)
            {
                if (_layer[i] is UiWindow window && window.IsOpen && _windows.Contains(window))
                {
                    Close(window);
                    return true;
                }
            }

            return false;
        }

        public void CloseAll()
        {
            // Pela lista, e não pela ordem na tela: um assinante de Closed pode reordenar a camada.
            for (int i = 0; i < _windows.Count; i++) Close(_windows[i]);
        }

        // Mantém a janela inteira na área; se for maior, alinha no canto superior esquerdo.
        internal static Vector2 Clamp(Vector2 position, Vector2 size, Vector2 area)
        {
            return new Vector2(
                Mathf.Max(0f, Mathf.Min(position.x, area.x - size.x)),
                Mathf.Max(0f, Mathf.Min(position.y, area.y - size.y)));
        }
    }
}
