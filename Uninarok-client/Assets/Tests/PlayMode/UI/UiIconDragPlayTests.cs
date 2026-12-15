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
    // SPEC-0018 FR-7; PLAN-0018 4.6 e 6. Arrasto de ícone pelo mouse do Input System, com origem e destinos em janelas.
    public class UiIconDragPlayTests : InputTestFixture
    {
        const string FromId = "test.icondrag.from";
        const string ToId = "test.icondrag.to";
        const string FromKey = "Uninarok.UI.Window." + FromId;
        const string ToKey = "Uninarok.UI.Window." + ToId;
        const float Tolerance = 1.5f; // o layout arredonda para o pixel

        sealed class Target : IUiDropTarget
        {
            public bool Accept;
            public readonly List<object> Dropped = new List<object>();

            public bool Accepts(object payload) => Accept;
            public void Drop(object payload) => Dropped.Add(payload);
        }

        GameObject _go;
        UiSettings _settings;
        UiRoot _root;
        Mouse _mouse;
        Texture2D _texture;
        Sprite _icon;

        UiWindow _from;
        UiWindow _to;
        VisualElement _source;
        VisualElement _slot;
        VisualElement _plain;
        Target _target;
        object _payload;
        int _begins;
        int _clicks;
        readonly List<object> _outside = new List<object>();

        public override void Setup()
        {
            base.Setup();
            DeleteKeys();
            _mouse = InputSystem.AddDevice<Mouse>();
            _go = new GameObject("UI Root");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _settings = ScriptableObject.CreateInstance<UiSettings>();
            _root = _go.AddComponent<UiRoot>();
            _root.settings = _settings;
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _go.SetActive(true);

            _texture = new Texture2D(24, 24);
            _icon = Sprite.Create(_texture, new Rect(0f, 0f, 24f, 24f), Vector2.zero);
            _payload = new object();
            _begins = 0;
            _clicks = 0;
            _outside.Clear();

            _from = Window(FromId, new Vector2(20f, 20f));
            _to = Window(ToId, new Vector2(240f, 20f));
            _source = Box(_from.Content);
            Draggable(_source);
            _target = new Target { Accept = true };
            _slot = Box(_to.Content);
            _slot.userData = _target;
            _plain = Box(_to.Content); // janela que não é destino
        }

        [UnityTearDown]
        public IEnumerator TearDownDrag()
        {
            Object.Destroy(_go);
            yield return null;
            Object.Destroy(_settings);
            Object.Destroy(_icon);
            Object.Destroy(_texture);
            DeleteKeys();
        }

        static void DeleteKeys()
        {
            PlayerPrefs.DeleteKey(FromKey);
            PlayerPrefs.DeleteKey(ToKey);
        }

        UiWindow Window(string id, Vector2 position)
        {
            var window = new UiWindow(id, id, null);
            _root.Windows.Add(window, position);
            _root.Windows.Open(window);
            return window;
        }

        static VisualElement Box(VisualElement parent)
        {
            var box = new VisualElement();
            box.style.width = 40f;
            box.style.height = 40f;
            parent.Add(box);
            return box;
        }

        void Draggable(VisualElement source)
        {
            source.RegisterCallback<ClickEvent>(_ => _clicks++);
            _root.Drag.MakeDraggable(source, () =>
            {
                _begins++;
                return (_icon, _payload);
            }, _outside.Add);
        }

        VisualElement Ghost => _root.Overlay.Q("icon-drag-ghost");
        bool GhostShown => Ghost.resolvedStyle.display == DisplayStyle.Flex;
        Vector2 World => _root.HudLayer.layout.size - new Vector2(10f, 10f); // fora de qualquer janela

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

        IEnumerator MoveTo(Vector2 panel)
        {
            Move(_mouse.position, ToScreen(panel));
            yield return Frames(); // o evento chega à interface e o layout se atualiza
        }

        IEnumerator PressAt(Vector2 panel)
        {
            yield return MoveTo(panel);
            Press(_mouse.leftButton);
            yield return Frames();
        }

        IEnumerator LetGo()
        {
            Release(_mouse.leftButton);
            yield return Frames();
        }

        IEnumerator Drag(Vector2 from, Vector2 to)
        {
            yield return PressAt(from);
            yield return MoveTo(Vector2.Lerp(from, to, 0.5f));
            yield return MoveTo(to);
            yield return LetGo();
        }

        void AssertNothingHappened()
        {
            Assert.IsEmpty(_target.Dropped, "nada solto no destino");
            Assert.IsEmpty(_outside, "nada solto fora");
            Assert.IsFalse(GhostShown, "fantasma escondido");
        }

        [UnityTest]
        public IEnumerator UiIconDrag_TargetAccepts_ReceivesPayload()
        {
            yield return Frames();
            Vector2 to = _slot.worldBound.center;

            yield return PressAt(_source.worldBound.center);
            yield return MoveTo(to);

            Assert.IsTrue(GhostShown, "fantasma durante o arrasto");
            Assert.AreEqual(PickingMode.Ignore, Ghost.pickingMode);
            Assert.AreEqual(to.x, Ghost.worldBound.center.x, Tolerance, "segue o cursor (x)");
            Assert.AreEqual(to.y, Ghost.worldBound.center.y, Tolerance, "segue o cursor (y)");

            yield return LetGo();

            CollectionAssert.AreEqual(new[] { _payload }, _target.Dropped);
            Assert.IsEmpty(_outside);
            Assert.IsFalse(GhostShown);
            Assert.AreEqual(1, _begins);
            Assert.AreEqual(1, _root.Overlay.childCount, "um só fantasma");
        }

        [UnityTest]
        public IEnumerator UiIconDrag_TargetRefuses_NothingChanges()
        {
            _target.Accept = false;
            yield return Frames();

            yield return Drag(_source.worldBound.center, _slot.worldBound.center);

            Assert.AreEqual(1, _begins);
            AssertNothingHappened();
        }

        [UnityTest]
        public IEnumerator UiIconDrag_DroppedOnWorld_CallsDroppedOutside()
        {
            yield return Frames();

            yield return Drag(_source.worldBound.center, World);

            CollectionAssert.AreEqual(new[] { _payload }, _outside);
            Assert.IsEmpty(_target.Dropped);
            Assert.IsFalse(GhostShown);
        }

        [UnityTest]
        public IEnumerator UiIconDrag_OverWindowThatIsNotTarget_DoesNothing()
        {
            yield return Frames();

            yield return Drag(_source.worldBound.center, _plain.worldBound.center);

            Assert.AreEqual(1, _begins);
            AssertNothingHappened();
        }

        [UnityTest]
        public IEnumerator UiIconDrag_ClickWithoutDrag_ClicksAndDoesNotBegin()
        {
            yield return Frames();
            Vector2 at = _source.worldBound.center;

            yield return PressAt(at);
            yield return MoveTo(at + new Vector2(2f, 0f));
            yield return LetGo();

            Assert.AreEqual(1, _clicks);
            Assert.AreEqual(0, _begins);
            AssertNothingHappened();
        }

        [UnityTest]
        public IEnumerator UiIconDrag_NullPayload_DoesNotDragAndStillClicks()
        {
            _payload = null;
            yield return Frames();
            Vector2 at = _source.worldBound.center;

            yield return PressAt(at);
            yield return MoveTo(at + new Vector2(10f, 0f));
            Assert.IsFalse(GhostShown);
            yield return MoveTo(at + new Vector2(12f, 0f));
            yield return LetGo();

            Assert.AreEqual(1, _begins, "begin uma vez por gesto");
            Assert.AreEqual(1, _clicks);
            AssertNothingHappened();
        }

        [UnityTest]
        public IEnumerator UiIconDrag_DroppedOnOwnSource_DoesNotClick()
        {
            yield return Frames();
            Vector2 at = _source.worldBound.center;

            yield return PressAt(at);
            yield return MoveTo(at + new Vector2(10f, 0f));
            yield return MoveTo(at);
            yield return LetGo();

            Assert.AreEqual(1, _begins);
            Assert.AreEqual(0, _clicks);
            AssertNothingHappened();

            yield return PressAt(at);
            yield return LetGo();

            Assert.AreEqual(1, _clicks, "o clique seguinte volta a valer");
        }

        [UnityTest]
        public IEnumerator UiIconDrag_ButtonSource_DropDoesNotClickButNullPayloadDoes()
        {
            int invoked = 0;
            var button = new Button(() => invoked++);
            button.style.width = 40f;
            button.style.height = 40f;
            _from.Content.Add(button);
            Draggable(button);
            yield return Frames();
            Vector2 at = button.worldBound.center;

            yield return PressAt(at);
            yield return MoveTo(at + new Vector2(10f, 0f));
            yield return MoveTo(at);
            yield return LetGo();

            Assert.AreEqual(1, _begins);
            Assert.AreEqual(0, invoked, "Button.clicked depois de arrastar");
            Assert.AreEqual(0, _clicks, "ClickEvent depois de arrastar");

            _payload = null;
            yield return PressAt(at);
            yield return MoveTo(at + new Vector2(10f, 0f));
            yield return LetGo();

            Assert.AreEqual(2, _begins);
            Assert.AreEqual(1, invoked, "sem payload, clique comum");
        }

        [UnityTest]
        public IEnumerator UiIconDrag_ElementNotMarked_DoesNotDrag()
        {
            yield return Frames();

            yield return PressAt(_plain.worldBound.center);
            yield return MoveTo(_slot.worldBound.center);
            Assert.IsFalse(GhostShown);
            yield return LetGo();

            Assert.AreEqual(0, _begins);
            AssertNothingHappened();
        }

        [UnityTest]
        public IEnumerator UiIconDrag_PressOnChildOfSource_Drags()
        {
            var child = new VisualElement();
            child.style.width = 20f;
            child.style.height = 20f;
            _source.Add(child);
            int childClicks = 0;
            child.RegisterCallback<ClickEvent>(_ => childClicks++);
            yield return Frames();

            yield return PressAt(child.worldBound.center);
            yield return LetGo();
            Assert.AreEqual(1, childClicks, "clique no filho");

            yield return Drag(child.worldBound.center, _slot.worldBound.center);

            CollectionAssert.AreEqual(new[] { _payload }, _target.Dropped);
            Assert.AreEqual(1, childClicks);
        }

        [UnityTest]
        public IEnumerator UiIconDrag_SourceInWindowBehind_BringsItToFront()
        {
            yield return Frames();
            var layer = _from.parent;
            Assert.AreSame(_to, layer[layer.childCount - 1]);

            yield return Drag(_source.worldBound.center, _slot.worldBound.center);

            Assert.AreSame(_from, layer[layer.childCount - 1]);
            CollectionAssert.AreEqual(new[] { _payload }, _target.Dropped);
        }

        [UnityTest]
        public IEnumerator UiIconDrag_SlotInHudBlock_DoesNotMoveTheBlock()
        {
            var block = new VisualElement();
            block.style.width = 80f;
            block.style.height = 60f;
            _root.HudLayer.Add(block);
            block.AddManipulator(new UiDragMover(block, FromId + ".block", _root.Positions, new Vector2(20f, 200f)));
            var slot = Box(block);
            Draggable(slot);
            yield return Frames();
            Vector2 start = block.layout.position;

            yield return Drag(slot.worldBound.center, _slot.worldBound.center);

            Assert.AreEqual(start, block.layout.position);
            CollectionAssert.AreEqual(new[] { _payload }, _target.Dropped);
        }

        [UnityTest]
        public IEnumerator UiIconDrag_WindowClosedDuringDrag_Cancels()
        {
            yield return Frames();

            yield return PressAt(_source.worldBound.center);
            yield return MoveTo(World);
            _root.Windows.Close(_from);
            yield return Frames();

            Assert.IsFalse(GhostShown, "some ao fechar, sem esperar o mouse");
            yield return MoveTo(_slot.worldBound.center);
            yield return LetGo();
            AssertNothingHappened();
        }

        [UnityTest]
        public IEnumerator UiIconDrag_SourceRemovedDuringDrag_Cancels()
        {
            yield return Frames();

            yield return PressAt(_source.worldBound.center);
            yield return MoveTo(World);
            _source.RemoveFromHierarchy();
            yield return Frames();

            Assert.IsFalse(GhostShown);
            yield return MoveTo(_slot.worldBound.center);
            yield return LetGo();
            AssertNothingHappened();
        }

        [UnityTest]
        public IEnumerator UiIconDrag_CaptureLost_CancelsWithoutClick()
        {
            yield return Frames();
            Vector2 at = _source.worldBound.center;

            yield return PressAt(at);
            yield return MoveTo(World);
            _plain.CapturePointer(PointerId.mousePointerId);
            yield return MoveTo(at);
            _plain.ReleasePointer(PointerId.mousePointerId);
            yield return LetGo();

            Assert.AreEqual(0, _clicks);
            AssertNothingHappened();
        }

        [UnityTest]
        public IEnumerator UiIconDrag_CaptureStolenBeforeGhostGetsIt_DoesNotStick()
        {
            bool steal = true;
            // Roda depois do arrasto começar, no mesmo evento: o fantasma nunca chega a receber o ponteiro.
            _source.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!steal || _begins == 0) return;
                steal = false;
                _plain.CapturePointer(evt.pointerId);
            });
            yield return Frames();

            yield return PressAt(_source.worldBound.center);
            yield return MoveTo(World);
            yield return MoveTo(_slot.worldBound.center);

            Assert.AreEqual(1, _begins);
            Assert.IsFalse(steal, "a captura foi tomada");
            Assert.IsFalse(GhostShown, "o arrasto acabou");
            _plain.ReleasePointer(PointerId.mousePointerId);
            yield return LetGo();
            AssertNothingHappened();

            yield return Drag(_source.worldBound.center, _slot.worldBound.center);

            CollectionAssert.AreEqual(new[] { _payload }, _target.Dropped, "o arrasto seguinte funciona");
        }

        [UnityTest]
        public IEnumerator UiIconDrag_SecondButton_DoesNotDropAndLeftReleaseDoes()
        {
            yield return Frames();

            yield return PressAt(_source.worldBound.center);
            yield return MoveTo(_slot.worldBound.center);
            Press(_mouse.rightButton);
            yield return Frames();
            Release(_mouse.rightButton);
            yield return Frames();
            Assert.IsTrue(GhostShown, "o botão direito não encerra");
            Assert.IsEmpty(_target.Dropped);

            Press(_mouse.rightButton);
            yield return Frames();
            yield return LetGo();

            CollectionAssert.AreEqual(new[] { _payload }, _target.Dropped);
            Assert.IsFalse(GhostShown);
            Release(_mouse.rightButton);
            yield return null;
        }
    }
}
