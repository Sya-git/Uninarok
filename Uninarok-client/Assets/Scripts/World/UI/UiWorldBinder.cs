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
    // interface, o personagem e a câmera não recebem o clique, o arrasto nem a roda. Em jogo, é o único leitor do Esc
    // (World/Menu); ao sair do jogo, fecha as janelas e os diálogos.
    [DisallowMultipleComponent]
    public sealed class UiWorldBinder : MonoBehaviour
    {
        // SPEC-0022: classe de todo campo de chat; com um deles focado, os atalhos sem letra nem número continuam valendo.
        internal const string ChatFieldClass = "ui-chat-field";
        // FR-33: os campos de 1:1 e de sala têm também esta: com um deles focado, a conversa de NPC não fica com as teclas.
        internal const string AuxChatFieldClass = "ui-chat-field--aux";

        public UiRoot Root;
        public OwnInput Input;
        public RoCameraInput CameraInput;
        public WorldBootstrap World;
        public RestartPromptView Prompt;

        internal const string LeaveRefusedText = "Espere alguns segundos depois de lutar para sair.";

        OwnLeave _leave;
        readonly UiEscapeStack _escape = new UiEscapeStack();
        public UiEscapeStack Escape => _escape;
        InputAction _menu;
        Func<Vector2, bool> _inputBefore, _inputBlocked;
        Func<Vector2, bool> _cameraBefore, _cameraBlocked;

        // Do primeiro mapa carregado até sair do mundo; uma troca de mapa não conta como sair.
        public bool InGame { get; private set; }

        // SPEC-0022 FR-2, FR-33; PLAN-0022 4.5. Atalhos com Alt, Ctrl, F, Insert e Esc: dentro do jogo, sem a linha de comando
        // dev, sem o teclado capturado (diálogo; SPEC-0023 FR-11) e sem outro campo de texto focado que não seja do chat.
        public bool ShortcutsAllowed =>
            InGame && (Input == null || Input.InputEnabled) && !KeyboardHeld && !OtherTextFieldFocused();

        // Atalhos de letra e número: também não valem com um campo focado nem com as letras reservadas.
        public bool HotkeysAllowed => ShortcutsAllowed && !KeyboardCaptured && !(LettersReserved?.Invoke() ?? false);

        // SPEC-0022 FR-33: quem tem as letras para si sem precisar de foco (o chat no modo sempre focado).
        public Func<bool> LettersReserved { get; set; }

        // PLAN-0022 4.5: o AltGr chega como Ctrl com Alt (no ABNT2, AltGr+Q é "/"); com os dois, atalho de Alt ou Ctrl não vale.
        internal static bool AltAndCtrlPressed
        {
            get
            {
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.altKey.isPressed && keyboard.ctrlKey.isPressed;
            }
        }

        bool KeyboardCaptured => Root != null && Root.Keyboard != null && Root.Keyboard.Captured;

        bool KeyboardHeld => Root != null && Root.Keyboard != null && Root.Keyboard.Held;

        // O foco pode estar num filho do campo.
        bool OtherTextFieldFocused()
        {
            IPanel panel = Root != null && Root.HudLayer != null ? Root.HudLayer.panel : null;
            for (var element = panel?.focusController?.focusedElement as VisualElement; element != null; element = element.parent)
            {
                if (element.ClassListContains(TextInputBaseField<string>.ussClassName))
                    return !element.ClassListContains(ChatFieldClass);
            }

            return false;
        }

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
            BindLeave();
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

        // SPEC-0024 FR-4, FR-5; PLAN-0024 4.2: a recusa de sair vira aviso (o jogo segue); o aceite fecha o aplicativo, sem confirmação.
        // A sessão nasce na conexão, depois do OnEnable: o vínculo é refeito quando ela muda.
        void BindLeave()
        {
            OwnLeave leave = World != null && World.Session != null ? World.Session.Leave : null;
            if (leave == _leave) return;
            UnbindLeave();
            _leave = leave;
            if (_leave == null) return;
            _leave.Refused += OnLeaveRefused;
            _leave.QuitAccepted += GameQuit.Run;
        }

        void UnbindLeave()
        {
            if (_leave == null) return;
            _leave.Refused -= OnLeaveRefused;
            _leave.QuitAccepted -= GameQuit.Run;
            _leave = null;
        }

        void OnLeaveRefused() => Root?.Dialogs?.Message(LeaveRefusedText);

        void OnDisable()
        {
            UnbindLeave();
            if (World != null) World.WorldLeft -= OnWorldLeft;
            if (Input != null && Input.Blocked == _inputBlocked) Input.Blocked = _inputBefore;
            if (CameraInput != null && CameraInput.Blocked == _cameraBlocked) CameraInput.Blocked = _cameraBefore;
        }

        void Update()
        {
            BindLeave();
            EnterGame();
            // Um diálogo aberto captura o teclado, mas o Esc ainda o responde. Fora do jogo, quem lê o Esc é o Front.
            if (_menu != null && _menu.WasPressedThisFrame() && (ShortcutsAllowed || (InGame && DialogOpen))) _escape.Dispatch();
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
