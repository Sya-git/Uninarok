using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-5, FR-10, plan 4.7. The shipped assets (Assets/Settings/Audio): every category's output
    // mixer exposes its volume parameter and routes into Master.mixer's Master group, Master.mixer exposes
    // MasterVolume, and a source the centre starts with the real settings routes to its category's Output.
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
