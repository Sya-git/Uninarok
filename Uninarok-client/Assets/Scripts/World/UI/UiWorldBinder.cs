using System;
using UnityEngine;
using Uninarok.CameraRig;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0018 FR-6; PLAN-0018 4.4. Liga a interface ao jogo (objeto da cena Bootstrap): com o ponteiro sobre a interface,
    // o personagem e a câmera não recebem o clique, o arrasto nem a roda.
    [DisallowMultipleComponent]
    public sealed class UiWorldBinder : MonoBehaviour
    {
        public UiRoot Root;
        public OwnInput Input;
        public RoCameraInput CameraInput;

        Func<Vector2, bool> _inputBefore, _inputBlocked;
        Func<Vector2, bool> _cameraBefore, _cameraBlocked;

        void OnEnable()
        {
            if (Input != null)
            {
                _inputBefore = Input.Blocked;
                Input.Blocked = _inputBlocked = Compose(_inputBefore);
            }
            if (CameraInput != null)
            {
                _cameraBefore = CameraInput.Blocked;
                CameraInput.Blocked = _cameraBlocked = Compose(_cameraBefore);
            }
        }

        void OnDisable()
        {
            if (Input != null && Input.Blocked == _inputBlocked) Input.Blocked = _inputBefore;
            if (CameraInput != null && CameraInput.Blocked == _cameraBlocked) CameraInput.Blocked = _cameraBefore;
        }

        // Quem já bloqueava o mouse continua valendo. O delegate é criado uma vez: nada aloca por frame.
        Func<Vector2, bool> Compose(Func<Vector2, bool> before)
        {
            if (before == null) return IsOverUi;
            return screen => before(screen) || IsOverUi(screen);
        }

        bool IsOverUi(Vector2 screen) => Root != null && Root.IsOverUi(screen);
    }
}
