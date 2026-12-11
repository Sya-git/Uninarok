using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Uninarok.Audio.Testing;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-5, FR-10, plan 4.7. The shipped assets (Assets/Settings/Audio): every category's output
    // mixer exposes its volume parameter and routes into Master.mixer's Master group, Master.mixer exposes
    // MasterVolume, and a source the centre starts with the real settings routes to its category's Output.
    // SPEC-0016 FR-5, plano 4.1, D11: a música sai pelo mixer da categoria; o volume do jogador vai só para o mixer
    // e o da faixa para a fonte.
    // SPEC-0016 FR-8: o mesmo vale para o ambiente (categoria própria sob o master; volume do marcador na fonte).
    public sealed class SoundMixerRoutingTests
    {
        const string SettingsPath = "Assets/Settings/Audio/SoundSettings.asset";
        const string MasterPath = "Assets/Settings/Audio/Mixers/Master.mixer";

        static SoundSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(SettingsPath);
            Assert.IsNotNull(settings, "shipped SoundSettings missing");
            return settings;
        }

        static HashSet<string> Exposed(AudioMixer mixer)
        {
            var names = new HashSet<string>();
            var so = new SerializedObject(mixer);
            var list = so.FindProperty("m_ExposedParameters");
            Assert.IsNotNull(list, "mixer has no m_ExposedParameters: " + mixer.name);
            for (int i = 0; i < list.arraySize; i++)
                names.Add(list.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue);
            return names;
        }

        [Test]
        public void EachCategoryOutputMixer_ExposesItsVolumeParameter_FR5()
        {
            var settings = LoadSettings();
            Assert.Greater(settings.Categories.Length, 0);
            foreach (var entry in settings.Categories)
            {
                var category = entry.Category;
                Assert.IsNotNull(category.Output, category.Id + " has no Output");
                Assert.IsTrue(Exposed(category.Output.audioMixer).Contains(category.VolumeParameter),
                    category.Id + " mixer does not expose " + category.VolumeParameter);
            }
        }

        [Test]
        public void EachCategoryMixer_RoutesIntoMasterMixersMasterGroup_FR5()
        {
            var settings = LoadSettings();
            var master = AssetDatabase.LoadAssetAtPath<AudioMixer>(MasterPath);
            Assert.IsNotNull(master, "Master.mixer missing");
            var masterGroup = master.FindMatchingGroups("Master")[0];
            Assert.AreSame(master, settings.MasterMixer);

            foreach (var entry in settings.Categories)
            {
                var mixer = entry.Category.Output.audioMixer;
                var root = mixer.FindMatchingGroups("Master")[0];
                var so = new SerializedObject(mixer);
                var parent = so.FindProperty("m_OutputGroup");
                Assert.IsNotNull(parent, "no m_OutputGroup on " + mixer.name);
                Assert.AreSame(masterGroup, parent.objectReferenceValue,
                    entry.Category.Id + " mixer does not output to Master.mixer's Master group");
                Assert.AreSame(root, entry.Category.Output);
            }
        }

        [Test]
        public void MasterMixer_ExposesMasterVolume_FR5()
        {
            var settings = LoadSettings();
            Assert.IsTrue(Exposed(settings.MasterMixer).Contains(settings.MasterVolumeParameter));
            Assert.AreEqual("MasterVolume", settings.MasterVolumeParameter);
        }

        [Test]
        public void ShippedSettings_WireTheMusic_WithTheCategoryAtVolumeOne_FR5()
        {
            var settings = LoadSettings();
            Assert.IsNotNull(settings.MusicTable, "MusicTable");
            Assert.IsNotNull(settings.MusicCategory, "MusicCategory");
            Assert.AreEqual("music", settings.MusicCategory.Id);
            Assert.AreEqual("MusicVolume", settings.MusicCategory.VolumeParameter);
            int index = System.Array.FindIndex(settings.Categories, c => c.Category == settings.MusicCategory);
            Assert.GreaterOrEqual(index, 0, "music is not in Categories");
            Assert.AreEqual(1f, settings.Categories[index].Volume);
        }

        [Test]
        public void MusicPlayerVolume_WritesOnlyTheMixerParameter_AndLeavesTheSource_FR5()
        {
            var settings = LoadSettings();
            using (var kit = new SoundCentreKit())
            using (var centre = new SoundCentre(settings, kit.Loader, kit.Mixers, kit.Clock, kit.RootObject.transform, 1))
            using (var music = new MusicPlayer(settings.MusicTable, settings.MusicCategory, settings.SourceUi, centre,
                new FakeMusicClipLoader(kit.Clock), kit.Clock, kit.RootObject.transform))
            {
                Assert.IsTrue(music.PlayTrack(settings.MusicTable.Tracks[0].File));
                for (int i = 0; i < 40; i++)
                {
                    kit.Clock.NowSeconds += 0.05;
                    music.Tick();
                }

                Assert.AreSame(settings.MusicCategory.Output, music.Source.outputAudioMixerGroup);
                float sourceVolume = music.Source.volume;
                Assert.AreEqual(settings.MusicTable.Tracks[0].Volume, sourceVolume, 0.0001f);
                kit.Mixers.Sets.Clear();

                music.Volume = 0.5f;
                music.Tick();

                Assert.AreEqual(1, kit.Mixers.Sets.Count);
                Assert.AreSame(settings.MusicCategory.Output.audioMixer, kit.Mixers.Sets[0].mixer);
                Assert.AreEqual("MusicVolume", kit.Mixers.Sets[0].parameter);
                Assert.AreEqual(SoundMixerLevel.ToDecibels(0.5f), kit.Mixers.Sets[0].decibels, 0.0001f);
                Assert.AreEqual(0.5f, music.Volume);
                Assert.AreEqual(sourceVolume, music.Source.volume);
            }
        }

        [Test]
        public void MusicTrackVolume_GoesToTheSource_FR5()
        {
            using (var kit = new MusicPlayerKit())
            {
                kit.Start();
                kit.Settle("prontera");

                Assert.AreEqual(0.8f, kit.SourceVolume, 0.0001f);
            }
        }

        [Test]
        public void ShippedSettings_WireTheAmbient_WithTheCategoryAtVolumeOne_FR8()
        {
            var settings = LoadSettings();
            Assert.IsNotNull(settings.AmbientCategory, "AmbientCategory");
            Assert.IsNotNull(settings.SourceAmbient, "SourceAmbient");
            Assert.AreEqual("ambient", settings.AmbientCategory.Id);
            Assert.AreEqual("AmbientVolume", settings.AmbientCategory.VolumeParameter);
            Assert.AreNotSame(settings.MusicCategory.Output.audioMixer, settings.AmbientCategory.Output.audioMixer);
            int index = System.Array.FindIndex(settings.Categories, c => c.Category == settings.AmbientCategory);
            Assert.GreaterOrEqual(index, 0, "ambient is not in Categories");
            Assert.AreEqual(1f, settings.Categories[index].Volume);
        }

        [Test]
        public void AmbientPlayerVolume_WritesOnlyTheMixerParameter_AndLeavesTheSource_FR8()
        {
            var settings = LoadSettings();
            using (var kit = new SoundCentreKit())
            using (var centre = new SoundCentre(settings, kit.Loader, kit.Mixers, kit.Clock, kit.RootObject.transform, 1))
            using (var ambient = new AmbientPlayer(settings.AmbientCategory, settings.SourceAmbient, centre, kit.Clock,
                kit.RootObject.transform, new System.Random(1), 0f))
            {
                ambient.Begin(new[] { new AmbientSource(settings.Catalog.Keys[0], Vector3.zero, 0.5f, 20f, 4f) });
                centre.Tick();
                ambient.Tick();

                var source = ambient.SourceAt(0);
                Assert.AreSame(settings.AmbientCategory.Output, source.outputAudioMixerGroup);
                float sourceVolume = source.volume;
                Assert.AreEqual(0.5f * settings.Catalog.Cues[0].BaseVolume, sourceVolume, 0.0001f);
                kit.Mixers.Sets.Clear();

                ambient.Volume = 0.5f;
                centre.Tick();
                ambient.Tick();

                Assert.AreEqual(1, kit.Mixers.Sets.Count);
                Assert.AreSame(settings.AmbientCategory.Output.audioMixer, kit.Mixers.Sets[0].mixer);
                Assert.AreEqual("AmbientVolume", kit.Mixers.Sets[0].parameter);
                Assert.AreEqual(SoundMixerLevel.ToDecibels(0.5f), kit.Mixers.Sets[0].decibels, 0.0001f);
                Assert.AreEqual(0.5f, ambient.Volume);
                Assert.AreEqual(sourceVolume, source.volume);
            }
        }

        [Test]
        public void SourceStartedByTheCentre_WithRealSettings_OutputsToItsCategoryOutput_FR5_FR10()
        {
            var settings = LoadSettings();
            using (var kit = new SoundCentreKit())
            {
                var centre = new SoundCentre(settings, kit.Loader, kit.Mixers, kit.Clock, kit.RootObject.transform, 1);
                centre.Listener = kit.Listener;
                try
                {
                    foreach (var entry in settings.Categories)
                    {
                        var cue = kit.Cue("route-" + entry.Category.Id);
                        cue.Category = entry.Category;
                        centre.Preload(new[] { cue });
                        centre.Tick();

                        kit.Clock.NowSeconds += 1.0;
                        centre.PlayAt(cue, Vector3.zero);
                        centre.Tick();

                        var active = kit.Active();
                        Assert.Greater(active.Count, 0, entry.Category.Id + ": no source started");
                        Assert.AreSame(entry.Category.Output, active[active.Count - 1].outputAudioMixerGroup);
                    }
                }
                finally
                {
                    try { centre.Dispose(); } catch (System.NotImplementedException) { }
                }
            }
        }
    }
}
