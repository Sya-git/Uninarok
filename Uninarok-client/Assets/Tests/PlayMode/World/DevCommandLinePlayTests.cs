using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.Dev;

namespace Uninarok.World.PlayTests
{
    // SPEC-0023 FR-1, FR-20 (PLAN-0023 4.6): a linha de dev abre pela pilha do Enter, na última prioridade.
    public class DevCommandLinePlayTests
    {
        GameObject _rootObject;
        GameObject _lineObject;
        UiSettings _settings;
        UiRoot _root;
        DevCommandLine _line;
        bool _inGame;

        [SetUp]
        public void SetUp()
        {
            _rootObject = new GameObject("UI Root");
            _rootObject.SetActive(false);
            var document = _rootObject.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _rootObject.AddComponent<UiRoot>();
            _settings = ScriptableObject.CreateInstance<UiSettings>();
            _root.settings = _settings;
            _root.skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _rootObject.SetActive(true);

            _lineObject = new GameObject("Line");
            _line = _lineObject.AddComponent<DevCommandLine>();
            _inGame = true;
            _line.UseSubmit(_root.Keyboard, () => _inGame);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_lineObject);
            Object.Destroy(_rootObject);
            yield return null;
            Object.Destroy(_settings);
        }

        [UnityTest]
        public IEnumerator Submit_OpensTheLine_OnlyInGameAndWithTheKeyboardFree()
        {
            yield return null;

            _inGame = false;
            Assert.IsFalse(_root.Keyboard.Submit.Dispatch(), "fora do jogo");
            Assert.IsFalse(_line.IsOpen);

            _inGame = true;
            var capture = _root.Keyboard.Capture();
            Assert.IsFalse(_root.Keyboard.Submit.Dispatch(), "teclado capturado");
            capture.Dispose();
            Assert.IsFalse(_root.Keyboard.Submit.Dispatch(), "captura liberada neste frame");
            yield return null;

            Assert.IsTrue(_root.Keyboard.Submit.Dispatch());
            Assert.IsTrue(_line.IsOpen);
            Assert.IsFalse(_root.Keyboard.Submit.Dispatch(), "já aberta");
        }

        [UnityTest]
        public IEnumerator Submit_DoesNotReopenTheLine_InTheFrameItClosed()
        {
            yield return null;

            Assert.IsTrue(_root.Keyboard.Submit.Dispatch());
            _line.Close();
            Assert.IsFalse(_root.Keyboard.Submit.Dispatch());
            Assert.IsFalse(_line.IsOpen);
            yield return null;

            Assert.IsTrue(_root.Keyboard.Submit.Dispatch());
        }

        [UnityTest]
        public IEnumerator Submit_AHigherPriorityConsumer_KeepsTheLineClosed()
        {
            yield return null;

            _root.Keyboard.Submit.Register(20, () => true);
            Assert.IsTrue(_root.Keyboard.Submit.Dispatch());
            Assert.IsFalse(_line.IsOpen);
        }
    }
}
