using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Uninarok.CameraRig;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0018 FR-1, FR-3, FR-6; PLAN-0018 4.4. Liga a interface ao jogo (objeto da cena Bootstrap): com o ponteiro sobre a
    // interface, o personagem e a câmera não recebem o clique, o arrasto nem a roda. É o único leitor do Esc (World/Menu) e
    // fecha todas as janelas ao sair do jogo.
    [DisallowMultipleComponent]
    public sealed class UiWorldBinder : MonoBehaviour
    {
        public UiRoot Root;
        public OwnInput Input;
        public RoCameraInput CameraInput;
        public WorldBootstrap World;
        public RestartPromptView Prompt;

        readonly UiEscapeStack _escape = new UiEscapeStack();
        InputAction _menu;
        Func<Vector2, bool> _inputBefore, _inputBlocked;
        Func<Vector2, bool> _cameraBefore, _cameraBlocked;

        // Do primeiro mapa carregado até sair do mundo; uma troca de mapa não conta como sair.
        public bool InGame { get; private set; }

        // Se os atalhos da interface valem agora: dentro do jogo, sem a linha de comando dev e sem um campo de texto focado.
        public bool HotkeysAllowed => InGame && (Input == null || Input.InputEnabled) && !IsTextFieldFocused();

        void Awake()
        {
            // Um Esc faz uma coisa só: a primeira que consumir.
            _escape.Register(0, () => Input != null && Input.TryCancelArmedSkill());
            _escape.Register(10, () => Root != null && Root.Windows != null && Root.Windows.CloseFront());
            _escape.Register(20, () => Prompt != null && Prompt.TryEscape());
        }

        void OnEnable()
        {
            _menu = Input != null && Input.Actions != null ? Input.Actions.FindAction("World/Menu") : null;
            if (World != null) World.WorldLeft += OnWorldLeft;
            EnterGame();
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
            if (World != null) World.WorldLeft -= OnWorldLeft;
            if (Input != null && Input.Blocked == _inputBlocked) Input.Blocked = _inputBefore;
            if (CameraInput != null && CameraInput.Blocked == _cameraBlocked) CameraInput.Blocked = _cameraBefore;
        }

        void Update()
        {
            EnterGame();
            if (_menu != null && _menu.WasPressedThisFrame() && HotkeysAllowed) _escape.Dispatch();
        }

        // Lido por frame: assinar MapChanged exigiria o assembly do mapa. Só liga; quem desliga é a saída do mundo.
        void EnterGame()
        {
            if (World != null && World.MapReady) InGame = true;
        }

        void OnWorldLeft()
        {
            InGame = false;
            if (Root != null) Root.Windows?.CloseAll();
        }

        // O foco pode estar num filho do campo; a classe é a de todo campo de texto ou numérico.
        bool IsTextFieldFocused()
        {
            IPanel panel = Root != null ? Root.HudLayer?.panel : null;
            for (var element = panel?.focusController?.focusedElement as VisualElement; element != null; element = element.parent)
            {
                if (element.ClassListContains(TextInputBaseField<string>.ussClassName)) return true;
            }

            return false;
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
