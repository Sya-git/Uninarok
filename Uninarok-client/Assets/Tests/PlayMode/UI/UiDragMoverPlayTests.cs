using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Uninarok.UI.PlayTests
{
    // SPEC-0018 FR-1, FR-2; PLAN-0018 4.1 e 6. Um bloco sem título na HudLayer, movido pelo mouse do Input System.
    public class UiDragMoverPlayTests : InputTestFixture
    {
        const string Id = "test.dragmover.block";
        const string Key = "Uninarok.UI.Window." + Id;
        const float Tolerance = 1.5f; // o layout arredonda para o pixel
        static readonly Vector2 Start = new Vector2(40f, 40f);

        GameObject _go;
        UiSettings _settings;
        UiRoot _root;
        Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            PlayerPrefs.DeleteKey(Key);
            _mouse = InputSystem.AddDevice<Mouse>();
            _go = new GameObject("UI Root");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _settings = ScriptableObject.CreateInstance<UiSettings>();
            _root = _go.AddComponent<UiRoot>();
            _root.settings = _settings;
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _go.SetActive(true);
        }

        [UnityTearDown]
        public IEnumerator TearDownBlock()
        {
            Object.Destroy(_go);
            yield return null;
            Object.Destroy(_settings);
            PlayerPrefs.DeleteKey(Key);
        }

        VisualElement NewBlock(Vector2 position)
        {
            var block = new VisualElement { name = Id };
            block.style.width = 120f;
            block.style.height = 40f;
            _root.HudLayer.Add(block);
            block.AddManipulator(new UiDragMover(block, Id, _root.Positions, position));
            return block;
        }

        Vector2 Area => _root.HudLayer.layout.size;

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Posição de painel (y para baixo) em pixels de tela (y para cima).
        Vector2 ToScreen(Vector2 panel)
        {
            var panelSize = _root.HudLayer.panel.visualTree.layout.size;
            return new Vector2(panel.x * Screen.width / panelSize.x, Screen.height - panel.y * Screen.height / panelSize.y);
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

        static void AssertAt(VisualElement block, Vector2 expected, string message)
        {
            Assert.AreEqual(expected.x, block.layout.x, Tolerance, message + " (x)");
            Assert.AreEqual(expected.y, block.layout.y, Tolerance, message + " (y)");
        }

        [UnityTest]
        public IEnumerator UiDragMover_Block_MovesAndIsRemembered()
        {
            var block = NewBlock(Start);
            yield return Frames();

            var from = block.worldBound.center;
            yield return Drag(from, from + new Vector2(60f, 50f));

            AssertAt(block, Start + new Vector2(60f, 50f), "movido");
            Assert.IsTrue(_root.Positions.TryLoad(Id, out var saved), "salvo ao soltar");
            Assert.AreEqual(block.layout.x, saved.x, Tolerance);
            Assert.AreEqual(block.layout.y, saved.y, Tolerance);

            block.RemoveFromHierarchy();
            var again = NewBlock(Start);
            yield return Frames();

            AssertAt(again, saved, "reaberto na posição guardada");
        }

        [UnityTest]
        public IEnumerator UiDragMover_DragPastEdge_StaysOnScreen()
        {
            var block = NewBlock(Start);
            yield return Frames();

            yield return Drag(block.worldBound.center, new Vector2(1f, 1f));
            AssertAt(block, Vector2.zero, "borda de cima à esquerda");

            yield return Drag(block.worldBound.center, Area - Vector2.one);
            AssertAt(block, Area - block.layout.size, "borda de baixo à direita");
        }

        [UnityTest]
        public IEnumerator UiDragMover_Grows_IsRepositionedWithoutSaving()
        {
            var block = NewBlock(new Vector2(10000f, 10000f)); // abre além do canto
            yield return Frames();
            AssertAt(block, Area - block.layout.size, "preso ao abrir");

            block.style.height = 100f;
            yield return Frames();

            AssertAt(block, Area - block.layout.size, "preso ao crescer");
            Assert.IsFalse(_root.Positions.TryLoad(Id, out _));
        }

        [UnityTest]
        public IEnumerator UiDragMover_ChildButton_DoesNotMoveTheBlock()
        {
            var block = NewBlock(Start);
            var button = new Button();
            button.style.width = 40f;
            button.style.height = 20f;
            block.Add(button);
            yield return Frames();

            var from = button.worldBound.center;
            yield return Drag(from, from + new Vector2(60f, 50f));

            AssertAt(block, Start, "parado");
            Assert.IsFalse(_root.Positions.TryLoad(Id, out _));
        }
    }
}
