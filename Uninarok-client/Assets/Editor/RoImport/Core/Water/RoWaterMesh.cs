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
        /// O caso de um plano (o escalar do RSW): mapa sem água (<see cref="MapSettings.WaterAnimPeriod"/> 0) ou sem cubo
        /// que passe na regra dá malha vazia. Ignora os planos do GND; para eles use <see cref="BuildSet"/>.
        /// </summary>
        public static RoWaterMeshData Build(RoGnd gnd, MapSettings settings)
        {
            var groups = BuildGroups(gnd, settings, scalarOnly: true);
            return groups.Count == 0 ? new RoWaterMeshData() : groups[0].Mesh;
        }

        /// <summary>
        /// A malha por plano (PLAN-0006 4.11, D27): cada cubo no plano da célula da grade onde cai, planos de mesma chave de
        /// material dividem a malha, vértices compartilhados só dentro do mesmo plano, sem quad nem parede na divisa.
        /// Um grupo por chave, na ordem do primeiro plano que a usa; sem cubo na regra, o conjunto é vazio.
        /// </summary>
        public static RoWaterMeshSet BuildSet(RoGnd gnd, MapSettings settings)
            => new RoWaterMeshSet { Groups = BuildGroups(gnd, settings, scalarOnly: false) };

        static System.Collections.Generic.List<RoWaterGroup> BuildGroups(RoGnd gnd, MapSettings settings, bool scalarOnly)
        {
            var result = new System.Collections.Generic.List<RoWaterGroup>();
            int w = gnd.Width, h = gnd.Height;
            if (w <= 0 || h <= 0) return result;

            // O plano único do RSW: os campos escalares, só com período de troca (0 é mapa sem água).
            var zones = scalarOnly || settings.WaterZones.Length == 0
                ? (settings.WaterAnimPeriod == 0 ? Array.Empty<MapWaterZone>() : new[]
                {
                    new MapWaterZone
                    {
                        Level = settings.WaterLevel, Type = settings.WaterType, WaveHeight = settings.WaveHeight,
                        WaveSpeed = settings.WaveSpeed, WavePitch = settings.WavePitch, AnimPeriod = settings.WaterAnimPeriod,
                    },
                })
                : settings.WaterZones;
            bool grid = zones.Length > 1 || (!scalarOnly && settings.WaterZones.Length > 0);
            if (zones.Length == 0) return result;
            int planeCount = zones.Length;

            // Por cubo: o plano a que pertence, ou -1 se não passa na regra. A regra é do espaço Ragnarok (altura > nível − onda,
            // Y para baixo); em unidades Unity (y = -h * escala) vira y < nível + onda, sem converter de volta.
            var planeOf = new int[w * h];
            var zoneOfPlane = new MapWaterZone[planeCount];
            var hasZone = new bool[planeCount];
            for (int row = 0; row < h; row++)
            for (int col = 0; col < w; col++)
            {
                int slot = row * w + col;
                planeOf[slot] = -1;
                var cube = gnd.CubeAt(col, row);
                if (cube.TileUp < 0) continue;

                int plane = 0;
                if (grid)
                {
                    plane = MapWaterZones.IndexOf(col, row, w, h, settings.WaterSplitWidth, settings.WaterSplitHeight);
                    if ((uint)plane >= (uint)zones.Length) continue;
                }
                var zone = zones[plane];

                float limit = zone.Level + zone.WaveHeight;
                if (!(Under(cube.H00, limit) || Under(cube.H10, limit) || Under(cube.H01, limit) || Under(cube.H11, limit))) continue;
                planeOf[slot] = plane;
                zoneOfPlane[plane] = zone;
                hasZone[plane] = true;
            }

            // Um grupo por chave de material, na ordem dos planos.
            var groupOfPlane = new int[planeCount];
            var keys = new System.Collections.Generic.List<RoWaterMaterialKey>();
            for (int plane = 0; plane < planeCount; plane++)
            {
                groupOfPlane[plane] = -1;
                if (!hasZone[plane]) continue;
                var z = zoneOfPlane[plane];
                var key = new RoWaterMaterialKey(z.Type, z.WaveHeight, z.WaveSpeed, z.WavePitch, z.AnimPeriod);
                int g = keys.IndexOf(key);
                if (g < 0)
                {
                    g = keys.Count;
                    keys.Add(key);
                }
                groupOfPlane[plane] = g;
            }

            var space = new RoMapSpace(w, h, gnd.Zoom);
            for (int g = 0; g < keys.Count; g++)
                result.Add(new RoWaterGroup { Key = keys[g], Mesh = BuildGroupMesh(space, w, h, planeOf, zoneOfPlane, groupOfPlane, g) });
            return result;
        }

        // Os quads dos cubos de um grupo; um vértice por canto de grade e por plano (o mesmo canto serve a até quatro quads do plano).
        static RoWaterMeshData BuildGroupMesh(RoMapSpace space, int w, int h, int[] planeOf, MapWaterZone[] zoneOfPlane, int[] groupOfPlane, int group)
        {
            int quads = 0;
            for (int i = 0; i < planeOf.Length; i++)
                if (planeOf[i] >= 0 && groupOfPlane[planeOf[i]] == group) quads++;

            var corners = new int[zoneOfPlane.Length][];
            var positions = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new int[quads * 6];

            int Vertex(int plane, int c, int r)
            {
                var table = corners[plane];
                if (table == null)
                {
                    table = corners[plane] = new int[(w + 1) * (h + 1)];
                    Array.Fill(table, -1);
                }
                int slot = r * (w + 1) + c;
                if (table[slot] >= 0) return table[slot];
                var p = space.CornerUnity(c, r, 0f);
                positions.Add(new Vector3(p.x, zoneOfPlane[plane].Level, p.z));
                uvs.Add(new Vector2(c / CubesPerTexture, r / CubesPerTexture));
                return table[slot] = positions.Count - 1;
            }

            int t = 0;
            for (int row = 0; row < h; row++)
            for (int col = 0; col < w; col++)
            {
                int plane = planeOf[row * w + col];
                if (plane < 0 || groupOfPlane[plane] != group) continue;
                int a = Vertex(plane, col, row), b = Vertex(plane, col, row + 1), c = Vertex(plane, col + 1, row + 1), d = Vertex(plane, col + 1, row);
                // Sentido horário do Unity, de frente para cima (normal +Y).
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = d;
            }

            return new RoWaterMeshData { Positions = positions.ToArray(), Uvs = uvs.ToArray(), Triangles = triangles, QuadCount = quads };
        }

        // Altura Ragnarok h (Y para baixo) em Unity: y = -h * escala; qualifica se y < limite.
        static bool Under(float roHeight, float unityLimit) => -roHeight * Core.Space.RoUnits.Scale < unityLimit;
    }
}
