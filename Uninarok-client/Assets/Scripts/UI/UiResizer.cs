using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0026 FR-3; PLAN-0026 4.5, D9. Redimensiona em passos de uma célula pela alça no canto inferior direito.
    // Stub da T4.1: o comportamento é da T4.2.
    public sealed class UiResizer : PointerManipulator
    {
        public UiResizer(Vector2 cell, Vector2Int min, Vector2Int max, Func<Vector2Int> current, Action<Vector2Int> resized) =>
            throw new NotImplementedException("T4.2");

        internal static Vector2Int Steps(Vector2Int start, Vector2 delta, Vector2 cell, Vector2Int min, Vector2Int max) =>
            throw new NotImplementedException("T4.2");

        protected override void RegisterCallbacksOnTarget() => throw new NotImplementedException("T4.2");

        protected override void UnregisterCallbacksFromTarget() => throw new NotImplementedException("T4.2");
    }
}
