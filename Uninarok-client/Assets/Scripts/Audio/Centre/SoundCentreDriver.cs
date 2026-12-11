using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, FR-7, plan 4.6, 5. Hidden driver under [Uninarok Audio]: poses the one AudioListener, then ticks
    // the centre once per frame in LateUpdate (960: after WorldBootstrap 10, RoCamera 50, CinemachineBrain 100,
    // UnitSystemDriver 900 and EffectSystemDriver 950).
    // SPEC-0016 plano 2: o tick da música e o do ambiente vêm depois do centro.
    [DefaultExecutionOrder(960)]
    internal sealed class SoundCentreDriver : MonoBehaviour
    {
        internal SoundCentre Centre;              // null: the empty centre, only the listener is posed
        internal Transform ListenerTransform;
        internal MusicPlayer Music;               // nulo: música vazia
        internal AmbientPlayer Ambient;           // nulo: ambiente vazio

        void LateUpdate()
        {
            PoseListener();
            Centre?.Tick();
            Music?.Tick();
            Ambient?.Tick();
        }

        // Own character's ground position (the camera focus without one), camera yaw only; origin and yaw 0 without a source.
        internal void PoseListener()
        {
            if (ListenerTransform == null) return;
            var source = Centre?.Listener;
            if (source == null) ListenerTransform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            else
            {
                var pose = SoundListenerRule.Pose(source);
                ListenerTransform.SetPositionAndRotation(pose.position, pose.rotation);
            }
        }

        void OnDestroy() => SoundSystem.DriverDestroyed(this);
    }
}
