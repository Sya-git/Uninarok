using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UIElements;
using Uninarok.CameraRig;
using Uninarok.Map;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0018 FR-1, FR-3, FR-6 (PLAN-0018 4.4): com o ponteiro sobre a interface, o mouse não chega ao personagem nem à
    // câmera; o Esc faz uma coisa por vez, e sair do jogo fecha as janelas. Os
    // componentes rodam pelo próprio Update, com dispositivos simulados; clicar no mesmo ponto sem a janela é o controle.
    public class UiWorldBinderPlayTests : InputTestFixture
    {
        const string WindowId = "test.uiworldbinder.window";
        const string WindowKey = "Uninarok.UI.Window." + WindowId;
        const string SecondId = WindowId + ".second";
        const string SecondKey = WindowKey + ".second";

        readonly List<Object> _created = new List<Object>();
        WorldBootstrapPlayTests.Rig _rig;
        Mouse _mouse;
        Keyboard _keyboard;
        RestartPromptView _promptView;
        OwnInput _input;
        RoCamera _camera;
        RoCameraInput _cameraInput;
        UiRoot _root;
        UIDocument _prompt;
        UiWindow _window;
        UiWorldBinder _binder;

        public override void Setup()
        {
            base.Setup();
            PlayerPrefs.DeleteKey(WindowKey);
            PlayerPrefs.DeleteKey(SecondKey);
            _mouse = InputSystem.AddDevice<Mouse>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _rig = new WorldBootstrapPlayTests.Rig();

            var cameraSettings = Track(ScriptableObject.CreateInstance<RoCameraSettings>());
            cameraSettings.DefaultPitch = 55f;
            cameraSettings.DefaultDistance = 30f;
            _camera = RoCameraRig.Create(cameraSettings);
            Track(_camera.gameObject);
            _camera.Target = new Vector3(150.5f, 0f, 200.5f); // a célula do personagem
            _camera.ResetNow();
            _cameraInput = _camera.gameObject.AddComponent<RoCameraInput>();
            _cameraInput.enabled = false;
            _cameraInput.Actions = Load("Assets/InputSystem_Actions.inputactions");
            _cameraInput.enabled = true;

            _prompt = NewDocument("Restart Prompt", 0);
            _prompt.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/RestartPrompt.uxml");
            _promptView = _prompt.gameObject.AddComponent<RestartPromptView>();
            _promptView.World = _rig.World;

            var document = NewDocument("UI Root", 2);
            _root = document.gameObject.AddComponent<UiRoot>();
            _root.settings = Track(ScriptableObject.CreateInstance<UiSettings>());
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            document.gameObject.SetActive(true);

            var go = Track(new GameObject("Input"));
            go.SetActive(false);
            _input = go.AddComponent<OwnInput>();
            _input.World = _rig.World;
            _input.Actions = Load("Assets/Scripts/World/View/WorldInputActions.inputactions");
            go.SetActive(true);
        }

        [UnityTearDown]
        public IEnumerator TearDownBinder()
        {
            // Primeiro os componentes, depois os assets que eles usam.
            for (int i = _created.Count - 1; i >= 0; i--)
                if (_created[i] is GameObject go) Object.Destroy(go);
            _rig.Dispose();
            yield return null;
            foreach (var asset in _created)
                if (asset != null) Object.Destroy(asset);
            _created.Clear();
            PlayerPrefs.DeleteKey(WindowKey);
            PlayerPrefs.DeleteKey(SecondKey);
        }

        T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        InputActionAsset Load(string path) => Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>(path)));

        UIDocument NewDocument(string name, int order)
        {
            var go = Track(new GameObject(name));
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            document.sortingOrder = order;
            return document;
        }

        void Bind()
        {
            var go = Track(new GameObject("Binder"));
            go.SetActive(false);
            _binder = go.AddComponent<UiWorldBinder>();
            _binder.Root = _root;
            _binder.Input = _input;
            _binder.CameraInput = _cameraInput;
            _binder.World = _rig.World;
            _binder.Prompt = _promptView;
            go.SetActive(true);
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Entra no mapa com chão aberto e um mapa plano para o OwnInput achar a célula, e abre uma janela perto do centro.
        IEnumerator InGameWithWindow()
        {
            Bind();
            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            _rig.World.Session.BeginMap(new OwnInputArmedPlayTests.OpenGrid());
            _input.OnMapChanged(FlatMap());
            yield return Frames();

            _window = new UiWindow(WindowId, "w", _root.Skin);
            var body = new VisualElement();
            body.style.width = 60f;
            body.style.height = 40f;
            _window.Content.Add(body);
            Vector2 panel = _root.HudLayer.panel.visualTree.layout.size;
            _root.Windows.Add(_window, panel * 0.5f + new Vector2(30f, -30f));
            _root.Windows.Open(_window);
            yield return Frames();
            _rig.Client.ClearRecords();
        }

        MapData FlatMap()
        {
            const int n = 400;
            var map = Track(ScriptableObject.CreateInstance<MapData>());
            var flags = new byte[n * n];
            for (int i = 0; i < flags.Length; i++) flags[i] = (byte)MapCellFlags.Walkable;
            map.Assign("flat", n, n, 1f, Vector2.zero, 1f, false, new float[n * n * 4], new byte[n * n], flags, new byte[n * n]);
            return map;
        }

        // Posição de painel (y para baixo) em pixels de tela (y para cima).
        Vector2 ToScreen(Vector2 panel)
        {
            Vector2 size = _root.HudLayer.panel.visualTree.layout.size;
            return new Vector2(panel.x * Screen.width / size.x, Screen.height - panel.y * Screen.height / size.y);
        }

        Vector2 OnWindow => ToScreen(_window.worldBound.center);

        // Longe da janela e a poucas células do personagem; proporcional à tela, para não cair na célula dele.
        Vector2 OnWorld => new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) - new Vector2(0.2f, 0.15f) * Screen.height;

        IEnumerator MoveTo(Vector2 at)
        {
            Set(_mouse.position, at);
            yield return null;
        }

        IEnumerator Click(UnityEngine.InputSystem.Controls.ButtonControl button, Vector2 at)
        {
            yield return MoveTo(at);
            Press(button);
            yield return Frames(2);
            Release(button);
            yield return Frames(2);
        }

        // Anda o mouse com o botão direito apertado, posição e delta juntos, como um mouse de verdade.
        IEnumerator RightDrag(Vector2 from, Vector2 to)
        {
            yield return MoveTo(from);
            Press(_mouse.rightButton);
            yield return Frames(2);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = to, delta = to - from }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right));
            yield return Frames(2);
            Release(_mouse.rightButton);
            yield return Frames(2);
        }

        int Walks => _rig.Client.SentCount(PacketIds.REQUEST_MOVE);

        IEnumerator Esc()
        {
            Press(_keyboard.escapeKey);
            yield return null;
            Release(_keyboard.escapeKey);
            yield return Frames();
        }

        UiWindow OpenSecondWindow()
        {
            var window = new UiWindow(SecondId, "w2", _root.Skin);
            _root.Windows.Add(window, new Vector2(10f, 10f));
            _root.Windows.Open(window);
            return window;
        }

        SkillUseState ArmFireWall()
        {
            const int fireWall = 18;
            _rig.World.Session.UseSkills(Track(ScriptableObject.CreateInstance<SkillSettings>()), null, null);
            _rig.Client.Deliver(OwnInputArmedPlayTests.FireWallList());
            Assert.AreEqual(SkillUseResult.Armed, _rig.World.Session.SkillUse.Choose(fireWall));
            return _rig.World.Session.SkillUse.State;
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_LeftClickOnWindow_DoesNotWalk()
        {
            yield return InGameWithWindow();
            Vector2 at = OnWindow;

            yield return Click(_mouse.leftButton, at);
            Assert.AreEqual(0, Walks, "sobre a janela");

            _root.Windows.Close(_window);
            yield return Frames();
            yield return Click(_mouse.leftButton, at);
            Assert.AreEqual(1, Walks, "o mesmo ponto sem a janela anda");
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_DragStartedOnWindow_NeverWalks()
        {
            yield return InGameWithWindow();
            yield return MoveTo(OnWindow);
            Press(_mouse.leftButton);
            yield return Frames(2);
            yield return MoveTo(OnWorld);
            for (float until = Time.unscaledTime + 0.7f; Time.unscaledTime < until;) yield return null; // além de HoldRepeatMs
            Assert.AreEqual(0, Walks, "segurado e já fora da janela");
            Release(_mouse.leftButton);
            yield return Frames();

            yield return Click(_mouse.leftButton, OnWorld);
            Assert.AreEqual(1, Walks, "um clique no mundo anda");
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_RightDragAndWheelOnWindow_DoNotMoveTheCamera()
        {
            yield return InGameWithWindow();
            float yaw = _camera.WantedYaw, distance = _camera.WantedDistance;

            yield return RightDrag(OnWindow, OnWorld);
            Assert.AreEqual(yaw, _camera.WantedYaw, "arrasto que começou na janela");
            yield return MoveTo(OnWindow);
            Set(_mouse.scroll, new Vector2(0f, 120f));
            yield return Frames();
            Assert.AreEqual(distance, _camera.WantedDistance, "roda sobre a janela");

            yield return RightDrag(OnWorld, OnWorld + new Vector2(-80f, 0f));
            Assert.AreNotEqual(yaw, _camera.WantedYaw, "no mundo o arrasto gira");
            Set(_mouse.scroll, new Vector2(0f, 120f));
            yield return Frames();
            Assert.AreNotEqual(distance, _camera.WantedDistance, "no mundo a roda aproxima");
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_RightButtonOnWindow_DoesNotCancelTheArmedSkill()
        {
            yield return InGameWithWindow();
            ArmFireWall();
            var skill = _rig.World.Session.SkillUse;

            yield return Click(_mouse.rightButton, OnWindow);
            Assert.AreEqual(SkillUseState.Armed, skill.State, "clique na janela");

            // Apertado na borda da janela e solto fora dela, dentro da folga de um clique.
            float edge = ToScreen(_window.worldBound.max).x;
            float y = OnWindow.y;
            yield return MoveTo(new Vector2(edge - 1f, y));
            Press(_mouse.rightButton);
            yield return Frames(2);
            yield return MoveTo(new Vector2(edge + 2f, y));
            Release(_mouse.rightButton);
            yield return Frames(2);
            Assert.AreEqual(SkillUseState.Armed, skill.State, "apertado na janela");

            yield return Click(_mouse.rightButton, OnWorld);
            Assert.AreEqual(SkillUseState.Idle, skill.State, "no mundo desarma");
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_DeathPrompt_BlocksOnlyItsBox()
        {
            Bind();
            _prompt.gameObject.SetActive(true);
            var element = _prompt.rootVisualElement.Q("restart-prompt");
            element.style.display = DisplayStyle.Flex; // o RestartPrompt.uss o esconde; quem o abre é o RestartPromptView
            yield return Frames();

            Vector2 box = ToScreen(element.worldBound.center);
            Assert.IsTrue(_input.Blocked(box), "a caixa do aviso");
            Assert.IsTrue(_cameraInput.Blocked(box), "também para a câmera");
            Assert.IsFalse(_input.Blocked(new Vector2(2f, 2f)), "a camada de tela cheia não bloqueia");

            element.style.display = DisplayStyle.None;
            yield return Frames();
            Assert.IsFalse(_input.Blocked(box), "aviso fechado");
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_Escape_DisarmsThenClosesFrontWindowsThenTogglesDeathPrompt()
        {
            _prompt.gameObject.SetActive(true);
            yield return InGameWithWindow();
            var second = OpenSecondWindow();
            ArmFireWall();

            yield return Esc();
            Assert.AreEqual(SkillUseState.Idle, _rig.World.Session.SkillUse.State, "primeiro a skill");
            Assert.IsTrue(_window.IsOpen && second.IsOpen, "as janelas ficam");
            yield return Esc();
            Assert.IsTrue(_window.IsOpen && !second.IsOpen, "fecha a da frente");
            yield return Esc();
            Assert.IsFalse(_window.IsOpen, "uma por vez");

            _rig.Client.Deliver(new UNIT_VANISH(new byte[] { (byte)_rig.OwnId, (byte)(_rig.OwnId >> 8), (byte)(_rig.OwnId >> 16), (byte)(_rig.OwnId >> 24), 1 }));
            yield return Frames();
            Assert.IsTrue(_promptView.Shown, "morto: o aviso aparece");
            _root.Windows.Open(_window);

            yield return Esc();
            Assert.IsFalse(_window.IsOpen, "a janela fecha antes do aviso");
            Assert.IsTrue(_promptView.Shown);
            yield return Esc();
            Assert.IsFalse(_promptView.Shown, "depois o aviso");
            yield return Esc();
            Assert.IsTrue(_promptView.Shown, "e o Esc o reabre");
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_Escape_IsIgnoredOutOfGameAndWhileTyping()
        {
            Bind();
            yield return Frames();
            var early = OpenSecondWindow();
            yield return Esc();
            Assert.IsFalse(_binder.InGame);
            Assert.IsFalse(_binder.HotkeysAllowed);
            Assert.IsTrue(early.IsOpen, "fora do jogo");

            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            yield return Frames();
            Assert.IsTrue(_binder.InGame);
            Assert.IsTrue(_binder.HotkeysAllowed);
            // Os estados de login e seleção antes do mapa também são "fora do mundo" e fecham as janelas.
            _root.Windows.Open(early);

            _input.InputEnabled = false; // a entrada do jogo desligada
            yield return Esc();
            Assert.IsFalse(_binder.HotkeysAllowed);
            Assert.IsTrue(early.IsOpen, "entrada desligada");
            _input.InputEnabled = true;

            var field = new TextField();
            early.Content.Add(field);
            yield return Frames();
            field.Focus();
            yield return Frames();
            Assert.IsFalse(_binder.HotkeysAllowed, "campo focado");
            yield return Esc();
            Assert.IsTrue(early.IsOpen, "digitando");

            field.Blur();
            yield return Frames();
            yield return Esc();
            Assert.IsFalse(early.IsOpen, "sem foco o Esc fecha");
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_LeavingToCharacterSelection_ClosesEveryWindow_ButAMapChangeDoesNot()
        {
            yield return InGameWithWindow();
            var second = OpenSecondWindow();

            LogAssert.Expect(LogType.Warning, new Regex("elsewhere.*no converted scene"));
            _rig.ChangeMap("elsewhere.gat", 10, 10);
            yield return _rig.WaitInGame();
            yield return Frames();
            Assert.IsTrue(_binder.InGame);
            Assert.IsTrue(_window.IsOpen && second.IsOpen, "trocar de mapa não é sair");

            _rig.World.OnStateChanged(FlowState.CharSelection);
            yield return Frames();
            Assert.IsFalse(_binder.InGame);
            Assert.IsFalse(_window.IsOpen || second.IsOpen, "FR-1: nada fica aberto");
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_Escape_AnswersTheDialog_AndKeepsTheFrontWindow()
        {
            yield return InGameWithWindow();
            int cancelled = 0;
            _root.Dialogs.Confirm("?", () => Assert.Fail("o Esc não confirma"), () => cancelled++);
            yield return Frames();
            Assert.IsFalse(_binder.HotkeysAllowed, "o diálogo captura o teclado");

            yield return Esc();
            Assert.AreEqual(1, cancelled);
            Assert.IsFalse(_root.Dialogs.IsOpen, "FR-11: o Esc fecha o diálogo");
            Assert.IsTrue(_window.IsOpen, "a janela da frente fica");

            // Com campo de texto focado e a entrada do jogo desligada, o diálogo ainda responde ao Esc.
            _input.InputEnabled = false;
            _root.Dialogs.Input("?", false, 8, _ => Assert.Fail("o Esc não confirma"), () => cancelled++);
            yield return Frames();
            yield return Esc();
            Assert.AreEqual(2, cancelled);
            Assert.IsTrue(_window.IsOpen);
            _input.InputEnabled = true;

            yield return Esc();
            Assert.IsFalse(_window.IsOpen, "sem diálogo, o Esc volta à janela");
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_LeavingTheGame_ClosesDialogs_ButOutOfGameTheyStay()
        {
            Bind();
            yield return Frames();
            _root.Dialogs.Message("aviso do Front");
            _rig.World.OnStateChanged(FlowState.CharSelection);
            yield return Frames();
            Assert.IsTrue(_root.Dialogs.IsOpen, "entre as telas do Front o aviso fica");
            yield return Esc();
            Assert.IsTrue(_root.Dialogs.IsOpen, "fora do jogo o binder não lê o Esc");
            _root.Dialogs.CloseAll();

            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            yield return Frames();
            _root.Dialogs.Message("aviso em jogo", () => Assert.Fail("fechado sem chamar o callback"));

            _rig.World.OnStateChanged(FlowState.CharSelection);
            yield return Frames();
            Assert.IsFalse(_root.Dialogs.IsOpen, "FR-18: a sessão acabou");
        }

        // Critério de sucesso da SPEC-0018 (PLAN-0018 5): o trabalho por frame do binder (mapa pronto e Esc) e a consulta do
        // ponteiro que ele liga ao jogo não alocam com janelas abertas e paradas.
        [UnityTest]
        public IEnumerator UiWorldBinder_PerFrameWork_WithOpenWindows_AllocatesNothing()
        {
            yield return InGameWithWindow();
            OpenSecondWindow();
            yield return Frames(30);

            var update = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), _binder,
                typeof(UiWorldBinder).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic));
            System.Func<Vector2, bool> blocked = _input.Blocked;
            Vector2 onWindow = OnWindow, onWorld = OnWorld;
            update();
            Assert.IsTrue(blocked(onWindow));
            Assert.IsFalse(blocked(onWorld));
            TestDelegate frames = () =>
            {
                for (int i = 0; i < 300; i++)
                {
                    update();
                    blocked(onWindow);
                    blocked(onWorld);
                }
            };

            // Controle: a medição enxerga uma alocação.
            Assert.That(() => { System.GC.KeepAlive(new byte[64]); }, UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory());
            Assert.That(frames, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator UiWorldBinder_KeepsTheEarlierBlock_AndRestoresItWhenDisabled()
        {
            System.Func<Vector2, bool> earlier = screen => screen.x < 5f;
            _input.Blocked = earlier;
            Bind();
            yield return Frames();

            Assert.IsTrue(_input.Blocked(new Vector2(1f, 1f)), "o bloqueio anterior continua");
            _binder.enabled = false;
            Assert.AreSame(earlier, _input.Blocked);
            Assert.IsNull(_cameraInput.Blocked);
        }
    }
}
