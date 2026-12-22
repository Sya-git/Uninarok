using System;
using System.Collections.Generic;

namespace Uninarok.RoImport.Core.Water
{
    /// <summary>A chave de material da água: planos com a mesma chave dividem a malha (PLAN-0006 4.11, D27).</summary>
    public readonly struct RoWaterMaterialKey : IEquatable<RoWaterMaterialKey>
    {
        public readonly int Type;
        public readonly float WaveHeight, WaveSpeed, WavePitch;
        public readonly int Period;

        public RoWaterMaterialKey(int type, float waveHeight, float waveSpeed, float wavePitch, int period)
        {
            Type = type;
            WaveHeight = waveHeight;
            WaveSpeed = waveSpeed;
            WavePitch = wavePitch;
            Period = period;
        }

        public bool Equals(RoWaterMaterialKey o) =>
            Type == o.Type && WaveHeight == o.WaveHeight && WaveSpeed == o.WaveSpeed && WavePitch == o.WavePitch && Period == o.Period;

        public override bool Equals(object obj) => obj is RoWaterMaterialKey o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(Type, WaveHeight, WaveSpeed, WavePitch, Period);
    }

    /// <summary>Um grupo de planos de mesma chave e a malha deles.</summary>
    public sealed class RoWaterGroup
    {
        public RoWaterMaterialKey Key;
        public RoWaterMeshData Mesh = new RoWaterMeshData();
    }

    /// <summary>O resultado de <c>RoWaterMesh.BuildSet</c>: um grupo por chave de material, vazio sem cubo na regra.</summary>
    public sealed class RoWaterMeshSet
    {
        public IReadOnlyList<RoWaterGroup> Groups = Array.Empty<RoWaterGroup>();
    }
}
