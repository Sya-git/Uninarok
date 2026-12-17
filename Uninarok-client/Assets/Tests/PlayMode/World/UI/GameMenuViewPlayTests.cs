using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-2, FR-3, FR-4, FR-6, FR-7 (PLAN-0024 4.6): o menu do jogo com o mundo de verdade, vivo, morto e morto com item de ressurreição.
    public class GameMenuViewPlayTests : InputTestFixture
    {
        WorldBootstrapPlayTests.Rig _rig;
        GameObject _go;
        RestartPromptView _view;

        RestartPrompt Restart => _rig.World.Session.Restart;

        Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            _rig = new WorldBootstrapPlayTests.Rig();
            _go = new GameObject("Game Menu");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/RestartPrompt.uxml");
            _view = _go.AddComponent<RestartPromptView>();
            _view.World = _rig.World;
            _go.SetActive(true);
        }

        [UnityTearDown]
        public IEnumerator TearDownView()
        {
            Object.Destroy(_go);
            _rig.Dispose();
            yield return null;
        }

        IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        IEnumerator EnterGame()
        {
            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            yield return Frames();
        }

        void Die() => _rig.Client.Deliver(new UNIT_VANISH(new byte[] { (byte)_rig.OwnId, (byte)(_rig.OwnId >> 8), (byte)(_rig.OwnId >> 16), (byte)(_rig.OwnId >> 24), 1 }));

        // Um item usável no inventário (índice 2): o mesmo registro de INVENTORY_LIST_NORMAL do OwnLeaveTests.
        void Carry(uint itemId)
        {
            static string Le(uint v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}{(v >> 16) & 0xFF:X2}{v >> 24:X2}";
            string hex = "00" + "0200" + Le(itemId) + "00" + "0100" + Le(0) + new string('0', 32) + Le(0) + "01";
            var b = new byte[hex.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = System.Convert.ToByte(hex.Substring(i * 2, 2), 16);
            _rig.Client.Deliver(new INVENTORY_LIST_NORMAL(b));
        }

        // Um clique de mouse simulado no meio do botão, em pixels de tela (y para cima) a partir da posição no painel (y para baixo).
        IEnumerator Click(string name)
        {
            var button = _view.Window.Q<Button>(name);
            var centre = button.worldBound.center;
            var panelSize = button.panel.visualTree.layout.size;
            var screen = new Vector2(centre.x * Screen.width / panelSize.x, Screen.height - centre.y * Screen.height / panelSize.y);
            Move(_mouse.position, screen);
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return Frames();
        }

        bool Visible(string name)
        {
            var button = _view.Window.Q<Button>(name);
            return button != null && button.resolvedStyle.display != DisplayStyle.None;
        }

        string Title => _view.Window.Q<Label>("restart-title").text;

        static readonly string[] Always = { "open-game", "open-video", "open-audio", "open-keys", "char-select", "quit", "close" };

        [UnityTest]
        public IEnumerator Alive_EscOpensMenu_WithoutDeathButtons_ContinueAndEscCloseIt()
        {
            yield return EnterGame();
            Assert.IsFalse(_view.Shown);
            Assert.IsTrue(_view.TryEscape());
            yield return Frames();
            Assert.IsTrue(_view.Shown);
            foreach (var name in Always) Assert.IsTrue(Visible(name), name);
            Assert.IsFalse(Visible("save-point"), "vivo: sem voltar ao ponto de retorno");
            Assert.IsFalse(Visible("resurrect"), "vivo: sem Ressuscitar");
            Assert.AreEqual(RestartPromptView.AliveTitle, Title);

            // Continuar fecha.
            yield return Click("close");
            Assert.IsFalse(_view.Shown, "Continuar fecha o menu");

            // Esc abre e fecha.
            Assert.IsTrue(_view.TryEscape());
            yield return Frames();
            Assert.IsTrue(_view.Shown);
            Assert.IsTrue(_view.TryEscape());
            yield return Frames();
            Assert.IsFalse(_view.Shown, "Esc fecha o menu");
        }

        [UnityTest]
        public IEnumerator Dead_ShowsSavePoint_WithoutResurrect()
        {
            yield return EnterGame();
            Die();
            yield return Frames();
            Assert.IsTrue(_view.Shown, "a morte abre o aviso sozinha");
            foreach (var name in Always) Assert.IsTrue(Visible(name), name);
            Assert.IsTrue(Visible("save-point"));
            Assert.IsFalse(Visible("resurrect"), "sem item");
            Assert.AreEqual(RestartPromptView.DeadTitle, Title);
        }

        [UnityTest]
        public IEnumerator DeadWithToken_ShowsResurrect_AndItSendsTheRequest()
        {
            yield return EnterGame();
            Carry(7621);
            Die();
            yield return Frames();
            Assert.IsTrue(Visible("resurrect"), "morto com Token de Siegfried");
            Assert.IsTrue(Visible("save-point"));
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.STANDING_RESURRECTION));
            yield return Click("resurrect");
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.STANDING_RESURRECTION), "Ressuscitar pede a ressurreição no lugar");
        }

        [UnityTest]
        public IEnumerator CharSelectAndQuit_SendTheirRequests_AndOptionButtonsRaiseTheEvent()
        {
            yield return EnterGame();
            string asked = null;
            _view.OpenOptionsRequested += n => asked = n;
            Restart.ToggleByEscape();
            yield return Frames();
            yield return Click("open-audio");
            Assert.AreEqual("open-audio", asked);

            yield return Click("char-select");
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.RESTART), "selecionar personagem");
            Assert.IsFalse(_view.Shown);
        }

        sealed class FakeGamePrefs : IGameOptionsPrefs
        {
            public int Get(string key, int fallback) => fallback;
            public void Set(string key, int value) { }
        }

        // Um UiRoot com as janelas de opções, o UiWorldBinder (com o menu em Prompt) e o GameOptionsBinder sobre o mesmo mundo (FR-2).
        GameOptionsBinder BindOptions(out UiRoot root, System.Collections.Generic.List<Object> created)
        {
            var go = new GameObject("Options UI Root");
            created.Add(go);
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            root = go.AddComponent<UiRoot>();
            var settings = ScriptableObject.CreateInstance<UiSettings>();
            created.Add(settings);
            root.settings = settings;
            root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            go.SetActive(true);

            var uiGo = new GameObject("Ui Binder");
            created.Add(uiGo);
            uiGo.SetActive(false);
            var ui = uiGo.AddComponent<UiWorldBinder>();
            ui.Root = root;
            ui.World = _rig.World;
            ui.Prompt = _view;
            uiGo.SetActive(true);

            var binderGo = new GameObject("Options Binder");
            created.Add(binderGo);
            binderGo.SetActive(false);
            var binder = binderGo.AddComponent<GameOptionsBinder>();
            binder.World = _rig.World;
            binder.Root = root;
            binder.Ui = ui;
            binder.GameTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Options/OptionsGame.uxml");
            binder.AudioTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Options/OptionsAudio.uxml");
            binder.VideoTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Options/OptionsVideo.uxml");
            binder.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Options/Options.uss");
            binder.Prefs = new FakeGamePrefs();
            binderGo.SetActive(true);
            return binder;
        }

        static bool WindowOpen(UiRoot root, string id) =>
            root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(id)?.IsOpen ?? false;

        [UnityTest]
        public IEnumerator OpenGameButton_OpensTheGameWindow()
        {
            var created = new System.Collections.Generic.List<Object>();
            BindOptions(out var root, created);
            yield return EnterGame();
            Restart.ToggleByEscape();
            yield return Frames();

            yield return Click("open-game");

            Assert.IsTrue(WindowOpen(root, OptionsWindowGame.Id), "open-game abre a janela de jogo");
            Assert.IsFalse(WindowOpen(root, OptionsWindowVideo.Id));
            Assert.IsFalse(WindowOpen(root, OptionsWindowAudio.Id));
            foreach (var o in created) Object.Destroy(o);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OpenVideoButton_OpensTheVideoWindow()
        {
            var created = new System.Collections.Generic.List<Object>();
            BindOptions(out var root, created);
            yield return EnterGame();
            Restart.ToggleByEscape();
            yield return Frames();

            yield return Click("open-video");

            Assert.IsTrue(WindowOpen(root, OptionsWindowVideo.Id), "open-video abre a janela de vídeo");
            Assert.IsFalse(WindowOpen(root, OptionsWindowGame.Id));
            Assert.IsFalse(WindowOpen(root, OptionsWindowAudio.Id));
            foreach (var o in created) Object.Destroy(o);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OpenAudioButton_OpensTheAudioWindow()
        {
            var created = new System.Collections.Generic.List<Object>();
            BindOptions(out var root, created);
            yield return EnterGame();
            Restart.ToggleByEscape();
            yield return Frames();

            yield return Click("open-audio");

            Assert.IsTrue(WindowOpen(root, OptionsWindowAudio.Id), "open-audio abre a janela de áudio");
            Assert.IsFalse(WindowOpen(root, OptionsWindowGame.Id));
            Assert.IsFalse(WindowOpen(root, OptionsWindowVideo.Id));
            foreach (var o in created) Object.Destroy(o);
            yield return null;
        }

        // Um UiRoot (com os diálogos) e o UiWorldBinder sobre o mesmo mundo; o binder liga as respostas de sair (FR-4, FR-5).
        UIDocument BindBinder(out UiRoot root, System.Collections.Generic.List<Object> created)
        {
            var go = new GameObject("UI Root");
            created.Add(go);
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            document.sortingOrder = 2;
            root = go.AddComponent<UiRoot>();
            var settings = ScriptableObject.CreateInstance<UiSettings>();
            created.Add(settings);
            root.settings = settings;
            root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            go.SetActive(true);

            var binderGo = new GameObject("Binder");
            created.Add(binderGo);
            binderGo.SetActive(false);
            var binder = binderGo.AddComponent<UiWorldBinder>();
            binder.Root = root;
            binder.World = _rig.World;
            binderGo.SetActive(true);
            return document;
        }

        static bool HasLabel(UIDocument document, string text)
        {
            bool found = false;
            document.rootVisualElement.Query<Label>().ForEach(l => found |= l.text == text);
            return found;
        }

        [UnityTest]
        public IEnumerator LeaveRefused_ShowsTheWarning_AndTheGameKeepsRunning()
        {
            var created = new System.Collections.Generic.List<Object>();
            var document = BindBinder(out var root, created);
            yield return EnterGame();

            // 0x018B com resultado 1: o servidor recusa sair (FR-5).
            _rig.Client.Deliver(new DISCONNECT_ACK(new byte[] { 1, 0 }));
            yield return Frames();

            Assert.IsTrue(root.Dialogs.IsOpen, "a recusa abre o aviso");
            Assert.IsTrue(HasLabel(document, "Espere alguns segundos depois de lutar para sair."), "texto exato do aviso");
            root.Dialogs.CloseAll();
            foreach (var o in created) Object.Destroy(o);
            yield return null;
        }

        [UnityTest]
        public IEnumerator QuitAccepted_RunsGameQuit_WithoutConfirmation()
        {
            var created = new System.Collections.Generic.List<Object>();
            var document = BindBinder(out var root, created);
            yield return EnterGame();
            int quits = 0;
            GameQuit.Override = () => quits++;
            try
            {
                // 0x018B com resultado 0: o servidor aceita sair (FR-4).
                _rig.Client.Deliver(new DISCONNECT_ACK(new byte[] { 0, 0 }));
                yield return Frames();

                Assert.AreEqual(1, quits, "o aceite fecha o aplicativo");
                Assert.IsFalse(root.Dialogs.IsOpen, "sem confirmação");
            }
            finally
            {
                GameQuit.Override = null;
                foreach (var o in created) Object.Destroy(o);
            }
            yield return null;
        }
    }
}
