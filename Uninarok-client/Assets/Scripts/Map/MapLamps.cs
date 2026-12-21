using UnityEngine;

namespace Uninarok.Map
{
    /// <summary>
    /// Os globais de shader das lâmpadas do mapa (SPEC-0006 FR-25, FR-27, PLAN-0006 4.14, D29): <c>_RoLampsOn</c> liga e
    /// desliga a soma das lâmpadas no <c>Uninarok/RoLit</c> e <c>_RoLampNormalWeight</c> é o peso do cosseno da normal.
    /// Um global de shader nunca definido vale 0, então o padrão (lâmpadas ligadas) é escrito aqui, uma vez, ao carregar o
    /// editor e antes da primeira cena do jogo; quem desliga as lâmpadas (<c>MapLampSwitch</c>, T14.7) usa <see cref="SetOn"/>.
    /// </summary>
    public static class MapLamps
    {
        public static readonly int OnId = Shader.PropertyToID("_RoLampsOn");
        public static readonly int NormalWeightId = Shader.PropertyToID("_RoLampNormalWeight");

        /// <summary>Peso do cosseno entre a normal e a direção da lâmpada: 0 ignora a normal, 1 é lambertiano puro. Provisório (T14.4).</summary>
        public const float NormalWeight = 0.5f;

        public static readonly int TintStrengthId = Shader.PropertyToID("_RoLampTintStrength");

        /// <summary>Força (0 a 1) do tom que a soma das lâmpadas dá ao sprite de uma unidade, no <c>Uninarok/RoSprite</c> (FR-26). Provisório (T14.5).</summary>
        public const float LampTintStrength = 1f;

        /// <summary>Liga ou desliga a soma das lâmpadas em todos os materiais <c>RoLit</c>.</summary>
        public static void SetOn(bool on) => Shader.SetGlobalFloat(OnId, on ? 1f : 0f);

        /// <summary>Escreve o padrão: lâmpadas ligadas e o peso da normal.</summary>
        public static void ApplyDefaults()
        {
            SetOn(true);
            Shader.SetGlobalFloat(NormalWeightId, NormalWeight);
            Shader.SetGlobalFloat(TintStrengthId, LampTintStrength);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InitializeAtRuntime() => ApplyDefaults();

#if UNITY_EDITOR
        // No editor (fora do Play Mode, nas cenas abertas e nos testes) o global também precisa do padrão.
        [UnityEditor.InitializeOnLoadMethod]
        static void InitializeInEditor() => ApplyDefaults();
#endif
    }
}
