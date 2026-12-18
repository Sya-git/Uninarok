using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-18, FR-2 (plano §4.10): Alt+O abre e fecha a janela de jogo; o botão Opções da tela e o atalho abrem a mesma
    // janela; o botão Atalhos abre a janela de teclas; o atalho não vale fora do jogo. Teclado do Input System, UiRoot de verdade.
    public sealed class AltOptionsPlayTests : ConsumerKeyFixture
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

        sealed class MemoryBasicInfoPrefs : IBasicInfoPrefs
        {
            public bool Compact { get; set; }
            public bool MenuOpen { get; set; } = true;
        }

        GameOptionsBinder _options;
        BasicInfoBinder _basicInfo;

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        // O jogo montado mais o BasicInfoBinder e o GameOptionsBinder ligados ao mesmo KeyBindings.
        IEnumerator StartOptions()
        {
            yield return StartHotbar();

            GameObject go = TestObject("Basic Info Binder");
            _basicInfo = go.AddComponent<BasicInfoBinder>();
            _basicInfo.Root = _root;
            _basicInfo.Style = Load<StyleSheet>("Assets/UI/BasicInfo/BasicInfo.uss");
            _basicInfo.Skin = Load<BasicInfoSkin>("Assets/Data/UI/BasicInfoSkin.asset");
            _basicInfo.WindowTree = Load<VisualTreeAsset>("Assets/UI/BasicInfo/BasicInfo.uxml");
            _basicInfo.UseSources(_session, null, () => true, () => true, new MemoryBasicInfoPrefs(), null, _keys);
            go.SetActive(true);

            go = TestObject("Options Binder");
            var world = go.AddComponent<WorldBootstrap>();
            world.Keys = _keys;
            _options = go.AddComponent<GameOptionsBinder>();
            _options.World = world;
            _options.Root = _root;
            _options.Ui = _ui;
            _options.BasicInfo = _basicInfo;
            _options.GameTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsGame.uxml");
            _options.KeysTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsKeys.uxml");
            _options.KeyRowTree = Load<VisualTreeAsset>("Assets/UI/Options/KeyRow.uxml");
            _options.Style = Load<StyleSheet>("Assets/UI/Options/Options.uss");
            _options.Prefs = new FakeOptionsPrefs();
            _options.VideoFactory = () => new VideoModel(new FakeScreen(), new FakeVideoPrefs(), 0.1f);
            go.SetActive(true);
            yield return InputFrames();
        }

        UiWindow WindowOf(string id) => _root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(id);

        bool IsOpen(string id)
        {
            UiWindow window = WindowOf(id);
            return window != null && window.IsOpen;
        }

        static void Click(VisualElement button)
        {
            using (NavigationSubmitEvent evt = NavigationSubmitEvent.GetPooled())
            {
                evt.target = button;
                button.SendEvent(evt);
            }
        }

        // Alt apertado, a tecla apertada e solta, Alt solto.
        IEnumerator AltTap(ButtonControl key)
        {
            Press(_keyboard.leftAltKey);
            yield return InputFrames(1);
            Press(key);
            yield return null;
            yield return InputFrames(1);
            Release(key);
            yield return InputFrames(1);
            Release(_keyboard.leftAltKey);
            yield return InputFrames(1);
        }

        [UnityTest]
        public IEnumerator AltO_OpensAndClosesTheGameWindow()
        {
            yield return StartOptions();
            Assert.IsFalse(IsOpen(OptionsWindowGame.Id));

            yield return AltTap(_keyboard.oKey);
            Assert.IsTrue(IsOpen(OptionsWindowGame.Id), "Alt+O abre");
            yield return AltTap(_keyboard.oKey);
            Assert.IsFalse(IsOpen(OptionsWindowGame.Id), "Alt+O fecha");
        }

        [UnityTest]
        public IEnumerator OptionsButton_AndTheShortcut_OpenTheSameWindow()
        {
            yield return StartOptions();

            Button button = _root.HudLayer.Q<Button>("menu-options");
            Assert.IsNotNull(button);
            StringAssert.Contains("(" + _keys.Label(KeyActions.Options) + ")", button.tooltip);

            Click(button);
            yield return InputFrames(1);
            Assert.IsTrue(IsOpen(OptionsWindowGame.Id), "o botão abre");
            UiWindow byButton = WindowOf(OptionsWindowGame.Id);

            yield return AltTap(_keyboard.oKey);
            Assert.IsFalse(byButton.IsOpen, "o atalho fecha a mesma janela");
            yield return AltTap(_keyboard.oKey);
            Assert.AreSame(byButton, WindowOf(OptionsWindowGame.Id), "só existe uma janela de jogo");
            Assert.IsTrue(byButton.IsOpen);
        }

        [UnityTest]
        public IEnumerator ShortcutsButton_OpensTheKeysWindow()
        {
            yield return StartOptions();

            Click(_root.HudLayer.Q<Button>("menu-shortcuts"));
            yield return InputFrames(1);
            Assert.IsTrue(IsOpen(OptionsWindowKeys.Id));
            Assert.IsFalse(IsOpen(OptionsWindowGame.Id));
        }

        [UnityTest]
        public IEnumerator AltO_Remapped_ReplacesTheDefault()
        {
            yield return StartOptions();
            Assert.AreEqual(KeyAssign.Assigned, _keys.Assign(KeyActions.Options, new KeyChord(Key.Semicolon, alt: true)));

            yield return AltTap(_keyboard.oKey);
            Assert.IsFalse(IsOpen(OptionsWindowGame.Id), "a antiga não abre");
            yield return AltTap(_keyboard.semicolonKey);
            Assert.IsTrue(IsOpen(OptionsWindowGame.Id), "a nova abre");
        }

        [UnityTest]
        public IEnumerator AltO_OutsideTheGame_DoesNothing()
        {
            yield return StartOptions();
            typeof(UiWorldBinder).GetProperty(nameof(UiWorldBinder.InGame)).SetValue(_ui, false);

            yield return AltTap(_keyboard.oKey);
            Assert.IsFalse(IsOpen(OptionsWindowGame.Id), "sem ShortcutsAllowed o atalho não age");
        }
    }
}
