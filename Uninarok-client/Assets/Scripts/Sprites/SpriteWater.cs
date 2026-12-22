using UnityEngine;

namespace Uninarok.Sprites
{
    /// <summary>
    /// A água na unidade (SPEC-0006 FR-15, PLAN-0006 4.13): as propriedades do <c>RoSprite.shader</c> e a tinta com que a
    /// parte submersa do sprite é tingida. Valores provisórios, ajustados na comparação em izlude.
    /// </summary>
    public static class SpriteWater
    {
        public static readonly int LevelId = Shader.PropertyToID("_WaterLevel");
        public static readonly int TintId = Shader.PropertyToID("_WaterTint");
        public static readonly int StrengthId = Shader.PropertyToID("_WaterStrength");

        /// <summary>O padrão de <c>_WaterLevel</c> no shader: abaixo de qualquer terreno, sem água.</summary>
        public const float NoWater = -1e6f;

        /// <summary>Cor com que a água tinge a parte submersa de uma unidade.</summary>
        public static readonly Color UnitTint = new Color(0.55f, 0.75f, 1f, 1f);

        /// <summary>Força (0 a 1) do tingimento da parte submersa de uma unidade.</summary>
        public const float UnitTintStrength = 0.6f;
    }
}
