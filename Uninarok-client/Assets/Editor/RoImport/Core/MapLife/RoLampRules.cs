namespace Uninarok.RoImport.Core.MapLife
{
    /// <summary>
    /// As constantes das lâmpadas do mapa (PLAN-0006 4.14, D29; FR-25, FR-26, FR-27). Esqueleto da T14.2: os valores são
    /// provisórios e entram em uso nas T14.4 (RoLit), T14.5 (RoSprite) e T14.6 (builder). Pura.
    /// Se o runtime precisar de alguma constante (por exemplo o shader global), ela passa para um tipo do runtime e esta
    /// classe aponta para ele, como em <see cref="Water.RoWaterRules.UnitTint"/> (T13.4).
    /// </summary>
    public static class RoLampRules
    {
        /// <summary>Intensidade do <c>Light</c> pontual de cada lâmpada. Valor provisório: ajustar na comparação em izlude e iz_int (T14.6).</summary>
        public const float Intensity = 1f;

        /// <summary>
        /// Peso do cosseno entre a normal e a direção da luz na soma das lâmpadas do <c>RoLit</c>: 0 ignora a normal, 1 é
        /// lambertiano puro. Valor provisório: ajustar na comparação em izlude (T14.4).
        /// </summary>
        public const float NormalWeight = Uninarok.Map.MapLamps.NormalWeight;   // o valor vive no runtime (T14.4)

        /// <summary>
        /// Força (0 a 1) do tom que a soma das lâmpadas dá ao sprite de uma unidade (FR-26). Valor provisório: ajustar na
        /// comparação em iz_int (T14.5). O valor vive no runtime, no global <c>_RoLampTintStrength</c> (<c>MapLamps</c>).
        /// </summary>
        public const float LampTintStrength = Uninarok.Map.MapLamps.LampTintStrength;
    }
}
