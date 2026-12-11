using UnityEngine;

namespace Uninarok.UI
{
    // SPEC-0018 FR-5; PLAN-0018 4.3. Configuração da interface (Assets/Data/UI/UiSettings.asset).
    public sealed class UiSettings : ScriptableObject
    {
        // Altura de tela em que a interface fica a 100%.
        [Min(1)] public int ReferenceHeight = 1080;
        [Min(0.1f)] public float Multiplier = 1f;
    }
}
