using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.CameraRig;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-8 a FR-13 (plano §4.3, §4.5): o que foi guardado vale já no Awake, sem sessão de mapa.
    public sealed class GameOptionsBinderPlayTests
    {
        sealed class FakeScreen : IScreenDriver
        {
            public readonly List<(Vector2Int, bool)> Applied = new List<(Vector2Int, bool)>();
            public IReadOnlyList<Vector2Int> Resolutions { get; } = new[] { new Vector2Int(800, 600), new Vector2Int(1280, 720) };
            public Vector2Int Current => new Vector2Int(800, 600);
            public bool Fullscreen => false;
            public void Apply(Vector2Int size, bool fullscreen) => Applied.Add((size, fullscreen));
        }

        sealed class FakeVideoPrefs : IVideoPrefs
        {
            public Vector2Int Size { get; set; } = new Vector2Int(1280, 720);
            public bool Fullscreen { get; set; }
            public bool HasValue { get; set; } = true;
        }

        static readonly string[] Keys =
        {
            "Uninarok.Options." + GameOptions.VolumeKeyOf(SoundChannel.Music),
            "Uninarok.Options." + GameOptions.OnKeyOf(SoundChannel.Music),
            "Uninarok.Options." + GameOptions.KeyOf(GameOption.FarZoom),
            "Uninarok.Options." + GameOptions.KeyOf(GameOption.MuteUnfocused),
            "Uninarok.chat.bgm",
        };

        readonly Dictionary<string, int?> _saved = new Dictionary<string, int?>();
        IMusicPlayer _music;
        bool _enabled, _mute;
        float _volume;
        GameObject _go;

        [SetUp]
        public void SetUp()
        {
            foreach (string key in Keys)
            {
                _saved[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
                PlayerPrefs.DeleteKey(key);
            }

            _music = SoundSystem.Music;
            _enabled = _music.Enabled;
            _volume = _music.Volume;
            _mute = _music.MuteWhenUnfocused;
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
            foreach (var pair in _saved)
            {
                if (pair.Value.HasValue) PlayerPrefs.SetInt(pair.Key, pair.Value.Value);
                else PlayerPrefs.DeleteKey(pair.Key);
            }

            _music.Enabled = _enabled;
            _music.Volume = _volume;
            _music.MuteWhenUnfocused = _mute;
        }

        // Inativo até ligar os campos: o Awake só roda na ativação. O Start do mundo não chega a rodar (destruído antes).
        GameOptionsBinder Create(out FakeScreen screen, out FakeVideoPrefs videoPrefs, RoCamera camera = null)
        {
            _go = new GameObject("Options");
            _go.SetActive(false);
            var world = _go.AddComponent<WorldBootstrap>();
            world.CameraRig = camera;
            var binder = _go.AddComponent<GameOptionsBinder>();
            binder.World = world;
            FakeScreen fakeScreen = screen = new FakeScreen();
            FakeVideoPrefs fakePrefs = videoPrefs = new FakeVideoPrefs();
            binder.VideoFactory = () => new VideoModel(fakeScreen, fakePrefs);
            _go.SetActive(true);
            return binder;
        }

        [Test]
        public void MusicVolume40_Saved_ReachesSoundSystemOnAwake()
        {
            _music.Enabled = true;
            Assert.IsTrue(_music.Enabled, "sem o player de música do jogo");
            PlayerPrefs.SetInt(Keys[0], 40);

            GameOptionsBinder binder = Create(out _, out _);

            Assert.AreEqual(40, binder.World.Options.Volume(SoundChannel.Music));
            Assert.AreEqual(40f / GameOptions.MaxVolume, _music.Volume, 0.02f);
        }

        [Test]
        public void LegacyBgmOff_IsAppliedOnAwake()
        {
            _music.Enabled = true;
            Assert.IsTrue(_music.Enabled, "sem o player de música do jogo");
            PlayerPrefs.SetInt("Uninarok.chat.bgm", 0);

            Create(out _, out _);

            Assert.IsFalse(_music.Enabled);
        }

        [Test]
        public void MuteUnfocused_Saved_IsAppliedToMusic()
        {
            PlayerPrefs.SetInt(Keys[3], 1);

            Create(out _, out _);

            Assert.IsTrue(_music.MuteWhenUnfocused);
        }

        [Test]
        public void SavedVideo_IsAppliedOnAwake()
        {
            Create(out FakeScreen screen, out _);

            Assert.That(screen.Applied, Is.EqualTo(new[] { (new Vector2Int(1280, 720), false) }));
        }

        [Test]
        public void Changed_FarZoom_ReachesTheCamera()
        {
            var cameraGo = new GameObject("Rig");
            try
            {
                var camera = cameraGo.AddComponent<RoCamera>();
                GameOptionsBinder binder = Create(out _, out _, camera);
                Assert.IsFalse(camera.FarZoom);

                binder.World.Options.Set(GameOption.FarZoom, true);

                Assert.IsTrue(camera.FarZoom);
            }
            finally
            {
                Object.DestroyImmediate(cameraGo);
            }
        }
    }
}
