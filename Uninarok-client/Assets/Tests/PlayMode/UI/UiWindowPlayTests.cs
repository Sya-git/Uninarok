using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Uninarok.UI.PlayTests
{
    // SPEC-0018 FR-1; PLAN-0018 4.1 e 6. Janelas num painel de verdade, com o mouse do Input System.
    public class UiWindowPlayTests : InputTestFixture
    {
        sealed class MemoryStore : IWindowPositionStore
        {
            public readonly Dictionary<string, Vector2> Positions = new Dictionary<string, Vector2>();

            public bool TryLoad(string id, out Vector2 position) => Positions.TryGetValue(id, out position);

            public void Save(string id, Vector2 position) => Positions[id] = position;
        }

        const float Tolerance = 1.5f; // o layout arredonda para o pixel
        static readonly Vector2 AreaSize = new Vector2(400f, 300f);
        static readonly Vector2 Start = new Vector2(40f, 40f);

        GameObject _go;
        PanelSettings _panelSettings;
        VisualElement _layer;
        MemoryStore _store;
        UiWindowManager _manager;
        List<UiWindow> _closed;
        Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            _go = new GameObject("UI Windows");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            // Cópia: o teste não toca no asset do jogo.
            _panelSettings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset"));
            document.panelSettings = _panelSettings;
            _go.SetActive(true);
            document.rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss"));
            _layer = new VisualElement { pickingMode = PickingMode.Ignore };
            _layer.style.position = Position.Absolute;
            Resize(AreaSize);
            document.rootVisualElement.Add(_layer);
            _store = new MemoryStore();
            _manager = new UiWindowManager(_layer, _store);
            _closed = new List<UiWindow>();
            _manager.Closed += _closed.Add;
        }

        [UnityTearDown]
        public IEnumerator TearDownWindows()
        {
            Object.Destroy(_go);
            yield return null;
            Object.Destroy(_panelSettings);
        }

        void Resize(Vector2 size)
        {
            _layer.style.width = size.x;
            _layer.style.height = size.y;
        }

        UiWindow NewWindow(string id, Vector2 position)
        {
            var window = new UiWindow(id, id, null);
            var body = new VisualElement();
            body.style.width = 160f;
            body.style.height = 80f;
            window.Content.Add(body);
            _manager.Add(window, position);
            _manager.Open(window);
            return window;
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Posição de painel (y para baixo) em pixels de tela (y para cima).
        Vector2 ToScreen(Vector2 panel)
        {
            var panelSize = _layer.panel.visualTree.layout.size;
            return new Vector2(panel.x * Screen.width / panelSize.x, Screen.height - panel.y * Screen.height / panelSize.y);
        }

        IEnumerator Click(Vector2 panel)
        {
            Move(_mouse.position, ToScreen(panel));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return Frames();
        }

        IEnumerator Drag(Vector2 from, Vector2 to)
        {
            Move(_mouse.position, ToScreen(from));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Move(_mouse.position, ToScreen(Vector2.Lerp(from, to, 0.5f)));
            yield return null;
            Move(_mouse.position, ToScreen(to));
            yield return null;
            Release(_mouse.leftButton);
            yield return Frames();
        }

        static Vector2 TitlePoint(UiWindow window)
        {
            var bar = window.Q("window-title-bar").worldBound;
            return new Vector2(bar.x + 20f, bar.center.y);
        }

        static void AssertAt(UiWindow window, Vector2 expected, string message)
        {
            Assert.AreEqual(expected.x, window.layout.x, Tolerance, message + " (x)");
            Assert.AreEqual(expected.y, window.layout.y, Tolerance, message + " (y)");
        }

        [UnityTest]
        public IEnumerator UiWindow_DragByTitle_MovesAndSavesOnRelease()
        {
            var window = NewWindow("a", Start);
            yield return Frames();

            var from = TitlePoint(window);
            yield return Drag(from, from + new Vector2(60f, 50f));

            AssertAt(window, Start + new Vector2(60f, 50f), "movida");
            Assert.IsTrue(_store.Positions.TryGetValue("a", out var saved), "salva ao soltar");
            Assert.AreEqual(window.layout.x, saved.x, Tolerance);
            Assert.AreEqual(window.layout.y, saved.y, Tolerance);

            // Solto o botão, o ponteiro não arrasta mais.
            Move(_mouse.position, ToScreen(from));
            yield return Frames();
            AssertAt(window, Start + new Vector2(60f, 50f), "parada depois de solta");
        }

        [UnityTest]
        public IEnumerator UiWindow_DragPastEdge_StopsAtEdge()
        {
            var window = NewWindow("a", Start);
            yield return Frames();

            yield return Drag(TitlePoint(window), new Vector2(1f, 1f));
            AssertAt(window, Vector2.zero, "borda de cima à esquerda");

            yield return Drag(TitlePoint(window), AreaSize + new Vector2(100f, 50f));
            AssertAt(window, AreaSize - window.layout.size, "borda de baixo à direita");
        }

        [UnityTest]
        public IEnumerator UiWindow_NotDraggable_DoesNotMove()
        {
            var window = NewWindow("a", Start);
            window.Draggable = false;
            yield return Frames();

            var from = TitlePoint(window);
            yield return Drag(from, from + new Vector2(60f, 50f));

            AssertAt(window, Start, "parada");
            Assert.IsEmpty(_store.Positions);
        }

        [UnityTest]
        public IEnumerator UiWindow_ClickOnCovered_BringsToFront()
        {
            var back = NewWindow("a", Start);
            var front = NewWindow("b", Start + new Vector2(40f, 40f));
            yield return Frames();
            Assert.AreSame(front, _layer[_layer.childCount - 1]);

            // Um ponto do corpo da de trás que a da frente não cobre.
            yield return Click(back.layout.position + new Vector2(10f, 30f));

            Assert.AreSame(back, _layer[_layer.childCount - 1]);
        }

        [UnityTest]
        public IEnumerator UiWindow_CloseButton_ClosesAndRaisesClosed()
        {
            var window = NewWindow("a", Start);
            yield return Frames();

            yield return Click(window.Q("window-close").worldBound.center);

            Assert.IsFalse(window.IsOpen);
            Assert.AreEqual(DisplayStyle.None, window.resolvedStyle.display);
            Assert.AreEqual(new[] { window }, _closed);
        }

        [UnityTest]
        public IEnumerator UiWindow_Minimize_HiddenByDefaultAndOnlyRaisesEvent()
        {
            var window = NewWindow("a", Start);
            int clicks = 0;
            window.MinimizeClicked += () => clicks++;
            yield return Frames();
            var button = window.Q("window-minimize");
            Assert.IsFalse(window.ShowMinimize);
            Assert.AreEqual(DisplayStyle.None, button.resolvedStyle.display);

            window.ShowMinimize = true;
            yield return Frames();
            var size = window.layout.size;
            Assert.Less(button.worldBound.x, window.Q("window-close").worldBound.x, "à esquerda do X");

            yield return Click(button.worldBound.center);
            Assert.AreEqual(1, clicks);

            var from = button.worldBound.center;
            yield return Drag(from, from + new Vector2(60f, 50f));

            AssertAt(window, Start, "o botão não arrasta");
            Assert.AreEqual(size, window.layout.size);
            Assert.IsTrue(window.IsOpen);
            Assert.IsEmpty(_store.Positions);
        }

        [UnityTest]
        public IEnumerator UiWindow_Grows_IsRepositionedWithoutSaving()
        {
            var window = NewWindow("a", AreaSize); // abre além do canto
            yield return Frames();
            AssertAt(window, AreaSize - window.layout.size, "presa ao abrir");

            window.Content[0].style.height = 160f;
            yield return Frames();

            AssertAt(window, AreaSize - window.layout.size, "presa ao crescer");
            Assert.IsEmpty(_store.Positions);
        }

        // SPEC-0026 FR-2; PLAN-0026 4.5.
        [UnityTest]
        public IEnumerator UiWindow_Collapsed_ShowsOnlyTitle_AndRestoresSize()
        {
            var window = NewWindow("a", Start);
            yield return Frames();
            var size = window.layout.size;
            var body = window.Content[0];
            Assert.AreSame(window.Q("window-footer"), window.Footer);
            Assert.IsFalse(window.Collapsed);

            window.Collapsed = true;
            yield return Frames();

            Assert.IsTrue(window.Collapsed);
            Assert.IsTrue(window.ClassListContains("ui-window--collapsed"));
            Assert.AreEqual(DisplayStyle.None, window.Content.resolvedStyle.display);
            Assert.AreEqual(DisplayStyle.None, window.Footer.resolvedStyle.display);
            Assert.AreEqual(window.Q("window-title-bar").layout.height, window.layout.height, Tolerance, "só o título");

            window.Collapsed = false;
            yield return Frames();

            Assert.IsFalse(window.ClassListContains("ui-window--collapsed"));
            Assert.AreEqual(DisplayStyle.Flex, window.Content.resolvedStyle.display);
            Assert.AreEqual(DisplayStyle.Flex, window.Footer.resolvedStyle.display);
            Assert.AreEqual(size, window.layout.size, "mesmo tamanho");
            Assert.AreSame(body, window.Content[0], "mesmo conteúdo");
        }

        [UnityTest]
        public IEnumerator UiWindow_AreaShrinks_StaysInside_OpenOrClosed()
        {
            var window = NewWindow("a", new Vector2(220f, 180f));
            window.Draggable = false; // continua presa na tela
            yield return Frames();

            Resize(new Vector2(320f, 240f));
            yield return Frames();
            AssertAt(window, new Vector2(320f, 240f) - window.layout.size, "aberta");

            _manager.Close(window);
            yield return Frames();
            Resize(new Vector2(260f, 200f));
            yield return Frames();
            _manager.Open(window);
            yield return Frames();

            AssertAt(window, new Vector2(260f, 200f) - window.layout.size, "reaberta");
        }
    }
}
