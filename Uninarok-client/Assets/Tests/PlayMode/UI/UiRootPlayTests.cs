using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Uninarok.UI.PlayTests
{
    // SPEC-0018 FR-1, FR-5, FR-6; PLAN-0018 4.1, 4.3, 4.4. O UiRoot ao lado de outros documentos do mesmo PanelSettings,
    // como na cena Bootstrap.
    public class UiRootPlayTests
    {
        const string WindowId = "test.uiroot.window";
        const string WindowKey = "Uninarok.UI.Window." + WindowId;

        readonly List<Object> _created = new List<Object>();
        PanelSettings _asset;
        int _assetDirtyCount;
        UiSettings _settings;
        UIDocument _below;
        UIDocument _disabled;
        VisualElement _belowChild;
        UIDocument _document;
        UiRoot _root;

        [UnitySetUp]
        public IEnumerator SetUpRoot()
        {
            PlayerPrefs.DeleteKey(WindowKey);
            _asset = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _assetDirtyCount = EditorUtility.GetDirtyCount(_asset);

            // Documentos que já existem quando o UiRoot acorda: um ligado e um desligado.
            _below = NewDocument("Below", 1);
            _below.gameObject.SetActive(true);
            _belowChild = Box(10f, 200f, true);
            _below.rootVisualElement.Add(_belowChild);
            _disabled = NewDocument("Disabled", 0);

            _settings = ScriptableObject.CreateInstance<UiSettings>();
            _settings.Multiplier = 2f; // diferente de 1 também numa tela pequena
            _created.Add(_settings);
            _document = NewDocument("UI Root", 2);
            _root = _document.gameObject.AddComponent<UiRoot>();
            _root.settings = _settings;
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _document.gameObject.SetActive(true);
            yield return Frames();
        }

        [UnityTearDown]
        public IEnumerator TearDownRoot()
        {
            for (int i = _created.Count - 1; i >= 0; i--) Object.Destroy(_created[i]);
            _created.Clear();
            PlayerPrefs.DeleteKey(WindowKey);
            yield return null;
        }

        UIDocument NewDocument(string name, int order)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _created.Add(go);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = _asset;
            document.sortingOrder = order;
            return document;
        }

        static VisualElement Box(float left, float top, bool blocksWorld)
        {
            var box = new VisualElement();
            if (blocksWorld) box.AddToClassList("ui-blocks-world");
            box.style.position = Position.Absolute;
            box.style.left = left;
            box.style.top = top;
            box.style.width = 30f;
            box.style.height = 30f;
            return box;
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        float Expected() => UiScale.For(Screen.height, _settings.ReferenceHeight, _settings.Multiplier);

        // Posição de painel (y para baixo) em pixels de tela (y para cima).
        Vector2 ToScreen(Vector2 panel)
        {
            Vector2 size = _root.HudLayer.panel.visualTree.layout.size;
            return new Vector2(panel.x * Screen.width / size.x, Screen.height - panel.y * Screen.height / size.y);
        }

        bool IsOver(VisualElement element) => _root.IsOverUi(ToScreen(element.worldBound.center));

        [UnityTest]
        public IEnumerator UiRoot_Scale_IsAppliedToARuntimeCopy()
        {
            PanelSettings copy = _document.panelSettings;
            Assert.AreNotSame(_asset, copy);
            Assert.AreEqual(Expected(), copy.scale, 0.0001f);
            float width = _root.HudLayer.layout.width;
            Assert.AreEqual(Screen.width / Expected(), width, 1.5f, "o painel encolhe com a escala");

            _settings.Multiplier = 1.5f;
            yield return Frames();

            Assert.AreEqual(Expected(), copy.scale, 0.0001f);
            Assert.Greater(_root.HudLayer.layout.width, width);
            Assert.AreEqual(1f, _asset.scale, "o asset não muda");
            Assert.AreEqual(_assetDirtyCount, EditorUtility.GetDirtyCount(_asset));
        }

        [UnityTest]
        public IEnumerator UiRoot_OtherDocuments_ShareTheRuntimePanel()
        {
            Assert.AreSame(_document.panelSettings, _below.panelSettings);
            Assert.AreSame(_root.HudLayer.panel, _below.rootVisualElement.panel);
            Assert.AreSame(_below.rootVisualElement, _belowChild.parent, "a árvore já montada fica");

            _disabled.gameObject.SetActive(true);
            yield return Frames();

            Assert.AreSame(_root.HudLayer.panel, _disabled.rootVisualElement.panel);
            VisualElement tree = _root.HudLayer.panel.visualTree;
            int below = tree.IndexOf(_below.rootVisualElement);
            Assert.Less(tree.IndexOf(_disabled.rootVisualElement), below, "ordem 0 abaixo da 1");
            Assert.Less(below, tree.IndexOf(_document.rootVisualElement), "ordem 1 abaixo da 2");
        }

        [UnityTest]
        public IEnumerator UiRoot_Layers_AreInPlanOrder()
        {
            var window = new UiWindow(WindowId, "w", _root.Skin);
            _root.Windows.Add(window, new Vector2(10f, 10f));

            VisualElement root = _document.rootVisualElement;
            Assert.AreSame(root, _root.HudLayer.parent);
            Assert.AreSame(root, window.parent.parent);
            Assert.AreSame(root, _root.Overlay.parent);
            Assert.Less(root.IndexOf(_root.HudLayer), root.IndexOf(window.parent));
            Assert.Less(root.IndexOf(window.parent), root.IndexOf(_root.Overlay));

            VisualElement tree = _root.HudLayer.panel.visualTree;
            Assert.Less(tree.IndexOf(_below.rootVisualElement), tree.IndexOf(root), "acima dos outros documentos");

            Assert.AreEqual(PickingMode.Ignore, _root.Overlay.pickingMode);
            Assert.AreEqual(tree.layout.size, _root.HudLayer.layout.size);
            Assert.AreEqual(tree.layout.size, window.parent.layout.size);
            Assert.AreEqual(tree.layout.size, _root.Overlay.layout.size);
            Assert.IsNotNull(_root.Drag);
            Assert.IsNotNull(_root.Positions);
            yield break;
        }

        // FR-9, FR-13, FR-14: nomes na WorldLayer, avisos na ModalLayer; as duas não pegam o ponteiro.
        [UnityTest]
        public IEnumerator UiRoot_Layers_Order()
        {
            var window = new UiWindow(WindowId, "w", _root.Skin);
            _root.Windows.Add(window, new Vector2(10f, 10f));
            yield return Frames();

            VisualElement root = _document.rootVisualElement;
            VisualElement windowLayer = window.parent;
            Assert.AreSame(root, _root.WorldLayer.parent);
            Assert.AreSame(root, _root.ModalLayer.parent);
            Assert.AreEqual("world-layer", _root.WorldLayer.name);
            Assert.AreEqual("modal-layer", _root.ModalLayer.name);

            Assert.Less(root.IndexOf(_root.WorldLayer), root.IndexOf(_root.HudLayer), "WorldLayer abaixo da HudLayer");
            Assert.Less(root.IndexOf(_root.HudLayer), root.IndexOf(windowLayer), "HudLayer abaixo das janelas");
            Assert.Less(root.IndexOf(windowLayer), root.IndexOf(_root.ModalLayer), "ModalLayer acima das janelas");
            Assert.Less(root.IndexOf(_root.ModalLayer), root.IndexOf(_root.Overlay), "ModalLayer abaixo do Overlay");

            Assert.AreEqual(PickingMode.Ignore, _root.WorldLayer.pickingMode);
            Assert.AreEqual(PickingMode.Ignore, _root.ModalLayer.pickingMode);
            Assert.AreEqual(root.layout.size, _root.WorldLayer.layout.size);
            Assert.AreEqual(root.layout.size, _root.ModalLayer.layout.size);
        }

        [UnityTest]
        public IEnumerator UiRoot_IsOverUi_OnlyOverBlockingElements()
        {
            var window = new UiWindow(WindowId, "w", _root.Skin);
            var body = new VisualElement();
            body.style.height = 80f;
            window.Content.Add(body);
            _root.Windows.Add(window, new Vector2(10f, 10f));
            _root.Windows.Open(window);
            VisualElement blocking = Box(10f, 140f, true);
            VisualElement free = Box(60f, 140f, false);
            VisualElement onOverlay = Box(110f, 140f, false);
            _root.HudLayer.Add(blocking);
            _root.HudLayer.Add(free);
            _root.Overlay.Add(onOverlay);
            yield return Frames();

            Assert.AreEqual(17f, window.Q("window-title-bar").layout.height, 1f, "Window.uss carregado");
            Assert.IsTrue(IsOver(window), "janela");
            Assert.IsTrue(IsOver(body), "descendente da janela");
            Assert.IsTrue(IsOver(blocking), "bloco que bloqueia");
            Assert.IsTrue(IsOver(_belowChild), "outro documento: as camadas não o encobrem");
            Assert.IsFalse(IsOver(free), "bloco sem a classe");
            Assert.IsFalse(IsOver(onOverlay), "Overlay sem a classe");
            Assert.IsFalse(_root.IsOverUi(ToScreen(new Vector2(60f, 180f))), "vazio");

            _root.Windows.Close(window);
            yield return Frames();
            Assert.IsFalse(_root.IsOverUi(ToScreen(new Vector2(20f, 20f))), "janela fechada");
        }
    }
}
