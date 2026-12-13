using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Uninarok.CameraRig;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    // SPEC-0018 FR-1, FR-3, FR-6; PLAN-0018 4.4. Liga a interface ao jogo (objeto da cena Bootstrap): com o ponteiro sobre a
    // interface, o personagem e a câmera não recebem o clique, o arrasto nem a roda. Em jogo, é o único leitor do Esc
    // (World/Menu); ao sair do jogo, fecha as janelas e os diálogos.
    [DisallowMultipleComponent]
    public sealed class UiWorldBinder : MonoBehaviour
    {
        public UiRoot Root;
        public OwnInput Input;
        public RoCameraInput CameraInput;
        public WorldBootstrap World;
        public RestartPromptView Prompt;

        readonly UiEscapeStack _escape = new UiEscapeStack();
        public UiEscapeStack Escape => _escape;
        InputAction _menu;
        Func<Vector2, bool> _inputBefore, _inputBlocked;
        Func<Vector2, bool> _cameraBefore, _cameraBlocked;

        // Do primeiro mapa carregado até sair do mundo; uma troca de mapa não conta como sair.
        public bool InGame { get; private set; }

        // Se os atalhos da interface valem agora: dentro do jogo, sem a linha de comando dev e sem o teclado capturado
        // (diálogo ou campo de texto focado; SPEC-0023 FR-11).
        public bool HotkeysAllowed => InGame && (Input == null || Input.InputEnabled) && !KeyboardCaptured;

        bool KeyboardCaptured => Root != null && Root.Keyboard != null && Root.Keyboard.Captured;

        bool DialogOpen => Root != null && Root.Dialogs != null && Root.Dialogs.IsOpen;

        void Awake()
        {
            // Um Esc faz uma coisa só: a primeira que consumir.
            _escape.Register(0, () => Input != null && Input.TryCancelArmedSkill());
            // SPEC-0023 FR-11, FR-18; PLAN-0023 4.6. O diálogo responde antes da janela da frente.
            _escape.Register(5, () => Root != null && Root.Dialogs != null && Root.Dialogs.TryEscape());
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
            // Um diálogo aberto captura o teclado, mas o Esc ainda o responde. Fora do jogo, quem lê o Esc é o Front.
            if (_menu != null && _menu.WasPressedThisFrame() && (HotkeysAllowed || (InGame && DialogOpen))) _escape.Dispatch();
        }

        // Lido por frame: assinar MapChanged exigiria o assembly do mapa. Só liga; quem desliga é a saída do mundo.
        void EnterGame()
        {
            if (World != null && World.MapReady) InGame = true;
        }

        void OnWorldLeft()
        {
            bool wasInGame = InGame;
            InGame = false;
            if (Root == null) return;

            Root.Windows?.CloseAll();
            // WorldLeft dispara também entre as telas do Front: fora do jogo, os avisos delas ficam (SPEC-0023 FR-18).
            if (wasInGame) Root.Dialogs?.CloseAll();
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
