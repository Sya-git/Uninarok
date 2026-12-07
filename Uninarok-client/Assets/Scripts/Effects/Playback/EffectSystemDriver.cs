using UnityEngine;

namespace Uninarok.Effects
{
    /// <summary>
    /// Hidden driver of <see cref="EffectSystem"/> (plan 5): created on the first play, one <c>DontDestroyOnLoad</c> root that
    /// also parents the pooled effect objects. Ticks in <c>LateUpdate</c> after units are placed (900) and before
    /// <c>SpriteSystem</c> (1000).
    /// </summary>
    [DefaultExecutionOrder(950)]
    internal sealed class EffectSystemDriver : MonoBehaviour
    {
        internal static EffectSystemDriver Create()
        {
            var go = new GameObject("EffectSystem") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            return go.AddComponent<EffectSystemDriver>();
        }

        void LateUpdate()
        {
            var runtime = EffectSystem.Runtime;
            var camera = EffectSystem.Camera;
            if (runtime != null && camera != null) runtime.View = ViewOf(camera.transform.rotation);
            EffectSystem.Tick(Time.deltaTime);
        }

        void OnDestroy() => EffectSystem.DriverDestroyed(this);

        // O mesmo giro do UnitSystem.YawOf (0 olha para +Z, 90 para +X); Uninarok.Effects não referencia Uninarok.Units.
        internal static EffectView ViewOf(Quaternion rotation)
        {
            var forward = rotation * Vector3.forward;
            var up = rotation * Vector3.up;
            var heading = forward.x * forward.x + forward.z * forward.z < 1e-6f ? up : forward; // olhando a pino: o topo da tela
            return new EffectView
            {
                Right = rotation * Vector3.right,
                Up = up,
                Forward = forward,
                YawDegrees = Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg,
            };
        }
    }
}
