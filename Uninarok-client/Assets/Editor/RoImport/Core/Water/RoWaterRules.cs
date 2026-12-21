using System;
using UnityEngine;
using Uninarok.Map;
using Uninarok.RoImport.Core.Rsw;
using Uninarok.RoImport.Core.Space;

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
        {
            issue = null;
            var plan = new RoWaterPlan();

            if (UsesGndZones(rsw))
            {
                var block = gnd?.Water;
                if (block == null || block.Zones == null || block.Zones.Length == 0)
                {
                    issue = Results.RoIssueCode.WaterSourceMissing;
                    return plan;
                }

                // Nível e altura da onda no espaço Unity, pela mesma conversão do terreno (Y invertido, 10 unidades por unidade Unity).
                var zones = new MapWaterZone[block.Zones.Length];
                for (int i = 0; i < zones.Length; i++)
                {
                    var z = block.Zones[i];
                    zones[i] = new MapWaterZone
                    {
                        Level = RoSpace.Point(new Vector3(0f, z.Level, 0f)).y,
                        Type = z.Type,
                        WaveHeight = z.WaveHeight * RoUnits.Scale,
                        WaveSpeed = z.WaveSpeed,
                        WavePitch = z.WavePitch,
                        AnimPeriod = z.TextureCycling
                    };
                }
                plan.SplitWidth = Math.Max(1, block.SplitWidth);
                plan.SplitHeight = Math.Max(1, block.SplitHeight);
                plan.Zones = zones;
                return plan;
            }

            // RSW anterior à 2.6: um plano do RSW, pelas regras de versão (o GND não conta).
            if (TryResolve(rsw, false, out var water, out _))
            {
                plan.Zones = new[]
                {
                    new MapWaterZone
                    {
                        Level = RoSpace.Point(new Vector3(0f, water.Level, 0f)).y,
                        Type = water.Type,
                        WaveHeight = water.WaveHeight * RoUnits.Scale,
                        WaveSpeed = water.WaveSpeed,
                        WavePitch = water.WavePitch,
                        AnimPeriod = water.TextureCycling
                    }
                };
            }
            return plan;
        }

        /// <summary>A primeira versão do RSW (major * 100 + minor) cuja água está no GND e não no RSW.</summary>
        public const int FirstGndWaterVersion = 206;

        /// <summary>Verdadeiro quando a água do mapa vem das zonas do GND: RSW 2.6 ou posterior (D26).</summary>
        public static bool UsesGndZones(RoRsw rsw) => rsw.VersionMajor * 100 + rsw.VersionMinor >= FirstGndWaterVersion;

        /// <summary>Taxa em que o cliente original avança o tempo da água (quadros por segundo).</summary>
        public const float TickRate = 60f;

        /// <summary>Constante de fase da onda, em graus (ajustável pela comparação da T11.8).</summary>
        public const float PhaseOffsetDegrees = -180f;

        /// <summary>Opacidade da água transparente (ajustável pela comparação da T11.8); os tipos 4 e 6 são opacos.</summary>
        public const float Opacity = 0.6f;

        /// <summary>Cor com que a água tinge a parte submersa de uma unidade (PLAN-0006 4.13, FR-15). Valor provisório: ajustar na T13.3.</summary>
        public static readonly Color UnitTint = Uninarok.Sprites.SpriteWater.UnitTint;   // o valor vive no runtime (T13.4)

        /// <summary>Força (0 a 1) do tingimento da parte submersa de uma unidade (PLAN-0006 4.13, FR-15). Valor provisório: ajustar na T13.3.</summary>
        public const float UnitTintStrength = Uninarok.Sprites.SpriteWater.UnitTintStrength;

        /// <summary>Os tipos de água opacos (4 e 6).</summary>
        public static bool IsOpaqueType(int type) => type == 4 || type == 6;

        const int DefaultType = 0, DefaultPeriod = 3;
        const float DefaultWaveHeight = 0.2f, DefaultWaveSpeed = 2f, DefaultWavePitch = 50f;
    }
}
