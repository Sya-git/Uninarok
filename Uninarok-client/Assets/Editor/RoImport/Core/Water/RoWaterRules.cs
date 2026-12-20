using System;
using Uninarok.RoImport.Core.Rsw;

namespace Uninarok.RoImport.Core.Water
{
    /// <summary>
    /// As regras de água por versão do RSW (PLAN-0006 4.10, D22, D25). Pura. Esqueleto da T11.2; a implementação é da T11.3.
    /// </summary>
    public static class RoWaterRules
    {
        /// <summary>
        /// Os valores de água do mapa, ou nada: RSW &lt; 1.3 sem água; 1.3 a 1.7 só o nível, com os padrões (tipo 0, altura 0,2,
        /// velocidade 2, pitch 50, período 3); 1.8 em diante tudo do arquivo; RSW a partir da 2.6, ou GND com zonas de água,
        /// sem água e com <paramref name="sourceUnsupported"/> verdadeiro. O nível 0 é um nível válido (D25).
        /// </summary>
        public static bool TryResolve(RoRsw rsw, bool gndHasWaterZones, out RoRswWater water, out bool sourceUnsupported) =>
            throw new NotImplementedException("T11.3");
    }
}
