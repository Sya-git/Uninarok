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
    // refletem o GameOptions, um /nc com a janela aberta atualiza a caixa e o Padrão só restaura depois do OK. Parte áudio:
    // cada barra muda o canal certo (e se ouve na hora), a caixa liga e desliga o canal e o Padrão confirma antes.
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
        IMusicPlayer _music;
        bool _musicEnabled, _musicMute;
        float _musicVolume;

        T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        [SetUp]
        public void SetUp()
        {
            // O áudio vai ao SoundSystem real: o estado da música é devolvido no fim.
            _music = SoundSystem.Music;
            _musicEnabled = _music.Enabled;
            _musicVolume = _music.Volume;
            _musicMute = _music.MuteWhenUnfocused;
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
            _binder.AudioTree = Load<VisualTreeAsset>("Assets/UI/Options/OptionsAudio.uxml");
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
            _music.Enabled = _musicEnabled;
            _music.Volume = _musicVolume;
            _music.MuteWhenUnfocused = _musicMute;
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

        // ----- Áudio (FR-12, FR-13) -----

        static readonly SoundChannel[] Channels =
        {
            SoundChannel.General, SoundChannel.Music, SoundChannel.Ambient,
            SoundChannel.Effects, SoundChannel.Units, SoundChannel.Interface,
        };

        UiWindow AudioWindow => _root.GetComponent<UIDocument>().rootVisualElement.Q<UiWindow>(OptionsWindowAudio.Id);

        VisualElement RowOf(SoundChannel channel) => AudioWindow.Content.Q("row-" + channel.ToString().ToLowerInvariant());

        [UnityTest]
        public IEnumerator Audio_Opens_WithSixRowsReflectingTheOptions()
        {
            Options.SetOn(SoundChannel.Ambient, false);
            Options.SetVolume(SoundChannel.Units, 33);
            Options.Set(GameOption.MuteUnfocused, true);
            _binder.Open(OptionsWindow.Audio);
            yield return null;

            Assert.IsTrue(AudioWindow.IsOpen);
            foreach (SoundChannel channel in Channels)
            {
                VisualElement row = RowOf(channel);
                Assert.IsNotNull(row, channel.ToString());
                Assert.AreEqual(Options.IsOn(channel), row.Q<Toggle>("on").value, channel.ToString());
                Assert.AreEqual(Options.Volume(channel), Mathf.RoundToInt(row.Q<Slider>("volume").value), channel.ToString());
            }

            Assert.IsTrue(AudioWindow.Content.Q<Toggle>("opt-muteunfocused").value);
        }

        [UnityTest]
        public IEnumerator Audio_Slider_ChangesTheRightChannel_AndIsHeardAtOnce()
        {
            _music.Enabled = true;
            Assert.IsTrue(_music.Enabled, "sem o player de música do jogo");
            _binder.Open(OptionsWindow.Audio);
            yield return null;

            RowOf(SoundChannel.Music).Q<Slider>("volume").value = 40;

            Assert.AreEqual(40, Options.Volume(SoundChannel.Music));
            foreach (SoundChannel channel in Channels)
                if (channel != SoundChannel.Music) Assert.AreEqual(GameOptions.MaxVolume, Options.Volume(channel), channel.ToString());
            Assert.AreEqual(40f / GameOptions.MaxVolume, _music.Volume, 0.02f, "o mixer recebe na hora");
        }

        [UnityTest]
        public IEnumerator Audio_Toggles_TurnTheChannelOff_AndMuteUnfocusedReachesMusic()
        {
            _binder.Open(OptionsWindow.Audio);
            yield return null;

            RowOf(SoundChannel.Effects).Q<Toggle>("on").value = false;
            Assert.IsFalse(Options.IsOn(SoundChannel.Effects));
            Assert.IsTrue(Options.IsOn(SoundChannel.Music), "os canais são independentes");

            AudioWindow.Content.Q<Toggle>("opt-muteunfocused").value = true;
            Assert.IsTrue(Options.Get(GameOption.MuteUnfocused));
            Assert.IsTrue(_music.MuteWhenUnfocused);
        }

        [UnityTest]
        public IEnumerator Audio_ChangedElsewhere_UpdatesTheOpenControls()
        {
            _binder.Open(OptionsWindow.Audio);
            yield return null;

            Options.SetVolume(SoundChannel.Interface, 12);
            Options.SetOn(SoundChannel.General, false);

            Assert.AreEqual(12, Mathf.RoundToInt(RowOf(SoundChannel.Interface).Q<Slider>("volume").value));
            Assert.IsFalse(RowOf(SoundChannel.General).Q<Toggle>("on").value);
        }

        [UnityTest]
        public IEnumerator Audio_Default_RestoresOnlyAfterConfirm()
        {
            Options.SetVolume(SoundChannel.Music, 10);
            Options.SetOn(SoundChannel.Units, false);
            Options.Set(GameOption.MuteUnfocused, true);
            Options.Set(GameOption.Shake, false);
            _binder.Open(OptionsWindow.Audio);
            yield return null;

            ClickButton(AudioWindow.Content.Q<Button>("reset"));
            Assert.IsTrue(_root.Dialogs.IsOpen, "o Padrão pede confirmação");
            Assert.AreEqual(10, Options.Volume(SoundChannel.Music), "nada muda antes do OK");

            ClickDialog("Cancelar");
            Assert.AreEqual(10, Options.Volume(SoundChannel.Music));

            ClickButton(AudioWindow.Content.Q<Button>("reset"));
            ClickDialog("OK");
            Assert.AreEqual(GameOptions.MaxVolume, Options.Volume(SoundChannel.Music));
            Assert.IsTrue(Options.IsOn(SoundChannel.Units));
            Assert.IsFalse(Options.Get(GameOption.MuteUnfocused));
            Assert.IsFalse(Options.Get(GameOption.Shake), "o Padrão do áudio não toca nas opções de jogo");
            Assert.AreEqual(GameOptions.MaxVolume, Mathf.RoundToInt(RowOf(SoundChannel.Music).Q<Slider>("volume").value));
            Assert.IsTrue(RowOf(SoundChannel.Units).Q<Toggle>("on").value);
        }

        [UnityTest]
        public IEnumerator Audio_Toggle_OpensAndClosesTheWindow()
        {
            _binder.Toggle(OptionsWindow.Audio);
            yield return null;
            Assert.IsTrue(AudioWindow.IsOpen);

            _binder.Toggle(OptionsWindow.Audio);
            yield return null;
            Assert.IsFalse(AudioWindow.IsOpen);
        }
    }
}
