using UnityEngine;

namespace Uninarok.UI
{
    // SPEC-0018 FR-5; PLAN-0018 4.3. Escala da interface pela altura da tela.
    public static class UiScale
    {
        // max(1, alturaDaTela / referência) * multiplicador
        public static float For(int screenHeight, int referenceHeight, float multiplier)
        {
            return Mathf.Max(1f, (float)screenHeight / referenceHeight) * multiplier;
        }
    }
}
