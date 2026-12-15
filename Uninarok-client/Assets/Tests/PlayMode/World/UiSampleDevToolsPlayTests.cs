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
    // SPEC-0018 FR-8 (PLAN-0018 4.7): o /uisample abre e fecha as duas janelas de exemplo.
    public class UiSampleDevToolsPlayTests
    {
        GameObject _rootObject;
        GameObject _lineObject;
        UiSettings _settings;
        UiRoot _root;
        DevCommandLine _line;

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
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _rootObject.SetActive(true);

            _lineObject = new GameObject("Line");
            _line = _lineObject.AddComponent<DevCommandLine>();
            UiSampleDevTools.Register(_line);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_lineObject);
            Object.Destroy(_rootObject);
            yield return null;
            Object.Destroy(_settings);
        }

        string Run()
        {
            Assert.IsTrue(_line.TryRun("/uisample", out string reply));
            return reply;
        }

        UiWindow Window(string id) => _root.HudLayer.parent.Q<UiWindow>(id);

        [UnityTest]
        public IEnumerator UiSample_Command_OpensAndClosesBothWindows()
        {
            yield return null;

            Assert.AreEqual("uisample open", Run());
            UiWindow icons = Window(UiSampleDevTools.IconsId), slots = Window(UiSampleDevTools.SlotsId);
            Assert.IsTrue(icons.IsOpen && slots.IsOpen);
            Assert.IsTrue(icons.ShowMinimize, "a primeira mostra o minimizar");
            Assert.IsFalse(slots.ShowMinimize);
            yield return null;

            Assert.AreEqual("uisample closed", Run());
            Assert.IsFalse(icons.IsOpen || slots.IsOpen);

            // Com uma fechada pelo X, o comando traz as duas de volta, sem criar outras.
            Run();
            _root.Windows.Close(slots);
            Assert.AreEqual("uisample open", Run());
            Assert.IsTrue(icons.IsOpen && slots.IsOpen);
            Assert.AreSame(slots, Window(UiSampleDevTools.SlotsId));
        }
    }
}
