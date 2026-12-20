using System;

namespace Uninarok.RoImport.Core.Water
{
    /// <summary>
    /// A versão em C# das duas fórmulas do shader da água (PLAN-0006 4.10, SPEC-0006 FR-31): referência dos testes e da
    /// comparação. Pura. Esqueleto da T11.2; a implementação é da T11.4.
    /// </summary>
    public static class RoWaterAnimation
    {
        /// <summary>Quadros por tipo de água.</summary>
        public const int FrameCount = 32;

        /// <summary>O quadro da textura no instante dado: <c>floor(t · 60 / período) mod 32</c>.</summary>
        public static int Frame(float seconds, int period) => throw new NotImplementedException("T11.4");

        /// <summary>A fase da onda em graus: <c>(t · 60 · velocidade mod 360) − 180 + pitch · (cx + cz)</c>.</summary>
        public static float PhaseDegrees(float seconds, float speed, float pitch, float cubeX, float cubeZ) =>
            throw new NotImplementedException("T11.4");

        /// <summary>O deslocamento vertical em unidades Unity: <c>sin(fase) · altura</c>.</summary>
        public static float Offset(float seconds, float speed, float pitch, float height, float cubeX, float cubeZ) =>
            throw new NotImplementedException("T11.4");
    }
}
