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
    /// A superfície da água a partir do terreno e dos settings (PLAN-0006 4.10, SPEC-0006 FR-14). Pura: um quad por cubo
    /// com topo texturizado e algum canto abaixo de <c>nível − altura da onda</c>, vértices compartilhados na altura do nível.
    /// </summary>
    public static class RoWaterMesh
    {
        /// <summary>Cubos por repetição da textura (UV = cubo / 5).</summary>
        public const float CubesPerTexture = 5f;

        /// <summary>
        /// Mapa sem água (<see cref="MapSettings.WaterAnimPeriod"/> 0) ou sem cubo que passe na regra: malha vazia.
        /// </summary>
        public static RoWaterMeshData Build(RoGnd gnd, MapSettings settings)
        {
            var mesh = new RoWaterMeshData();
            if (settings.WaterAnimPeriod == 0 || gnd.Width <= 0 || gnd.Height <= 0) return mesh;

            // A regra é do espaço Ragnarok (altura > nível − onda, Y para baixo). Em unidades Unity (y = -h * escala) ela
            // vira y < WaterLevel + WaveHeight, o que evita converter de volta e perder precisão.
            float limit = settings.WaterLevel + settings.WaveHeight;
            int w = gnd.Width, h = gnd.Height;

            var qualifies = new bool[w * h];
            int quads = 0;
            for (int row = 0; row < h; row++)
            for (int col = 0; col < w; col++)
            {
                var cube = gnd.CubeAt(col, row);
                if (cube.TileUp < 0) continue;
                if (Under(cube.H00, limit) || Under(cube.H10, limit) || Under(cube.H01, limit) || Under(cube.H11, limit))
                {
                    qualifies[row * w + col] = true;
                    quads++;
                }
            }
            if (quads == 0) return mesh;

            // Um vértice por canto de grade usado; o mesmo canto serve a até quatro quads.
            var space = new RoMapSpace(w, h, gnd.Zoom);
            var corner = new int[(w + 1) * (h + 1)];
            Array.Fill(corner, -1);
            var positions = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new int[quads * 6];

            int Vertex(int c, int r)
            {
                int slot = r * (w + 1) + c;
                if (corner[slot] >= 0) return corner[slot];
                var p = space.CornerUnity(c, r, 0f);
                positions.Add(new Vector3(p.x, settings.WaterLevel, p.z));
                uvs.Add(new Vector2(c / CubesPerTexture, r / CubesPerTexture));
                return corner[slot] = positions.Count - 1;
            }

            int t = 0;
            for (int row = 0; row < h; row++)
            for (int col = 0; col < w; col++)
            {
                if (!qualifies[row * w + col]) continue;
                int a = Vertex(col, row), b = Vertex(col, row + 1), c = Vertex(col + 1, row + 1), d = Vertex(col + 1, row);
                // Sentido horário do Unity, de frente para cima (normal +Y).
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = d;
            }

            mesh.Positions = positions.ToArray();
            mesh.Uvs = uvs.ToArray();
            mesh.Triangles = triangles;
            mesh.QuadCount = quads;
            return mesh;
        }

        /// <summary>
        /// A malha por plano (PLAN-0006 4.11, D27): cada cubo no plano da célula da grade onde cai, planos de mesma chave de
        /// material dividem a malha, vértices compartilhados só dentro do mesmo plano, sem quad nem parede na divisa.
        /// </summary>
        public static RoWaterMeshSet BuildSet(RoGnd gnd, MapSettings settings)
            => throw new NotImplementedException("pending T12.6");

        // Altura Ragnarok h (Y para baixo) em Unity: y = -h * escala; qualifica se y < limite.
        static bool Under(float roHeight, float unityLimit) => -roHeight * Core.Space.RoUnits.Scale < unityLimit;
    }
}
