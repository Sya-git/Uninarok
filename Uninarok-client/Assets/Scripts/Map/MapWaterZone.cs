using System;

namespace Uninarok.Map
{
    /// <summary>
    /// Um plano de água do mapa, em unidades Unity (PLAN-0006 4.11, FR-33): o nível é a altura no mundo (Y para cima), a
    /// altura da onda em unidades Unity; velocidade e pitch como armazenados.
    /// </summary>
    [Serializable]
    public struct MapWaterZone
    {
        public float Level;
        public int Type;
        public float WaveHeight, WaveSpeed, WavePitch;
        /// <summary>Período da troca de quadro da textura, em quadros de 60 Hz.</summary>
        public int AnimPeriod;
    }

    /// <summary>Cubo para plano de água (PLAN-0006 4.11): a mesma função serve ao importador, à malha e ao runtime.</summary>
    public static class MapWaterZones
    {
        /// <summary>
        /// O índice do plano do cubo (<paramref name="col"/>, <paramref name="row"/>) numa grade de
        /// <paramref name="splitW"/> por <paramref name="splitH"/> sobre um mapa de <paramref name="width"/> por
        /// <paramref name="height"/> cubos: <c>zy * splitW + zx</c>, com <c>zx = min(splitW-1, col*splitW/width)</c> e
        /// <c>zy = min(splitH-1, row*splitH/height)</c> (divisão inteira).
        /// </summary>
        public static int IndexOf(int col, int row, int width, int height, int splitW, int splitH)
        {
            int zx = Math.Min(splitW - 1, col * splitW / width);
            int zy = Math.Min(splitH - 1, row * splitH / height);
            return zy * splitW + zx;
        }
    }
}
