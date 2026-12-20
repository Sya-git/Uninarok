using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Uninarok.Map;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Water;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Editor.Water
{
    /// <summary>As saídas da água de um mapa: o prefab e os assets que ele usa.</summary>
    public sealed class RoWaterOutputs
    {
        public GameObject Prefab;
        public string MeshPath, MaterialPath, PrefabPath;
        public int QuadCount;
    }

    /// <summary>
    /// Malha, material e prefab da água de um mapa (PLAN-0006 4.10, D23, D24; SPEC-0006 FR-14). A malha vem de
    /// <see cref="RoWaterMesh"/>, o material usa <c>Uninarok/RoWater</c> com o array do tipo e os valores de onda do mapa, e o
    /// prefab (<c>Art/Water/&lt;mapa&gt;.prefab</c>) tem um <c>MeshFilter</c> e um <c>MeshRenderer</c> sem sombra. Reconverter
    /// copia o conteúdo para os assets existentes, então os GUIDs ficam.
    /// </summary>
    public static class RoWaterPrefabBuilder
    {
        public const string ShaderName = "Uninarok/RoWater";

        /// <summary>
        /// Grava malha, material e prefab. Devolve <c>null</c> sem escrever nada quando o mapa não tem água (malha vazia) ou o
        /// shader não existe.
        /// </summary>
        public static RoWaterOutputs Build(RoImportContext ctx, string mapName, RoWaterMeshData data, MapSettings settings, Texture2DArray frames)
        {
            if (data == null || data.QuadCount == 0 || frames == null) return null;
            var shader = Shader.Find(ShaderName);
            if (shader == null) return null;

            var outputs = new RoWaterOutputs
            {
                MeshPath = RoOutputPaths.WaterMesh(ctx.Roots, mapName),
                MaterialPath = RoOutputPaths.WaterMaterial(ctx.Roots, mapName),
                PrefabPath = RoOutputPaths.WaterPrefab(ctx.Roots, mapName),
                QuadCount = data.QuadCount,
            };

            ctx.Writer.UpsertObject(outputs.MeshPath, CreateMesh(mapName, data, settings));
            ctx.Writer.UpsertObject(outputs.MaterialPath, CreateMaterial(mapName, shader, frames, settings));
            var mesh = ctx.Writer.Load<Mesh>(outputs.MeshPath);
            var material = ctx.Writer.Load<Material>(outputs.MaterialPath);

            var root = new GameObject(mapName);
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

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

        static Mesh CreateMesh(string mapName, RoWaterMeshData data, MapSettings settings)
        {
            var mesh = new Mesh { name = mapName + ".water" };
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
            bounds.Expand(new Vector3(0f, 2f * settings.WaveHeight, 0f));
            mesh.bounds = bounds;
            return mesh;
        }

        static Material CreateMaterial(string mapName, Shader shader, Texture2DArray frames, MapSettings settings)
        {
            bool opaque = RoWaterRules.IsOpaqueType(settings.WaterType);
            var material = new Material(shader) { name = "water_" + mapName };
            material.SetTexture("_FrameArray", frames);
            material.SetFloat("_WaveHeight", settings.WaveHeight);
            material.SetFloat("_WaveSpeed", settings.WaveSpeed);
            material.SetFloat("_WavePitch", settings.WavePitch);
            material.SetFloat("_AnimPeriod", settings.WaterAnimPeriod);
            material.SetFloat("_Opacity", opaque ? 1f : RoWaterRules.Opacity);
            material.SetFloat("_Surface", opaque ? 0f : 1f);
            BaseShaderGUI.SetupMaterialBlendMode(material);
            return material;
        }
    }
}
