using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Audio;
using Uninarok.UI;
using Uninarok.World.UI;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-8 a FR-10, FR-13, FR-14 (plano §4.10, §6): as janelas de opções com um UiRoot de verdade. Parte jogo: as caixas
    // refletem o GameOptions, um /nc com a janela aberta atualiza a caixa e o Padrão só restaura depois do OK.
    public sealed class OptionsWindowsPlayTests
    {
        sealed class FakeScreen : IScreenDriver
        {
            public IReadOnlyList<Vector2Int> Resolutions { get; } = new[] { new Vector2Int(800, 600) };
            public Vector2Int Current => new Vector2Int(800, 600);
            public bool Fullscreen => false;
            public void Apply(Vector2Int size, bool fullscreen) { }
        }

        sealed class FakeVideoPrefs : IVideoPrefs
        {
            public Vector2Int Size { get; set; } = new Vector2Int(800, 600);
            public bool Fullscreen { get; set; }
            public bool HasValue { get; set; }
        }

        sealed class FakePrefs : IGameOptionsPrefs
        {
            public int Get(string key, int fallback) => fallback;
            public void Set(string key, int value) { }
        }

        static readonly GameOption[] Shown =
        {
            GameOption.Effects, GameOption.Shake, GameOption.Miss, GameOption.MonsterHp,
            GameOption.NoCtrl, GameOption.NoShift, GameOption.ConfineMouse, GameOption.FarZoom,
        };

        readonly List<Object> _created = new List<Object>();
        GameObject _uiGo, _binderGo;
        UiRoot _root;
        GameOptionsBinder _binder;

        T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        [SetUp]
        public void SetUp()
        {
            _uiGo = new GameObject("Options UI");
            _uiGo.SetActive(false);
            var document = _uiGo.AddComponent<UIDocument>();
            document.panelSettings = Load<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = _uiGo.AddComponent<UiRoot>();
            var settings = ScriptableObject.CreateInstance<UiSettings>();
            _created.Add(settings);
            _root.settings = settings;
            _root.skin = Load<UiSkin>("Assets/Data/UI/UiSkin.asset");
            _root.windowStyles = Load<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = Load<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = Load<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            _uiGo.SetActive(true);

            // Inativo até ligar os campos: o Awake só roda na ativação.
            _binderGo = new GameObject("Options Binder");
            _binderGo.SetActive(false);
            var world = _binderGo.AddComponent<WorldBootstrap>();
            _binder = _binderGo.AddComponent<GameOptionsBinder>();
            _binder.World = world;
            _binder.Root = _root;
            _binder.GameTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsGame.uxml");
            _binder.Style = Load<StyleSheet>("Assets/UI/Options/Options.uss");
            _binder.Prefs = new FakePrefs();
            _binder.VideoFactory = () => new VideoModel(new FakeScreen(), new FakeVideoPrefs());
            _binderGo.SetActive(true);
        }

        [UnityTearDown]
        public IEnumerator TearDownWindows()
        {
            Object.Destroy(_binderGo);
            Object.Destroy(_uiGo);
            yield return null;
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        GameOptions Options => _binder.World.Options;

        UiWindow Window => _root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(OptionsWindowGame.Id);

        Toggle BoxOf(GameOption option) => Window.Content.Q<Toggle>("opt-" + option.ToString().ToLowerInvariant());

        void ClickButton(VisualElement button)
        {
            using (NavigationSubmitEvent evt = NavigationSubmitEvent.GetPooled())
            {
                evt.target = button;
                button.SendEvent(evt);
            }
        }

        void ClickDialog(string text)
        {
            Button button = _root.ModalLayer.Query<Button>().Where(b => b.text == text).First();
            Assert.IsNotNull(button, text);
            ClickButton(button);
        }

        [UnityTest]
        public IEnumerator Game_BoxesReflectOptions_AndWriteBack()
        {
            Options.Set(GameOption.NoCtrl, true);
            Options.Set(GameOption.Shake, false);
            _binder.Open(OptionsWindow.Game);
            yield return null;

            Assert.IsTrue(Window.IsOpen);
            foreach (GameOption option in Shown) Assert.AreEqual(Options.Get(option), BoxOf(option).value, option.ToString());

            // Marcar a caixa muda a opção (FR-8, FR-9, FR-10).
            BoxOf(GameOption.FarZoom).value = true;
            BoxOf(GameOption.MonsterHp).value = false;
            Assert.IsTrue(Options.Get(GameOption.FarZoom));
            Assert.IsFalse(Options.Get(GameOption.MonsterHp));
        }

        [UnityTest]
        public IEnumerator Game_NcCommand_UpdatesTheOpenBox()
        {
            _binder.Open(OptionsWindow.Game);
            yield return null;
            Assert.IsFalse(BoxOf(GameOption.NoCtrl).value);

            // O /nc é o Toggle do mesmo GameOptions (FR-14).
            Options.Toggle(GameOption.NoCtrl);

            Assert.IsTrue(BoxOf(GameOption.NoCtrl).value, "a janela aberta relê no Changed");
        }

        [UnityTest]
        public IEnumerator Game_Default_RestoresOnlyAfterConfirm()
        {
            Options.Set(GameOption.Effects, false);
            Options.Set(GameOption.NoShift, true);
            _binder.Open(OptionsWindow.Game);
            yield return null;

            ClickButton(Window.Content.Q<Button>("reset"));
            Assert.IsTrue(_root.Dialogs.IsOpen, "o Padrão pede confirmação");
            Assert.IsFalse(Options.Get(GameOption.Effects), "nada muda antes do OK");

            // Cancelar não restaura.
            ClickDialog("Cancelar");
            Assert.IsFalse(Options.Get(GameOption.Effects));
            Assert.IsTrue(Options.Get(GameOption.NoShift));

            ClickButton(Window.Content.Q<Button>("reset"));
            ClickDialog("OK");
            Assert.IsTrue(Options.Get(GameOption.Effects));
            Assert.IsFalse(Options.Get(GameOption.NoShift));
            Assert.IsTrue(BoxOf(GameOption.Effects).value);
            Assert.IsFalse(BoxOf(GameOption.NoShift).value);
        }

        [UnityTest]
        public IEnumerator Game_Toggle_OpensAndClosesTheWindow()
        {
            _binder.Toggle(OptionsWindow.Game);
            yield return null;
            Assert.IsTrue(Window.IsOpen);

            _binder.Toggle(OptionsWindow.Game);
            yield return null;
            Assert.IsFalse(Window.IsOpen);
        }
    }
}
