using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0011 FR-8 (PLAN-0011 4.11, §9): the prompt's window, its two buttons (through a simulated mouse) and Esc (TryEscape). It also checks
    // that UI Toolkit gets the Input System's mouse without an EventSystem in the scene.
    public class RestartPromptViewPlayTests : InputTestFixture
    {
        WorldBootstrapPlayTests.Rig _rig;
        GameObject _go;
        RestartPromptView _view;
        Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            _rig = new WorldBootstrapPlayTests.Rig();
            _go = new GameObject("Restart Prompt");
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

        // A click in the middle of a button, in screen pixels (y up) from its panel position (y down).
        IEnumerator Click(Button button)
        {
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

        [UnityTest]
        public IEnumerator RestartPromptView_TwoButtons()
        {
            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            yield return Frames();
            // SPEC-0024 FR-1: vivo, o Esc abre o menu (consumido); aqui o fechamos para seguir o teste da morte.
            Assert.IsTrue(_view.TryEscape(), "alive: Esc opens the menu");
            Assert.IsTrue(_rig.World.Session.Restart.MenuOpen);
            _rig.World.Session.Restart.CloseMenu();
            yield return Frames();
            Assert.IsFalse(_view.Shown, "alive: hidden");
            Assert.AreEqual(DisplayStyle.None, _view.Window.resolvedStyle.display);

            _rig.Client.Deliver(new UNIT_VANISH(new byte[] { (byte)_rig.OwnId, (byte)(_rig.OwnId >> 8), (byte)(_rig.OwnId >> 16), (byte)(_rig.OwnId >> 24), 1 }));
            yield return Frames();
            Assert.IsTrue(_view.Shown, "dead: shown");
            Assert.AreEqual(DisplayStyle.Flex, _view.Window.resolvedStyle.display);
            // SPEC-0024 FR-6: o aviso virou o menu; morto, mostra voltar ao ponto de retorno e continuar (sem item, sem Ressuscitar).
            var shown = _view.Window.Query<Button>().Where(x => x.resolvedStyle.display != DisplayStyle.None).ToList();
            Assert.AreSame(_view.SavePoint, shown.Find(x => x.name == "save-point"), "voltar ao ponto de retorno aparece morto");
            Assert.AreSame(_view.CloseButton, shown.Find(x => x.name == "close"));
            Assert.IsNull(shown.Find(x => x.name == "resurrect"), "sem item, sem Ressuscitar");
            Assert.AreEqual("Voltar ao ponto de retorno", _view.SavePoint.text);
            Assert.AreEqual(RestartPromptView.DeadTitle, _view.Window.Q<Label>("restart-title")?.text);

            yield return Click(_view.CloseButton);
            Assert.IsFalse(_view.Shown, "the mouse closes it");
            Assert.IsFalse(_rig.World.Session.Restart.IsOpen);

            Assert.IsTrue(_view.TryEscape(), "dead: Esc is consumed");
            yield return Frames();
            Assert.IsTrue(_view.Shown, "Esc opens it again");

            Assert.IsTrue(_view.TryEscape());
            yield return Frames();
            Assert.IsFalse(_view.Shown, "and closes it");
            Assert.IsTrue(_view.TryEscape());
            yield return Frames();

            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.RESTART));
            yield return Click(_view.SavePoint);
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.RESTART), "the mouse returns to the save point");
            Assert.IsFalse(_view.Shown, "hidden while the answer is awaited");
        }
    }
}
