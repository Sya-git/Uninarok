using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.UI;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-2, FR-15 (plano §5, §6): o menu do jogo e as quatro janelas de opções abertos e parados não alocam por frame.
    // Mede o nosso código por frame (RestartPromptView.Update, GameOptionsBinder.Update, que chama o Update da janela de atalhos
    // e o prazo do vídeo); o trabalho interno do painel do UI Toolkit fica fora do delegado medido. Mesma medição dos outros
    // testes de alocação: GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity, então conta o marcador "GC.Alloc".
    public sealed class MenuIdleAllocationTests : InputTestFixture
    {
        sealed class FakeScreen : IScreenDriver
        {
            public IReadOnlyList<Vector2Int> Resolutions { get; } = new[] { new Vector2Int(800, 600), new Vector2Int(1280, 720) };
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

        sealed class FakePrefs : IGameOptionsPrefs
        {
            public int Get(string key, int fallback) => fallback;
            public void Set(string key, int value) { }
        }

        const int WarmUpFrames = 20;
        const int MeasuredFrames = 120;

        readonly List<Object> _created = new List<Object>();
        WorldBootstrapPlayTests.Rig _rig;
        GameObject _uiGo, _binderGo, _menuGo;
        UiRoot _root;
        GameOptionsBinder _binder;
        RestartPromptView _view;

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _rig = new WorldBootstrapPlayTests.Rig();

            _uiGo = new GameObject("Idle UI");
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

            _menuGo = new GameObject("Idle Menu");
            _menuGo.SetActive(false);
            var menuDocument = _menuGo.AddComponent<UIDocument>();
            menuDocument.panelSettings = Load<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            menuDocument.visualTreeAsset = Load<VisualTreeAsset>("Assets/UI/RestartPrompt.uxml");
            _view = _menuGo.AddComponent<RestartPromptView>();
            _view.World = _rig.World;
            _menuGo.SetActive(true);

            // Inativo até ligar os campos: o Awake só roda na ativação.
            _binderGo = new GameObject("Idle Options Binder");
            _binderGo.SetActive(false);
            _binder = _binderGo.AddComponent<GameOptionsBinder>();
            _binder.World = _rig.World;
            _binder.Root = _root;
            _binder.GameTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsGame.uxml");
            _binder.AudioTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsAudio.uxml");
            _binder.VideoTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsVideo.uxml");
            _binder.KeysTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsKeys.uxml");
            _binder.KeyRowTree = Load<VisualTreeAsset>("Assets/UI/Options/KeyRow.uxml");
            _binder.Style = Load<StyleSheet>("Assets/UI/Options/Options.uss");
            _binder.Prefs = new FakePrefs();
            _binder.VideoFactory = () => new VideoModel(new FakeScreen(), new FakeVideoPrefs(), 0.1f);
            _binderGo.SetActive(true);
        }

        [UnityTearDown]
        public IEnumerator TearDownIdle()
        {
            Object.Destroy(_binderGo);
            Object.Destroy(_menuGo);
            Object.Destroy(_uiGo);
            _rig.Dispose();
            yield return null;
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        static Action PerFrame(object target)
            => (Action)Delegate.CreateDelegate(typeof(Action), target,
                target.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public));

        UiWindow WindowOf(string id) => _root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(id);

        // FR-2, FR-15: menu e as quatro janelas abertos, parados; o Update de cada um não aloca em nenhum frame medido.
        [UnityTest]
        public IEnumerator MenuAndFourWindows_OpenAndIdle_AllocateNothingPerFrame()
        {
            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            for (int i = 0; i < 3; i++) yield return null;

            Assert.IsTrue(_view.TryEscape());
            _binder.Open(OptionsWindow.Game);
            _binder.Open(OptionsWindow.Video);
            _binder.Open(OptionsWindow.Audio);
            _binder.Open(OptionsWindow.Keys);
            for (int i = 0; i < 5; i++) yield return null;

            // Sem isto o zero não provaria nada: o menu e as quatro janelas estão mesmo na tela.
            Assert.IsTrue(_view.Shown, "menu aberto");
            foreach (string id in new[] { OptionsWindowGame.Id, OptionsWindowVideo.Id, OptionsWindowAudio.Id, OptionsWindowKeys.Id })
                Assert.IsTrue(WindowOf(id).IsOpen, id);

            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");
            Action menu = PerFrame(_view), options = PerFrame(_binder);
            Action tick = () => { menu(); options(); };
            for (int f = 0; f < WarmUpFrames; f++) { tick(); yield return null; }

            int allocating = 0;
            for (int f = 0; f < MeasuredFrames; f++)
            {
                if (Allocates(tick)) allocating++;
                yield return null;
            }
            Debug.Log($"[Menu] zero-allocation: {allocating} of {MeasuredFrames} frames allocated");
            Assert.AreEqual(0, allocating, $"frames do menu e das janelas que alocam, de {MeasuredFrames} (FR-2, FR-15)");
        }
    }
}
