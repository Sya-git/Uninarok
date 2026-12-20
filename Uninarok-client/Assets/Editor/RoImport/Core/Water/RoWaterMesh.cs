using System;
using UnityEngine;
using Uninarok.Map;
using Uninarok.RoImport.Core.Gnd;

namespace Uninarok.RoImport.Core.Water
{
    /// <summary>A malha da água como vetores simples: espaço Unity, uma malha por mapa (PLAN-0006 4.10).</summary>
    public sealed class RoWaterMeshData
    {
        public Vector3[] Positions = Array.Empty<Vector3>();
        /// <summary>UV contínua <c>cubo / 5</c>: a textura em modo Repeat repete a cada 5 cubos.</summary>
        public Vector2[] Uvs = Array.Empty<Vector2>();
        public int[] Triangles = Array.Empty<int>();
        public int QuadCount;
    }

    /// <summary>
    /// A superfície da água a partir do terreno e dos settings (PLAN-0006 4.10, SPEC-0006 FR-14). Pura. Esqueleto da T11.2;
    /// a implementação é da T11.4.
    /// </summary>
    public static class RoWaterMesh
    {
        /// <summary>Cubos por repetição da textura (UV = cubo / 5).</summary>
        public const float CubesPerTexture = 5f;

        public static RoWaterMeshData Build(RoGnd gnd, MapSettings settings) =>
            throw new NotImplementedException("T11.4");
    }
}
