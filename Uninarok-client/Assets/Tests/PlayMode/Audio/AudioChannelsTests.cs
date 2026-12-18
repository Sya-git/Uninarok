using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Audio.Testing;
using Object = UnityEngine.Object;

namespace Uninarok.Audio.PlayTests
{
    // SPEC-0024 FR-12, plano 4.4. Um SoundCentre de verdade com mixer falso, mais os players falsos de música e ambiente:
    // cada canal escala só a sua categoria.
    public sealed class AudioChannelsTests
    {
        readonly List<Object> _owned = new List<Object>();
        SoundSettings _settings;
        SoundCategory _effects, _units, _ui;
        SoundCentre _centre;
        FakeMusicPlayer _music;
        FakeAmbientPlayer _ambient;

        [SetUp]
        public void SetUp()
        {
            SoundSystem.ResetChannelWarnings();
            _effects = Category("effects");
            _units = Category("units");
            _ui = Category("ui");
            _settings = Make<SoundSettings>();
            _settings.Categories = new[]
            {
                new CategoryVolume { Category = _effects, Volume = 0.8f },
                new CategoryVolume { Category = _units, Volume = 0.5f },
                new CategoryVolume { Category = _ui, Volume = 1f },
            };
            _settings.Source3D = Source("Source3D", 1f);
            _settings.SourceUi = Source("SourceUi", 0f);
            _settings.Warm3D = 1;
            _settings.WarmUi = 1;
            Build();
            _music = new FakeMusicPlayer();
            _ambient = new FakeAmbientPlayer();
        }

        [TearDown]
        public void TearDown()
        {
            try { _centre?.Dispose(); } catch (System.NotImplementedException) { }
            foreach (var o in _owned) if (o != null) Object.DestroyImmediate(o);
            _owned.Clear();
        }

        void Build()
        {
            var root = new GameObject("AudioChannelsTests root");
            _owned.Add(root);
            var clock = new ManualSoundClock();
            _centre = new SoundCentre(_settings, new FakeSoundClipLoader(clock), new FakeSoundMixerLevels(), clock, root.transform, 1);
        }

        T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _owned.Add(o);
            return o;
        }

        SoundCategory Category(string id)
        {
            var c = Make<SoundCategory>();
            c.Id = id;
            return c;
        }

        AudioSource Source(string name, float spatialBlend)
        {
            var go = new GameObject(name);
            _owned.Add(go);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            return source;
        }

        void Set(SoundChannel channel, bool on, float volume) =>
            SoundSystem.ApplyChannel(_centre, _music, _ambient, channel, on, volume);

        [Test]
        public void Effects_ScalesOnlyTheEffectsCategory_FR12()
        {
            Set(SoundChannel.Effects, true, 0.5f);
            Assert.AreEqual(0.4f, _centre.VolumeOf(_effects), 0.0001f);
            Assert.AreEqual(0.5f, _centre.VolumeOf(_units), 0.0001f, "unidades intactas");
            Assert.AreEqual(1f, _centre.VolumeOf(_ui), 0.0001f, "interface intacta");
            Assert.AreEqual(1f, _centre.MasterVolume, 0.0001f);
            Assert.AreEqual(1f, _ambient.Volume);
        }

        [Test]
        public void Units_ScalesOnlyTheUnitsCategory_FR12()
        {
            Set(SoundChannel.Units, true, 0.5f);
            Assert.AreEqual(0.25f, _centre.VolumeOf(_units), 0.0001f);
            Assert.AreEqual(1f, _centre.VolumeOf(_ui), 0.0001f);
            Assert.AreEqual(0.8f, _centre.VolumeOf(_effects), 0.0001f);
        }

        [Test]
        public void Interface_Off_SilencesOnlyTheUiCategory_FR12()
        {
            Set(SoundChannel.Interface, false, 1f);
            Assert.AreEqual(0f, _centre.VolumeOf(_ui), 0.0001f);
            Assert.AreEqual(0.8f, _centre.VolumeOf(_effects), 0.0001f);
            Assert.AreEqual(0.5f, _centre.VolumeOf(_units), 0.0001f);
        }

        [Test]
        public void General_ScalesTheMasterOnly_FR12()
        {
            Set(SoundChannel.General, true, 0.3f);
            Assert.AreEqual(0.3f, _centre.MasterVolume, 0.0001f);
            Assert.AreEqual(0.8f, _centre.VolumeOf(_effects), 0.0001f);
            Set(SoundChannel.General, false, 0.3f);
            Assert.AreEqual(0f, _centre.MasterVolume, 0.0001f);
        }

        [Test]
        public void MusicOff_DoesNotChangeTheEffects_FR12()
        {
            Set(SoundChannel.Effects, true, 0.5f);
            float before = _centre.VolumeOf(_effects);

            Set(SoundChannel.Music, false, 0.7f);

            Assert.IsFalse(_music.Enabled);
            Assert.AreEqual(0.7f, _music.Volume, 0.0001f);
            Assert.AreEqual(before, _centre.VolumeOf(_effects), 0.0001f);
            Assert.AreEqual(1f, _centre.MasterVolume, 0.0001f);
            Assert.AreEqual(0.5f, _centre.VolumeOf(_units), 0.0001f);
        }

        [Test]
        public void Ambient_OffGivesZero_OnGivesTheVolume_FR12()
        {
            Set(SoundChannel.Ambient, false, 0.6f);
            Assert.AreEqual(0f, _ambient.Volume);
            Set(SoundChannel.Ambient, true, 0.6f);
            Assert.AreEqual(0.6f, _ambient.Volume, 0.0001f);
            Assert.AreEqual(0.8f, _centre.VolumeOf(_effects), 0.0001f);
        }

        [Test]
        public void MissingCategory_WarnsOnFirstUseOnly_AndChangesNothing_FR12()
        {
            _settings.Categories = new[] { new CategoryVolume { Category = _effects, Volume = 0.8f } };
            Build();

            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Audio\] .*'ui'"));
            Set(SoundChannel.Interface, true, 0.5f);
            Set(SoundChannel.Interface, true, 0.2f);   // segundo uso: sem novo aviso (LogAssert falharia)

            Assert.AreEqual(0.8f, _centre.VolumeOf(_effects), 0.0001f);
            Assert.AreEqual(1f, _centre.VolumeOf(_ui), 0.0001f, "categoria fora do asset: volume padrão");
        }
    }
}
