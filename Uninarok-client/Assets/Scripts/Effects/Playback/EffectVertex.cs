using System.Runtime.InteropServices;
using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// O único vértice de toda malha de efeito (SPEC-0012 plano 4.5, D28): 36 bytes, float3 position em 0,
    /// <see cref="Color32"/> em 12, float2 uv em 16, float3 pivot em 24. Declarado na ordem de <c>VertexAttribute</c> do
    /// Unity (Position, Color, TexCoord0, TexCoord1), exigida por <c>Mesh.SetVertexBufferParams</c> dentro de um stream
    /// (evidência de T0.3 em evidence/submesh-order.md).
    /// <para><see cref="Pivot"/> (FR-12, D41) é o centro do billboard no espaço do objeto da instância; 0 é a origem da
    /// instância.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct EffectVertex
    {
        public Vector3 Position;
        public Color32 Color;
        public Vector2 Uv;
        public Vector3 Pivot;

        public EffectVertex(Vector3 position, Color32 color, Vector2 uv, Vector3 pivot = default)
        {
            Position = position; Color = color; Uv = uv; Pivot = pivot;
        }
    }
}
