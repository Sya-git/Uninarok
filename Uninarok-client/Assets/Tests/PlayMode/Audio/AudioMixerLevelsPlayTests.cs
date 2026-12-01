using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;
using Uninarok.Audio.Testing;

namespace Uninarok.Audio.PlayTests
{
    // SPEC-0013 FR-5, FR-12, plan 4.7. The real AudioMixerLevels against the shipped mixers: SetFloat only works
    // in play mode with an audio device, so the adapter is covered here and not in the EditMode suite.
    public sealed class AudioMixerLevelsPlayTests
    {
        const string SettingsPath = "Assets/Settings/Audio/SoundSettings.asset";

        SoundSettings _settings;
        AudioMixerLevels _levels;

        [SetUp]
        public void SetUp()
        {
            _settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(SettingsPath);
            Assert.IsNotNull(_settings, "shipped SoundSettings missing");
            _levels = new AudioMixerLevels();
        }

        // The four exposed parameters: MasterVolume on Master.mixer and one per category mixer.
        IEnumerable<(AudioMixer mixer, string parameter)> Parameters()
        {
            yield return (_settings.MasterMixer, _settings.MasterVolumeParameter);
            foreach (var entry in _settings.Categories)
                yield return (entry.Category.Output.audioMixer, entry.Category.VolumeParameter);
        }

        [Test]
        public void Set_ReturnsTrueForTheFourExposedParameters_AndGetFloatReadsTheValueBack_FR5()
        {
            int count = 0;
            float db = -3f;
            foreach (var (mixer, parameter) in Parameters())
            {
                count++;
                Assert.IsTrue(_levels.Set(mixer, parameter, db), parameter);
                Assert.IsTrue(mixer.GetFloat(parameter, out var read), parameter);
                Assert.AreEqual(db, read, 0.0001f, parameter);
                db -= 7f;
            }
            Assert.AreEqual(4, count, "master plus three categories");
        }

        [Test]
        public void Set_UnknownParameter_ReturnsFalseWithOneWarning_FR5()
        {
            var mixer = _settings.MasterMixer;
            int warnings = 0;
            void OnLog(string message, string stack, LogType type)
            {
                if (type == LogType.Warning && message.StartsWith("[Audio]") && message.Contains("NoSuchParameter")) warnings++;
            }

            Application.logMessageReceived += OnLog;
            try
            {
                Assert.IsFalse(_levels.Set(mixer, "NoSuchParameter", -10f));
                Assert.IsFalse(_levels.Set(mixer, "NoSuchParameter", -20f));
            }
            finally { Application.logMessageReceived -= OnLog; }
            Assert.AreEqual(1, warnings, "one warning per mixer and parameter");
        }

        [Test]
        public void FirstTick_WritesTheSettingsDefaultVolumes_FR12()
        {
            // A copy of the shipped settings with the units default at 0.5; the others keep the shipped defaults.
            var settings = Object.Instantiate(_settings);
            var units = settings.DefaultCategory;
            var categories = (CategoryVolume[])settings.Categories.Clone();
            for (int i = 0; i < categories.Length; i++)
                if (categories[i].Category == units) categories[i].Volume = 0.5f;
            settings.Categories = categories;

            var root = new GameObject("AudioMixerLevelsPlayTests root");
            var clock = new ManualSoundClock();
            var centre = new SoundCentre(settings, new FakeSoundClipLoader(clock), _levels, clock, root.transform, 1);
            try
            {
                // Park every parameter away from its default so the write is observable.
                foreach (var (mixer, parameter) in Parameters()) Assert.IsTrue(mixer.SetFloat(parameter, -33f));

                centre.Tick();

                Assert.IsTrue(settings.MasterMixer.GetFloat(settings.MasterVolumeParameter, out var master));
                Assert.AreEqual(0f, master, 0.001f, "master default 1");
                bool sawUnits = false;
                foreach (var entry in categories)
                {
                    var c = entry.Category;
                    Assert.IsTrue(c.Output.audioMixer.GetFloat(c.VolumeParameter, out var read), c.Id);
                    Assert.AreEqual(SoundMixerLevel.ToDecibels(entry.Volume), read, 0.001f, c.Id);
                    if (c == units)
                    {
                        sawUnits = true;
                        Assert.AreEqual(-6.02f, read, 0.01f, "units default 0.5");
                    }
                }
                Assert.IsTrue(sawUnits);
            }
            finally
            {
                try { centre.Dispose(); } catch (System.NotImplementedException) { }
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(settings);
            }
        }
    }
}
