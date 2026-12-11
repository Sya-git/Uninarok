using System;
using UnityEngine;

namespace Uninarok.UI
{
    // SPEC-0018 FR-1; PLAN-0018 4.1. Stub: só a assinatura de Clamp (T1.3).
    public sealed class UiWindowManager
    {
        // Mantém a janela inteira na área; se for maior, alinha no canto superior esquerdo.
        internal static Vector2 Clamp(Vector2 position, Vector2 size, Vector2 area)
        {
            throw new NotImplementedException("T1.3");
        }
    }
}
