using System;
using Uninarok.RoImport.Core.Rsw;

namespace Uninarok.RoImport.Core.Water
{
    /// <summary>
    /// As regras de água por versão do RSW (PLAN-0006 4.10, D22, D25). Pura. 
    /// </summary>
    public static class RoWaterRules
    {
        /// <summary>
        /// Os valores de água do mapa, ou nada: RSW &lt; 1.3 sem água; 1.3 a 1.7 só o nível, com os padrões (tipo 0, altura 0,2,
        /// velocidade 2, pitch 50, período 3); 1.8 em diante tudo do arquivo; RSW a partir da 2.6, ou GND com zonas de água,
        /// sem água e com <paramref name="sourceUnsupported"/> verdadeiro. O nível 0 é um nível válido (D25).
        /// </summary>
        public static bool TryResolve(RoRsw rsw, bool gndHasWaterZones, out RoRswWater water, out bool sourceUnsupported)
        {
            water = default;
            sourceUnsupported = false;
            int version = rsw.VersionMajor * 100 + rsw.VersionMinor;   // 1.3 -> 103; 2.6 -> 206

            if (version >= 206 || gndHasWaterZones)
            {
                sourceUnsupported = true;
                return false;
            }

            if (version < 103) return false;

            var file = rsw.Water;
            if (version < 108)
            {
                water = new RoRswWater(file.Level, DefaultType, DefaultWaveHeight, DefaultWaveSpeed, DefaultWavePitch, DefaultPeriod);
                return true;
            }

            // O período existe no arquivo a partir da 1.9; na 1.8 vale o padrão.
            int period = version >= 109 ? file.TextureCycling : DefaultPeriod;
            water = new RoRswWater(file.Level, file.Type, file.WaveHeight, file.WaveSpeed, file.WavePitch, period);
            return true;
        }

        /// <summary>
        /// A fonte da água do mapa (PLAN-0006 4.11, D26): RSW anterior à 2.6 usa o RSW pelas regras de versão; a partir da 2.6
        /// os planos são as zonas do GND e o nível do RSW é ignorado; sem GND, sem bloco ou sem zonas: plano vazio e
        /// <paramref name="issue"/> = <see cref="Results.RoIssueCode.WaterSourceMissing"/>.
        /// </summary>
        public static RoWaterPlan Resolve(RoRsw rsw, Gnd.RoGnd gnd, out Results.RoIssueCode? issue)
            => throw new NotImplementedException("pending T12.5");

        /// <summary>Taxa em que o cliente original avança o tempo da água (quadros por segundo).</summary>
        public const float TickRate = 60f;

        /// <summary>Constante de fase da onda, em graus (ajustável pela comparação da T11.8).</summary>
        public const float PhaseOffsetDegrees = -180f;

        /// <summary>Opacidade da água transparente (ajustável pela comparação da T11.8); os tipos 4 e 6 são opacos.</summary>
        public const float Opacity = 0.6f;

        /// <summary>Os tipos de água opacos (4 e 6).</summary>
        public static bool IsOpaqueType(int type) => type == 4 || type == 6;

        const int DefaultType = 0, DefaultPeriod = 3;
        const float DefaultWaveHeight = 0.2f, DefaultWaveSpeed = 2f, DefaultWavePitch = 50f;
    }
}
