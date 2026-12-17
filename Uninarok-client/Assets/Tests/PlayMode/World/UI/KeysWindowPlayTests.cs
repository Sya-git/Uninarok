using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-15 a FR-17 (plano §4.8, §4.10, §6): a janela de atalhos com um UiRoot de verdade e o teclado do Input System.
    // Captura, Esc cancela, tecla reservada recusada, conflito pede confirmação, Padrão da aba confirma; e o slot 1 remapeado pela
    // janela usa a skill, com o tooltip do slot mostrando a tecla nova (o HotbarBinder do ConsumerKeyFixture).
    public sealed class KeysWindowPlayTests : ConsumerKeyFixture
    {
        sealed class FakeScreen : IScreenDriver
        {
            public IReadOnlyList<Vector2Int> Resolutions { get; } = new[] { new Vector2Int(800, 600) };
            public Vector2Int Current { get; private set; } = new Vector2Int(800, 600);
            public bool Fullscreen { get; private set; }
            public void Apply(Vector2Int size, bool fullscreen) { Current = size; Fullscreen = fullscreen; }
        }

        sealed class FakeVideoPrefs : IVideoPrefs
        {
            public Vector2Int Size { get; set; } = new Vector2Int(800, 600);
            public bool Fullscreen { get; set; }
            public bool HasValue { get; set; }
        }

        sealed class FakeOptionsPrefs : IGameOptionsPrefs
        {
            public int Get(string key, int fallback) => fallback;
            public void Set(string key, int value) { }
        }

        GameOptionsBinder _options;

        // O jogo montado (sessão, barra de atalhos) mais o GameOptionsBinder ligado ao mesmo KeyBindings.
        IEnumerator StartKeys()
        {
            yield return StartHotbar();

            GameObject go = TestObject("Options Binder");
            var world = go.AddComponent<WorldBootstrap>();
            world.Keys = _keys;
            _options = go.AddComponent<GameOptionsBinder>();
            _options.World = world;
            _options.Root = _root;
            _options.Ui = _ui;
            _options.GameTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsGame.uxml");
            _options.KeysTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsKeys.uxml");
            _options.KeyRowTree = Load<VisualTreeAsset>("Assets/UI/Options/KeyRow.uxml");
            _options.Style = Load<StyleSheet>("Assets/UI/Options/Options.uss");
            _options.Prefs = new FakeOptionsPrefs();
            _options.VideoFactory = () => new VideoModel(new FakeScreen(), new FakeVideoPrefs(), 0.1f);
            go.SetActive(true);
            _options.Open(OptionsWindow.Keys);
            yield return InputFrames();
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        UiWindow Window => _root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(OptionsWindowKeys.Id);

        VisualElement RowOf(string title)
        {
            VisualElement row = Window.Content.Query<VisualElement>(className: "options__key-row")
                .Where(r => r.Q<Label>("action").text == title).First();
            Assert.IsNotNull(row, title);
            return row;
        }

        Label KeyOf(string title) => RowOf(title).Q<Label>("key");

        static void Click(VisualElement button)
        {
            using (NavigationSubmitEvent evt = NavigationSubmitEvent.GetPooled())
            {
                evt.target = button;
                button.SendEvent(evt);
            }
        }

        void ClickChange(string title) => Click(RowOf(title).Q<Button>("change"));

        void ClickDialog(string text)
        {
            Button button = _root.ModalLayer.Query<Button>().Where(b => b.text == text).First();
            Assert.IsNotNull(button, text);
            Click(button);
        }

        // Aperta e solta uma tecla, com os quadros que a janela e o teclado preso precisam para soltar.
        IEnumerator Type(UnityEngine.InputSystem.Controls.ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return InputFrames(3);
        }

        [UnityTest]
        public IEnumerator Window_ListsOnlyTheTabActions_AndSwitchesTabs()
        {
            yield return StartKeys();

            Assert.IsTrue(Window.IsOpen);
            Assert.AreEqual("1", KeyOf("Slot 1").text);
            Assert.AreEqual(KeyActions.BarSlotCount + KeyActions.BarFunctionCount,
                Window.Content.Query<VisualElement>(className: "options__key-row").ToList().Count);

            Click(Window.Content.Q<Button>("tab-emotes"));
            Assert.AreEqual(KeyActions.Count - KeyActions.EmoteList,
                Window.Content.Query<VisualElement>(className: "options__key-row").ToList().Count);
            Assert.IsNotNull(RowOf("Macro 1"));
            Click(Window.Content.Q<Button>("tab-interface"));
            Assert.AreEqual(_keys.Label(KeyActions.Status), KeyOf("Janela de status").text);
        }

        [UnityTest]
        public IEnumerator Capture_AssignsTheNextKey_AndShowsThePrompt()
        {
            yield return StartKeys();

            ClickChange("Slot 1");
            Assert.AreEqual(OptionsWindowKeys.Capturing, KeyOf("Slot 1").text);
            Assert.IsTrue(_root.Keyboard.Held, "o teclado fica preso durante a captura");

            yield return Type(_keyboard.pKey);

            Assert.AreEqual(new KeyChord(Key.P), _keys.Chord(KeyActions.BarSlot(0)));
            Assert.AreEqual("P", KeyOf("Slot 1").text);
            Assert.IsFalse(_root.Keyboard.Held, "solta a captura depois");
        }

        [UnityTest]
        public IEnumerator Capture_WithAlt_AssignsTheChord()
        {
            yield return StartKeys();

            ClickChange("Slot 2");
            Press(_keyboard.leftAltKey);
            yield return null;
            yield return Type(_keyboard.semicolonKey);
            Release(_keyboard.leftAltKey);
            yield return InputFrames(1);

            Assert.AreEqual(new KeyChord(Key.Semicolon, alt: true), _keys.Chord(KeyActions.BarSlot(1)));
        }

        [UnityTest]
        public IEnumerator Escape_CancelsTheCapture_AndKeepsTheKey()
        {
            yield return StartKeys();

            ClickChange("Slot 1");
            yield return Type(_keyboard.escapeKey);

            Assert.AreEqual(new KeyChord(Key.Digit1), _keys.Chord(KeyActions.BarSlot(0)));
            Assert.AreEqual("1", KeyOf("Slot 1").text, "a linha volta à tecla de antes");
            Assert.IsTrue(Window.IsOpen, "o Esc cancela a captura e não fecha a janela");
            Assert.IsFalse(_root.Keyboard.Held);
        }

        [UnityTest]
        public IEnumerator Reserved_IsRefused_WithAOneLineNotice_AndTheCaptureGoesOn()
        {
            yield return StartKeys();

            ClickChange("Slot 1");
            yield return Type(_keyboard.f11Key);

            Assert.AreEqual(new KeyChord(Key.Digit1), _keys.Chord(KeyActions.BarSlot(0)));
            StringAssert.Contains("reservada", Window.Content.Q<Label>("notice").text);
            Assert.AreEqual(OptionsWindowKeys.Capturing, KeyOf("Slot 1").text, "a captura segue");

            yield return Type(_keyboard.pKey);
            Assert.AreEqual(new KeyChord(Key.P), _keys.Chord(KeyActions.BarSlot(0)));
        }

        [UnityTest]
        public IEnumerator Conflict_AsksBeforeTakingTheKeyFromTheOtherAction()
        {
            yield return StartKeys();

            ClickChange("Slot 1");
            yield return Type(_keyboard.digit2Key);

            Assert.IsTrue(_root.Dialogs.IsOpen, "a tecla já é do Slot 2");
            Assert.AreEqual(new KeyChord(Key.Digit1), _keys.Chord(KeyActions.BarSlot(0)), "nada muda antes do OK");

            ClickDialog("Cancelar");
            Assert.AreEqual(new KeyChord(Key.Digit1), _keys.Chord(KeyActions.BarSlot(0)));
            Assert.AreEqual(new KeyChord(Key.Digit2), _keys.Chord(KeyActions.BarSlot(1)));

            ClickChange("Slot 1");
            yield return Type(_keyboard.digit2Key);
            ClickDialog("OK");

            Assert.AreEqual(new KeyChord(Key.Digit2), _keys.Chord(KeyActions.BarSlot(0)));
            Assert.IsTrue(_keys.Chord(KeyActions.BarSlot(1)).IsNone, "a outra ação fica sem tecla");
            Assert.AreEqual("2", KeyOf("Slot 1").text);
            Assert.AreEqual("—", KeyOf("Slot 2").text);
        }

        [UnityTest]
        public IEnumerator Default_RestoresTheTab_OnlyAfterConfirm()
        {
            yield return StartKeys();
            _keys.Assign(KeyActions.BarSlot(0), new KeyChord(Key.P));
            _keys.Assign(KeyActions.Status, new KeyChord(Key.K, alt: true));

            Click(Window.Content.Q<Button>("reset"));
            Assert.IsTrue(_root.Dialogs.IsOpen, "o Padrão pede confirmação");
            Assert.AreEqual("P", KeyOf("Slot 1").text, "nada muda antes do OK");
            ClickDialog("Cancelar");
            Assert.AreEqual("P", KeyOf("Slot 1").text);

            Click(Window.Content.Q<Button>("reset"));
            ClickDialog("OK");
            Assert.AreEqual("1", KeyOf("Slot 1").text);
            Assert.AreEqual(new KeyChord(Key.K, alt: true), _keys.Chord(KeyActions.Status), "só a aba aberta volta ao padrão");
        }

        [UnityTest]
        public IEnumerator Slot1Remapped_UsesTheSkill_AndTheTooltipShowsTheNewKey()
        {
            yield return StartKeys();

            ClickChange("Slot 1");
            yield return Type(_keyboard.pKey);

            Assert.AreEqual("P", _binder.View.KeyLabel(0), "o tooltip do slot mostra a tecla nova");
            yield return Tap(_keyboard.pKey, Bash);
            yield return Tap(_keyboard.digit1Key, 0);
        }
    }
}
