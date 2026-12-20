using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Map;
using Uninarok.RoImport.Core.Gnd;
using Uninarok.RoImport.Core.Rsw;
using Uninarok.RoImport.Core.Water;
using Uninarok.RoImport.Tests.Gnd;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T11.2 (FR-14): a malha da água, um quad por cubo com topo e algum canto abaixo de (nível - altura da onda).
    // Alturas em unidades Ragnarok, Y para baixo: altura maior é terreno mais fundo. Nível 0, onda 2: o limiar é -2.
    public class RoWaterMeshTests
    {
        const float Eps = 1e-5f;

        static MapSettings Settings(float level = 0f, float waveHeight = 2f)
        {
            var rsw = new RoRsw { VersionMajor = 2, VersionMinor = 1, Water = new RoRswWater(level, 0, waveHeight, 2f, 50f, 3) };
            return RoMapSettingsBuilder.Build(rsw, 4, 4, 10f, "1.7", "1.2");
        }

        [Test]
        public void ACubeBelowTheLevel_GetsOneQuad()
        {
            var gnd = GndTestMaps.Build(2, 2, (c, r, dx, dz) => 5f);

            var mesh = RoWaterMesh.Build(gnd, Settings());

            Assert.AreEqual(4, mesh.QuadCount);
            Assert.AreEqual(6 * 4, mesh.Triangles.Length);
        }

        [Test]
        public void ACubeWithOnlyOneCornerBelowTheThreshold_GetsAQuad()
        {
            var gnd = GndTestMaps.Build(3, 3, (c, r, dx, dz) => c == 1 && r == 1 && dx == 1 && dz == 1 ? -1f : -10f);

            var mesh = RoWaterMesh.Build(gnd, Settings());

            Assert.AreEqual(1, mesh.QuadCount, "only the cube (1, 1) has a corner below -2");
        }

        [Test]
        public void ACubeAboveTheThreshold_IsLeftOut()
        {
            var gnd = GndTestMaps.Flat(3, 3);   // altura 0 > -2: passa
            var high = GndTestMaps.Build(3, 3, (c, r, dx, dz) => -3f);

            Assert.AreEqual(9, RoWaterMesh.Build(gnd, Settings()).QuadCount);
            Assert.AreEqual(0, RoWaterMesh.Build(high, Settings()).QuadCount, "every corner is at or above level - wave height");
        }

        [Test]
        public void TheThreshold_IsStrict()
        {
            var gnd = GndTestMaps.Build(2, 2, (c, r, dx, dz) => -2f);

            Assert.AreEqual(0, RoWaterMesh.Build(gnd, Settings()).QuadCount, "a corner exactly at level - height does not qualify");
        }

        [Test]
        public void ALevelOfZero_IsAValidLevel_D25()
        {
            var gnd = GndTestMaps.Flat(2, 2);

            Assert.AreEqual(4, RoWaterMesh.Build(gnd, Settings(level: 0f)).QuadCount);
        }

        [Test]
        public void ACubeWithoutATopTile_IsLeftOut()
        {
            var gnd = GndTestMaps.Build(3, 3, (c, r, dx, dz) => 5f, hasTop: (c, r) => c != 1 || r != 1);

            Assert.AreEqual(8, RoWaterMesh.Build(gnd, Settings()).QuadCount);
        }

        [Test]
        public void NoQualifyingCube_GivesAnEmptyMesh()
        {
            var gnd = GndTestMaps.Build(2, 2, (c, r, dx, dz) => -50f);

            var mesh = RoWaterMesh.Build(gnd, Settings());

            Assert.AreEqual(0, mesh.QuadCount);
            Assert.AreEqual(0, mesh.Positions.Length);
            Assert.AreEqual(0, mesh.Triangles.Length);
        }

        [Test]
        public void NeighbouringQuads_ShareTheirVertices()
        {
            var gnd = GndTestMaps.Build(3, 2, (c, r, dx, dz) => 5f);

            var mesh = RoWaterMesh.Build(gnd, Settings());

            Assert.AreEqual(6, mesh.QuadCount);
            Assert.AreEqual(4 * 3, mesh.Positions.Length, "(3 + 1) x (2 + 1) corners, not 4 per quad");
            Assert.AreEqual(mesh.Positions.Length, mesh.Positions.Distinct().Count(), "no duplicated vertex");
            Assert.AreEqual(mesh.Positions.Length, mesh.Uvs.Length);
        }

        [Test]
        public void EveryVertex_IsAtTheConvertedLevel()
        {
            var gnd = GndTestMaps.Build(2, 2, (c, r, dx, dz) => 5f);
            var settings = Settings(level: 12f);

            var mesh = RoWaterMesh.Build(gnd, settings);

            Assert.AreEqual(-1.2f, settings.WaterLevel, Eps);
            foreach (var p in mesh.Positions) Assert.AreEqual(settings.WaterLevel, p.y, Eps);
        }

        [Test]
        public void TheUv_IsTheCubeDividedByFive()
        {
            var gnd = GndTestMaps.Build(7, 7, (c, r, dx, dz) => 5f);

            var mesh = RoWaterMesh.Build(gnd, Settings());

            for (int i = 0; i < mesh.Positions.Length; i++)
            {
                // um cubo de zoom 10 tem uma unidade Unity de largura: coluna = x, linha = z
                var p = mesh.Positions[i];
                Assert.AreEqual(p.x / 5f, mesh.Uvs[i].x, Eps, $"u of vertex {i}");
                Assert.AreEqual(p.z / 5f, mesh.Uvs[i].y, Eps, $"v of vertex {i}");
            }
        }

        [Test]
        public void TheTriangles_FaceUp()
        {
            var gnd = GndTestMaps.Build(2, 2, (c, r, dx, dz) => 5f);

            var mesh = RoWaterMesh.Build(gnd, Settings());

            for (int i = 0; i < mesh.Triangles.Length; i += 3)
            {
                var a = mesh.Positions[mesh.Triangles[i]];
                var b = mesh.Positions[mesh.Triangles[i + 1]];
                var c = mesh.Positions[mesh.Triangles[i + 2]];
                Assert.Greater(Vector3.Cross(b - a, c - a).y, 0f, $"triangle {i / 3} faces up (Unity winding is clockwise)");
            }
        }

        [Test]
        public void EveryIndex_IsInRange()
        {
            var gnd = GndTestMaps.Build(4, 3, (c, r, dx, dz) => 5f, hasTop: (c, r) => (c + r) % 2 == 0);

            var mesh = RoWaterMesh.Build(gnd, Settings());

            Assert.IsTrue(mesh.Triangles.All(i => i >= 0 && i < mesh.Positions.Length));
        }

        // TASKS-0006 T12.2 (FR-33, FR-14, PLAN-0006 4.11, D27): a malha por plano. Ignorados até a T12.6.
        const string Pending = "pending T12.6";

        static MapWaterZone Zone(float level, int type = 10, float waveHeight = 0.1f) =>
            new MapWaterZone { Level = level, Type = type, WaveHeight = waveHeight, WaveSpeed = 1f, WavePitch = 50f, AnimPeriod = 3 };

        // Mapa de RSW 2.6: o RSW não tem água; os planos vêm do GND, divididos em splitW por splitH.
        static MapSettings Grid(RoGnd gnd, int splitW, int splitH, params MapWaterZone[] zones)
        {
            var rsw = new RoRsw { VersionMajor = 2, VersionMinor = 6, Water = new RoRswWater(0f, 0, 0f, 0f, 0f, 0) };
            var settings = RoMapSettingsBuilder.Build(rsw, gnd.Width, gnd.Height, gnd.Zoom, "1.9", "1.2");
            settings.AssignWaterZones(splitW, splitH, zones);
            return settings;
        }

        // Dois planos lado a lado, níveis 20 e 7 do Ragnarok (-2 e -0,7 em unidades Unity), numa grade 2 por 1 sobre 4 por 2 cubos.
        // O terreno fica na altura 30 (y = -3), abaixo dos dois.
        static (RoGnd gnd, MapSettings settings) TwoPlanes(float groundHeight = 30f, int typeOfSecond = 10)
        {
            var gnd = GndTestMaps.Build(4, 2, (c, r, dx, dz) => groundHeight);
            return (gnd, Grid(gnd, 2, 1, Zone(-2f), Zone(-0.7f, typeOfSecond)));
        }

        [Test, Ignore(Pending)]
        public void TwoPlanes_EveryCubeIsInOnePlane_WithNoDuplicateQuad()
        {
            var (gnd, settings) = TwoPlanes();

            var set = RoWaterMesh.BuildSet(gnd, settings);

            Assert.AreEqual(1, set.Groups.Count, "the two planes have the same material key");
            var mesh = set.Groups[0].Mesh;
            Assert.AreEqual(8, mesh.QuadCount, "4 x 2 cubes, one quad each");
            var cells = new System.Collections.Generic.HashSet<(int, int)>();
            for (int i = 0; i < mesh.Triangles.Length; i += 6)
            {
                var min = mesh.Positions[mesh.Triangles[i]];
                foreach (int k in new[] { 1, 2, 4, 5 }) min = Vector3.Min(min, mesh.Positions[mesh.Triangles[i + k]]);
                Assert.IsTrue(cells.Add((Mathf.RoundToInt(min.x * 100f), Mathf.RoundToInt(min.z * 100f))), $"quad {i / 6} is a duplicate");
            }
        }

        [Test, Ignore(Pending)]
        public void TwoPlanes_EveryQuadIsAtTheHeightOfItsOwnPlane_AndNothingCrossesTheBorder()
        {
            var (gnd, settings) = TwoPlanes();

            var mesh = RoWaterMesh.BuildSet(gnd, settings).Groups[0].Mesh;

            float left = mesh.Positions.Min(p => p.x), border = left + 2f;   // um cubo vale uma unidade Unity
            for (int i = 0; i < mesh.Triangles.Length; i += 3)
            {
                var a = mesh.Positions[mesh.Triangles[i]];
                var b = mesh.Positions[mesh.Triangles[i + 1]];
                var c = mesh.Positions[mesh.Triangles[i + 2]];
                Assert.AreEqual(a.y, b.y, Eps, "no wall: a triangle is flat");
                Assert.AreEqual(a.y, c.y, Eps, "no wall: a triangle is flat");
                float centre = (a.x + b.x + c.x) / 3f;
                Assert.AreEqual(centre < border ? -2f : -0.7f, a.y, Eps, $"triangle {i / 3}");
                Assert.IsFalse(Mathf.Min(a.x, b.x, c.x) < border - Eps && Mathf.Max(a.x, b.x, c.x) > border + Eps, "no quad on the border");
            }
        }

        [Test, Ignore(Pending)]
        public void TwoPlanes_ShareVerticesOnlyInsideTheirOwnPlane()
        {
            var (gnd, settings) = TwoPlanes();

            var mesh = RoWaterMesh.BuildSet(gnd, settings).Groups[0].Mesh;

            Assert.AreEqual(2 * (3 * 3), mesh.Positions.Length, "each plane has its own 3 x 3 corners; the border corners are not shared");
            Assert.AreEqual(mesh.Positions.Length, mesh.Positions.Distinct().Count());
            Assert.AreEqual(mesh.Positions.Length, mesh.Uvs.Length);
            Assert.IsTrue(mesh.Triangles.All(i => i >= 0 && i < mesh.Positions.Length));
        }

        [Test, Ignore(Pending)]
        public void TheCubeRule_UsesTheLevelOfTheCubesOwnPlane()
        {
            // Terreno na altura 10 (y = -1): abaixo do plano de nível -0,7, mas acima do de nível -2 (menos a onda 0,1).
            var gnd = GndTestMaps.Build(4, 2, (c, r, dx, dz) => 10f);
            var settings = Grid(gnd, 2, 1, Zone(-2f), Zone(-0.7f));

            var mesh = RoWaterMesh.BuildSet(gnd, settings).Groups[0].Mesh;

            Assert.AreEqual(4, mesh.QuadCount, "only the cubes of the second plane qualify");
            Assert.IsTrue(mesh.Positions.All(p => Mathf.Abs(p.y + 0.7f) < Eps));
        }

        [Test, Ignore(Pending)]
        public void PlanesWithDifferentMaterialKeys_GetOneGroupEach_WithTheirKey()
        {
            var (gnd, settings) = TwoPlanes(typeOfSecond: 11);

            var set = RoWaterMesh.BuildSet(gnd, settings);

            Assert.AreEqual(2, set.Groups.Count);
            Assert.AreEqual(new RoWaterMaterialKey(10, 0.1f, 1f, 50f, 3), set.Groups[0].Key);
            Assert.AreEqual(new RoWaterMaterialKey(11, 0.1f, 1f, 50f, 3), set.Groups[1].Key);
            Assert.AreEqual(4, set.Groups[0].Mesh.QuadCount);
            Assert.AreEqual(4, set.Groups[1].Mesh.QuadCount);
        }

        [Test, Ignore(Pending)]
        public void ASinglePlane_GivesOneGroupEqualToBuild()
        {
            var gnd = GndTestMaps.Build(3, 3, (c, r, dx, dz) => c == 1 ? -10f : 5f);
            var settings = Settings();

            var expected = RoWaterMesh.Build(gnd, settings);
            var set = RoWaterMesh.BuildSet(gnd, settings);

            Assert.AreEqual(1, set.Groups.Count);
            var mesh = set.Groups[0].Mesh;
            CollectionAssert.AreEqual(expected.Positions, mesh.Positions);
            CollectionAssert.AreEqual(expected.Uvs, mesh.Uvs);
            CollectionAssert.AreEqual(expected.Triangles, mesh.Triangles);
            Assert.AreEqual(expected.QuadCount, mesh.QuadCount);
        }

        [Test, Ignore(Pending)]
        public void NoQualifyingCube_GivesAnEmptySet()
        {
            var gnd = GndTestMaps.Build(4, 2, (c, r, dx, dz) => -50f);
            var settings = Grid(gnd, 2, 1, Zone(-2f), Zone(-0.7f));

            Assert.AreEqual(0, RoWaterMesh.BuildSet(gnd, settings).Groups.Count);
        }
    }
}
