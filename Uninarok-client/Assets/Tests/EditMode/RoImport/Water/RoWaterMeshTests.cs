using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Map;
using Uninarok.RoImport.Core.Rsw;
using Uninarok.RoImport.Core.Water;
using Uninarok.RoImport.Tests.Gnd;

namespace Uninarok.RoImport.Tests.Water
{
    // TASKS-0006 T11.2 (FR-14): a malha da água, um quad por cubo com topo e algum canto abaixo de (nível - altura da onda).
    // Alturas em unidades Ragnarok, Y para baixo: altura maior é terreno mais fundo. Nível 0, onda 2: o limiar é -2.
    [Ignore("pending T11.4")]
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
    }
}
