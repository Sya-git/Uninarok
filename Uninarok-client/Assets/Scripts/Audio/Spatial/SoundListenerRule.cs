using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-7, plan 4.8, D13. Listener at the own ground position (or the camera focus),
    // flattened to y = 0, rotated by the camera yaw only so up stays world up.
    public static class SoundListenerRule
    {
        public static UnityEngine.Pose Pose(ISoundListenerSource s)
        {
            Vector3 p;
            if (!s.TryGetOwnGround(out p))
                p = s.CameraFocus;
            return new UnityEngine.Pose(new Vector3(p.x, 0f, p.z), Quaternion.Euler(0f, s.CameraYaw, 0f));
        }
    }
}
