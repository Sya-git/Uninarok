using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Eixos e giro da câmera que desenha um runtime (SPEC-0012 FR-13, plano 4.12): rotateToTarget, rotateWithCamera,
    /// rumo menos giro da câmera.
    /// </summary>
    public struct EffectView
    {
        public Vector3 Right, Up, Forward;
        public float YawDegrees;
    }
}
