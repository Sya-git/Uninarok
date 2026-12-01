using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0013 FR-7, plan 4.8. What the listener rule reads; the world glue implements it.
    public interface ISoundListenerSource
    {
        bool TryGetOwnGround(out Vector3 position);
        Vector3 CameraFocus { get; }
        float CameraYaw { get; }
        Transform OwnCharacter { get; }
    }
}
