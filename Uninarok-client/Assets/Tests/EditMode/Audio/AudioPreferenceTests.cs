using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using static Uninarok.Audio.Tests.MusicPlayerKit;
using Object = UnityEngine.Object;

namespace Uninarok.Audio.Tests
{
    // SPEC-0022 FR-19 (plano §4.9, §6): a música desligada e o ajuste dos sons. Escritos antes do código (T7.1): o que ainda
    // não existe (IMusicPlayer.Enabled e SoundSystem.SetSfx) é achado por nome, por reflexão.
    public sealed class AudioPreferenceTests
    {
        MusicPlayerKit _kit;
        SoundCategory _ambient;

        [SetUp]
        public void SetUp() => _kit = new MusicPlayerKit();

        [TearDown]
        public void TearDown()
        {
            SoundSystem.Shutdown();
            if (_ambient != null) Object.DestroyImmediate(_ambient);
            _kit.Dispose();
        }

        static PropertyInfo EnabledProperty()
        {
            var property = typeof(IMusicPlayer).GetProperty("Enabled");
            Assert.IsNotNull(property, "IMusicPlayer sem Enabled");
            return property;
        }

        static bool Enabled(IMusicPlayer player) => (bool)EnabledProperty().GetValue(player);

        static void Enable(IMusicPlayer player, bool on) => EnabledProperty().SetValue(player, on);

        static void SetSfx(bool on, float volume)
        {
            var method = typeof(SoundSystem).GetMethod("SetSfx",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(bool), typeof(float) }, null);
            Assert.IsNotNull(method, "SoundSystem sem SetSfx(bool, float)");
            method.Invoke(null, new object[] { on, volume });
        }

        // ---- música (T7.2) ----

        [Test, Ignore("pending T7.2")]
        public void Music_IsEnabledByDefault()
        {
            Assert.IsTrue(Enabled(_kit.Start()));
        }

        [Test, Ignore("pending T7.2")]
        public void Disabled_StopsTheTrack_AndEnterMapLoadsNothing()
        {
            var player = _kit.Start();
            _kit.Settle("prontera");

            Enable(player, false);
            _kit.Run(2f);
            _kit.AssertEmpty();
            int loads = _kit.Loader.TotalLoads;

            player.LeaveMap();
            _kit.Run(1f);
            _kit.Settle("prt_fild08");

            _kit.AssertEmpty();
            Assert.IsFalse(Enabled(player), "Enabled sobrevive a EnterMap");
            Assert.AreEqual(loads, _kit.Loader.TotalLoads);
            Assert.AreEqual(0, _kit.Loader.HeldCount);
        }

        // A música do login é pedida por PlayTrack, fora de mapa.
        [Test, Ignore("pending T7.2")]
        public void Disabled_TheLoginTrack_DoesNotPlay()
        {
            var player = _kit.Start();
            Enable(player, false);

            player.PlayTrack("01.mp3");
            _kit.Run(2f);

            _kit.AssertEmpty();
        }

        [Test, Ignore("pending T7.2")]
        public void EnabledAgain_PlaysTheNextMap()
        {
            var player = _kit.Start();
            Enable(player, false);
            _kit.Settle("prontera");

            Enable(player, true);
            player.LeaveMap();
            _kit.Settle("prt_fild08");

            _kit.AssertPlaying(Field);
        }

        // ---- sons (T7.2) ----

        // As categorias do asset do jogo, com volumes padrão diferentes para se ver que o ajuste é sobre o de cada uma.
        SoundCentre BootWithAllCategories()
        {
            var settings = _kit.Sound.Settings;
            _ambient = ScriptableObject.CreateInstance<SoundCategory>();
            _ambient.Id = "ambient";
            _ambient.Output = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Settings/Audio/Mixers/Ambient.mixer")
                .FindMatchingGroups("Master")[0];
            _ambient.VolumeParameter = "AmbientVolume";
            settings.Categories = new[]
            {
                new CategoryVolume { Category = _kit.Sound.Effects, Volume = 0.8f },
                new CategoryVolume { Category = _kit.Sound.Units, Volume = 0.6f },
                new CategoryVolume { Category = _kit.Sound.Ui, Volume = 1f },
                new CategoryVolume { Category = _ambient, Volume = 0.5f },
                new CategoryVolume { Category = _kit.Category, Volume = 0.7f },
            };
            settings.MusicTable = _kit.Table;
            settings.MusicCategory = _kit.Category;
            settings.AmbientCategory = _ambient;
            settings.SourceAmbient = settings.SourceUi;

            SoundSystem.Boot(settings);
            Assert.IsNotNull(SoundSystem.Game);
            return SoundSystem.Game;
        }

        void AssertVolumes(SoundCentre centre, float effects, float units, float ui, float ambient, string when)
        {
            Assert.AreEqual(effects, centre.VolumeOf(_kit.Sound.Effects), 1e-4f, "efeitos, " + when);
            Assert.AreEqual(units, centre.VolumeOf(_kit.Sound.Units), 1e-4f, "unidades, " + when);
            Assert.AreEqual(ui, centre.VolumeOf(_kit.Sound.Ui), 1e-4f, "interface, " + when);
            Assert.AreEqual(ambient, centre.VolumeOf(_ambient), 1e-4f, "ambiente, " + when);
            Assert.AreEqual(0.7f, centre.VolumeOf(_kit.Category), 1e-4f, "a música não muda, " + when);
        }

        [Test, Ignore("pending T7.2")]
        public void SetSfx_ActsOnTheSoundCategories_OverTheirDefaults_AndNotOnTheMusic()
        {
            var centre = BootWithAllCategories();

            SetSfx(false, 1f);
            AssertVolumes(centre, 0f, 0f, 0f, 0f, "desligado");

            SetSfx(true, 0.5f);
            AssertVolumes(centre, 0.4f, 0.3f, 0.5f, 0.25f, "pela metade");

            SetSfx(true, 0.5f);
            AssertVolumes(centre, 0.4f, 0.3f, 0.5f, 0.25f, "repetido, sem acumular");

            SetSfx(true, 1f);
            AssertVolumes(centre, 0.8f, 0.6f, 1f, 0.5f, "inteiro");
        }
    }
}
