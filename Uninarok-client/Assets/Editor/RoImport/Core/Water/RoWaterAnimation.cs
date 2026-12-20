using System;

namespace Uninarok.RoImport.Core.Water
{
    /// <summary>
    /// A versão em C# das duas fórmulas do shader da água (PLAN-0006 4.10, SPEC-0006 FR-31): referência dos testes e da
    /// comparação. Pura.
    /// </summary>
    public static class RoWaterAnimation
    {
        /// <summary>Quadros por tipo de água.</summary>
        public const int FrameCount = 32;

        /// <summary>O quadro da textura no instante dado: <c>floor(t · 60 / período) mod 32</c>.</summary>
        public static int Frame(float seconds, int period)
        {
            if (period <= 0) return 0;
            int tick = (int)Math.Floor(seconds * RoWaterRules.TickRate / period);
            return ((tick % FrameCount) + FrameCount) % FrameCount;
        }

        /// <summary>A fase da onda em graus: <c>(t · 60 · velocidade mod 360) − 180 + pitch · (cx + cz)</c>.</summary>
        public static float PhaseDegrees(float seconds, float speed, float pitch, float cubeX, float cubeZ)
        {
            float cycle = (seconds * RoWaterRules.TickRate * speed) % 360f;
            return cycle + RoWaterRules.PhaseOffsetDegrees + pitch * (cubeX + cubeZ);
        }

        /// <summary>O deslocamento vertical em unidades Unity: <c>sin(fase) · altura</c>.</summary>
        public static float Offset(float seconds, float speed, float pitch, float height, float cubeX, float cubeZ)
        {
            float phase = PhaseDegrees(seconds, speed, pitch, cubeX, cubeZ);
            return (float)Math.Sin(phase * Math.PI / 180.0) * height;
        }
    }
}
