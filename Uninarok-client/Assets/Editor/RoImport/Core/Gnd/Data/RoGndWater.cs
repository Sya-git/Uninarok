using System;

namespace Uninarok.RoImport.Core.Gnd
{
    /// <summary>
    /// Os blocos de água do GND 1.8 e 1.9 como o GRF os lê (<c>Gnd.Water</c>), em espaço Ragnarok, sem conversão
    /// (PLAN-0006 4.11, D26). A divisão é a grade de zonas; as zonas seguem a ordem do arquivo.
    /// </summary>
    public sealed class RoGndWater
    {
        public int SplitWidth, SplitHeight;
        public RoGndWaterZone[] Zones = Array.Empty<RoGndWaterZone>();
    }

    /// <summary>Uma zona de água do GND, valores brutos (nível e altura da onda em unidades Ragnarok).</summary>
    public readonly struct RoGndWaterZone
    {
        public readonly float Level;
        public readonly int Type;
        public readonly float WaveHeight, WaveSpeed, WavePitch;
        /// <summary>Período da troca de quadro da textura, em quadros de 60 Hz.</summary>
        public readonly int TextureCycling;

        public RoGndWaterZone(float level, int type, float waveHeight, float waveSpeed, float wavePitch, int textureCycling)
        {
            Level = level;
            Type = type;
            WaveHeight = waveHeight;
            WaveSpeed = waveSpeed;
            WavePitch = wavePitch;
            TextureCycling = textureCycling;
        }
    }
}
