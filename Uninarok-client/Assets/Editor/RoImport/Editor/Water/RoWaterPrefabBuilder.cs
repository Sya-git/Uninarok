using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Water;
using Uninarok.RoImport.Editor.Pipeline;
using Object = UnityEngine.Object;

namespace Uninarok.RoImport.Editor.Water
{
    /// <summary>As saídas da água de um mapa: o prefab e os assets de cada grupo.</summary>
    public sealed class RoWaterOutputs
    {
        public GameObject Prefab;
        public string PrefabPath;
        public readonly List<string> MeshPaths = new List<string>();
        public readonly List<string> MaterialPaths = new List<string>();
        public int QuadCount;

        /// <summary>Malhas, materiais e o prefab, para a entrada do ledger.</summary>
        public IEnumerable<string> AllPaths()
        {
            foreach (string p in MeshPaths) yield return p;
            foreach (string p in MaterialPaths) yield return p;
            yield return PrefabPath;
        }
    }

    /// <summary>
    /// Malha, material e prefab da água de um mapa (PLAN-0006 4.10, 4.11, D23, D24, D27; SPEC-0006 FR-14, FR-33). As malhas vêm
    /// de <see cref="RoWaterMesh.BuildSet"/>; por grupo <c>n</c> grava <c>&lt;mapa&gt;.&lt;n&gt;.mesh.asset</c> e
    /// <c>water_&lt;mapa&gt;_&lt;n&gt;.mat</c> (shader <c>Uninarok/RoWater</c>, array do tipo e valores de onda da chave). O prefab
    /// (<c>Art/Water/&lt;mapa&gt;.prefab</c>) tem a raiz vazia e um filho <c>Water_&lt;n&gt;</c> por grupo, sem sombra. Reconverter
    /// copia o conteúdo para os assets existentes, então os GUIDs ficam.
    /// </summary>
    public static class RoWaterPrefabBuilder
    {
        public const string ShaderName = "Uninarok/RoWater";

        /// <summary>
        /// Grava malhas, materiais e prefab. Um grupo cujo tipo não tem array de quadros (<paramref name="frames"/> devolve
        /// nulo) é omitido sozinho, com o índice dos outros mantido. Devolve <c>null</c> sem escrever nada quando nenhum grupo
        /// sobra ou o shader não existe.
        /// </summary>
        public static RoWaterOutputs Build(RoImportContext ctx, string mapName, RoWaterMeshSet set, Func<int, Texture2DArray> frames)
        {
            if (set == null || set.Groups.Count == 0) return null;
            var shader = Shader.Find(ShaderName);
            if (shader == null) return null;

            var outputs = new RoWaterOutputs { PrefabPath = RoOutputPaths.WaterPrefab(ctx.Roots, mapName) };
            var parts = new List<(int Index, string Mesh, string Material)>();
            for (int n = 0; n < set.Groups.Count; n++)
            {
                var group = set.Groups[n];
                if (group.Mesh == null || group.Mesh.QuadCount == 0) continue;
                var array = frames(group.Key.Type);
                if (array == null) continue;

                string meshPath = RoOutputPaths.WaterMesh(ctx.Roots, mapName, n);
                string materialPath = RoOutputPaths.WaterMaterial(ctx.Roots, mapName, n);
                ctx.Writer.UpsertObject(meshPath, CreateMesh(mapName, n, group));
                ctx.Writer.UpsertObject(materialPath, CreateMaterial(mapName, n, shader, array, group.Key));
                outputs.MeshPaths.Add(meshPath);
                outputs.MaterialPaths.Add(materialPath);
                outputs.QuadCount += group.Mesh.QuadCount;
                parts.Add((n, meshPath, materialPath));
            }
            if (parts.Count == 0) return null;

            var root = new GameObject(mapName);
            try
            {
                foreach (var part in parts)
                {
                    var child = new GameObject("Water_" + part.Index.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    child.transform.SetParent(root.transform, false);
                    child.AddComponent<MeshFilter>().sharedMesh = ctx.Writer.Load<Mesh>(part.Mesh);
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = ctx.Writer.Load<Material>(part.Material);
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }

                var saved = ctx.Writer.SavePrefab(outputs.PrefabPath, root);
                if (saved.Status == RoStatus.Failed) return null;
                outputs.Prefab = saved.Value;
                return outputs;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static Mesh CreateMesh(string mapName, int index, RoWaterGroup group)
        {
            var data = group.Mesh;
            var mesh = new Mesh { name = mapName + ".water" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) };
            if (data.Positions.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = data.Positions;
            mesh.uv = data.Uvs;
            mesh.triangles = data.Triangles;
            var normals = new Vector3[data.Positions.Length];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            // O shader desloca os vértices até a altura da onda: sem isto a malha sumiria da vista na borda do volume.
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(0f, 2f * group.Key.WaveHeight, 0f));
            mesh.bounds = bounds;
            return mesh;
        }

        static Material CreateMaterial(string mapName, int index, Shader shader, Texture2DArray frames, RoWaterMaterialKey key)
        {
            bool opaque = RoWaterRules.IsOpaqueType(key.Type);
            var material = new Material(shader) { name = "water_" + mapName + "_" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) };
            material.SetTexture("_FrameArray", frames);
            material.SetFloat("_WaveHeight", key.WaveHeight);
            material.SetFloat("_WaveSpeed", key.WaveSpeed);
            material.SetFloat("_WavePitch", key.WavePitch);
            material.SetFloat("_AnimPeriod", key.Period);
            material.SetFloat("_Opacity", opaque ? 1f : RoWaterRules.Opacity);
            material.SetFloat("_Surface", opaque ? 0f : 1f);
            BaseShaderGUI.SetupMaterialBlendMode(material);
            // A água é desenhada antes do sprite (3000), para o sprite ficar inteiro à vista; plano §4.13.
            // Depois de SetupMaterialBlendMode, que grava a fila pelo tipo de superfície e a sobrescreveria.
            material.renderQueue = 2900;
            return material;
        }
    }
}
