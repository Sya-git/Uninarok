using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Audio.Editor;
using Uninarok.Audio.Testing;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-1, FR-2, FR-10: the import pipeline on dropped synthetic wavs (plan 6).
    // The postprocessor and the cue sync work on delayCall, so each case waits for its outcome.
    // Settings are read through the importer's sample settings, never the obsolete property.
    public sealed class SoundImportPostprocessTests
    {
        const string AudioRoot = "Assets/Audio";
        const string CatalogPath = "Assets/Data/Audio/SoundCatalog.asset";
        const double TimeoutSeconds = 20;

        readonly List<string> _wavs = new List<string>();
        readonly List<string> _extraFolders = new List<string>();
        float _savedThreshold;
        bool _thresholdSaved;
        bool _effectParentExisted;
        bool _bgmParentExisted;

        [SetUp]
        public void SetUp()
        {
            _wavs.Clear();
            _extraFolders.Clear();
            _effectParentExisted = AssetDatabase.IsValidFolder(AudioRoot + "/effect");
            _bgmParentExisted = AssetDatabase.IsValidFolder(AudioRoot + "/BGM");
            _thresholdSaved = false;
            EnsureTestSettings();
        }

        // The shipped SoundSettings and categories come with T8.1; until then (and whenever absent) the fixture folder holds
        // a stand-in with the same folder rule, deleted with the folder.
        static void EnsureTestSettings()
        {
            if (AssetDatabase.FindAssets("t:SoundSettings").Length > 0) return;

            string folder = WavFixture.Folder + "/_settings";
            EnsureFolder(folder);
            var units = ScriptableObject.CreateInstance<SoundCategory>();
            units.Id = "units";
            var effects = ScriptableObject.CreateInstance<SoundCategory>();
            effects.Id = "effects";
            var settings = ScriptableObject.CreateInstance<SoundSettings>();
            AssetDatabase.CreateAsset(units, folder + "/Units.asset");
            AssetDatabase.CreateAsset(effects, folder + "/Effects.asset");
            settings.DefaultCategory = units;
            settings.FolderRule = new[] { new FolderCategory { Folder = "effect", Category = effects } };
            AssetDatabase.CreateAsset(settings, folder + "/SoundSettings.asset");
            AssetDatabase.SaveAssets();
        }

        [TearDown]
        public void TearDown()
        {
            if (_thresholdSaved)
            {
                var rules = SoundImportRules.Load();
                rules.ShortUnderSeconds = _savedThreshold;
                EditorUtility.SetDirty(rules);
                AssetDatabase.SaveAssets();
                rules.RegisterDependency();
            }

            var settings = AddressableAssetSettingsDefaultObject.SettingsExists ? AddressableAssetSettingsDefaultObject.Settings : null;
            if (settings != null)
            {
                foreach (string wav in _wavs)
                {
                    foreach (string path in new[] { wav, wav + ".asset" })
                    {
                        string guid = AssetDatabase.AssetPathToGUID(path);
                        if (!string.IsNullOrEmpty(guid) && settings.FindAssetEntry(guid) != null)
                            settings.RemoveAssetEntry(guid);
                    }
                }

                // As entradas foram gravadas em disco na criação, então a remoção também é. Só os grupos de áudio, para
                // não salvar o que mais estiver sujo no projeto.
                foreach (string name in new[] { SoundAddressables.ClipGroup, SoundAddressables.DataGroup })
                {
                    var group = settings.FindGroup(name);
                    if (group != null) AssetDatabase.SaveAssetIfDirty(group);
                }
            }

            WavFixture.DeleteAll();
            foreach (string folder in _extraFolders)
                if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
            if (!_effectParentExisted && AssetDatabase.IsValidFolder(AudioRoot + "/effect")) AssetDatabase.DeleteAsset(AudioRoot + "/effect");
            if (!_bgmParentExisted && AssetDatabase.IsValidFolder(AudioRoot + "/BGM")) AssetDatabase.DeleteAsset(AudioRoot + "/BGM");
            AssetDatabase.Refresh();
        }

        // Writes a fixture, optionally moves it to "Assets/Audio/<subFolder>/__soundtests/", and imports it.
        string Drop(string name, double seconds, string subFolder = null)
        {
            string path = WavFixture.Write(name, seconds);
            if (subFolder != null)
            {
                string folder = AudioRoot + "/" + subFolder + "/__soundtests";
                EnsureFolder(folder);
                _extraFolders.Add(folder);
                string target = folder + "/" + name;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                string error = AssetDatabase.MoveAsset(path, target);
                Assert.IsEmpty(error, error);
                path = target;
            }
            _wavs.Add(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return path;
        }

        static void EnsureFolder(string folder)
        {
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        static IEnumerator WaitFor(Func<bool> condition, string what)
        {
            double deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                if (EditorApplication.timeSinceStartup > deadline) Assert.Fail("timed out waiting for: " + what);
                yield return null;
            }
        }

        static AudioImporter ImporterOf(string path) => (AudioImporter)AssetImporter.GetAtPath(path);

        static bool IsBucket(string path, bool shortBucket)
        {
            var s = ImporterOf(path).defaultSampleSettings;
            return shortBucket
                ? s.loadType == AudioClipLoadType.DecompressOnLoad && s.compressionFormat == AudioCompressionFormat.PCM
                : s.loadType == AudioClipLoadType.CompressedInMemory && s.compressionFormat == AudioCompressionFormat.Vorbis;
        }

        static SoundCue LoadCue(string wavPath) => AssetDatabase.LoadAssetAtPath<SoundCue>(wavPath + ".asset");

        // FR-2: the settings arrive by themselves on a dropped file; a 0.5 s fixture ends in the Short bucket.
        [UnityTest]
        public IEnumerator Dropped_fixture_gets_the_FR2_settings_by_itself()
        {
            string path = Drop("settings.wav", 0.5);
            yield return WaitFor(() => IsBucket(path, true), "Short bucket settings");

            var importer = ImporterOf(path);
            Assert.IsTrue(importer.forceToMono);
            Assert.IsTrue(importer.loadInBackground);
            var s = importer.defaultSampleSettings;
            Assert.AreEqual(AudioSampleRateSetting.PreserveSampleRate, s.sampleRateSetting);
            Assert.IsTrue(s.preloadAudioData);
            Assert.AreNotEqual(AudioClipLoadType.Streaming, s.loadType);
        }

        // FR-1: a hand change is put back on the next import.
        [UnityTest]
        public IEnumerator Hand_changed_load_type_is_put_back()
        {
            string path = Drop("hand.wav", 0.5);
            yield return WaitFor(() => IsBucket(path, true), "Short bucket settings");

            var importer = ImporterOf(path);
            var s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();

            yield return WaitFor(() => IsBucket(path, true), "settings put back");
            Assert.AreNotEqual(AudioClipLoadType.Streaming, ImporterOf(path).defaultSampleSettings.loadType);
        }

        // FR-2: the threshold lives in the rules asset; changing it moves a 1.5 s fixture between buckets.
        [UnityTest]
        public IEnumerator Threshold_change_moves_a_fixture_between_buckets()
        {
            string path = Drop("threshold.wav", 1.5);
            yield return WaitFor(() => IsBucket(path, false), "Long bucket at threshold 1 s");

            var rules = SoundImportRules.Load();
            _savedThreshold = rules.ShortUnderSeconds;
            _thresholdSaved = true;

            rules.ShortUnderSeconds = 2f;
            EditorUtility.SetDirty(rules);
            AssetDatabase.SaveAssets();
            rules.RegisterDependency();
            yield return WaitFor(() => IsBucket(path, true), "Short bucket at threshold 2 s");

            rules.ShortUnderSeconds = _savedThreshold;
            EditorUtility.SetDirty(rules);
            AssetDatabase.SaveAssets();
            rules.RegisterDependency();
            yield return WaitFor(() => IsBucket(path, false), "Long bucket again at threshold 1 s");
        }

        // V13: what the preprocess wrote persists in the .meta.
        [UnityTest]
        public IEnumerator Meta_keeps_the_settings()
        {
            string path = Drop("meta.wav", 0.5);
            yield return WaitFor(() => IsBucket(path, true), "Short bucket settings");
            AssetDatabase.SaveAssets();

            string meta = File.ReadAllText(path + ".meta");
            StringAssert.IsMatch(@"forceToMono:\s*1", meta);
            StringAssert.IsMatch(@"loadInBackground:\s*1", meta);
            StringAssert.IsMatch(@"preloadAudioData:\s*1", meta);
        }

        // FR-1, FR-11: a cue with the defaults, category by the first folder under Assets/Audio.
        [UnityTest]
        public IEnumerator Cue_is_made_with_defaults_and_the_category_by_folder()
        {
            string root = Drop("cue_root.wav", 0.5);
            string effect = Drop("cue_effect.wav", 0.5, "effect");
            yield return WaitFor(() => LoadCue(root) != null && LoadCue(effect) != null, "both cues");

            var cue = LoadCue(root);
            Assert.AreEqual(1f, cue.BaseVolume);
            Assert.AreEqual(0f, cue.PitchVariation);
            Assert.AreEqual(128, cue.Priority);
            Assert.AreEqual(4, cue.MaxCopies);
            Assert.AreEqual(1, cue.Clips.Length);
            Assert.AreEqual(AssetDatabase.AssetPathToGUID(root), cue.Clips[0].AssetGUID);
            Assert.AreEqual("units", cue.Category.Id.ToLowerInvariant());
            Assert.AreEqual("effects", LoadCue(effect).Category.Id.ToLowerInvariant());
        }

        // FR-1: the wav gets an entry in "audio", its cue one in "audio-data".
        [UnityTest]
        public IEnumerator Wav_and_cue_get_Addressables_entries()
        {
            string path = Drop("entry.wav", 0.5);
            yield return WaitFor(() => LoadCue(path) != null, "cue");

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            yield return WaitFor(() => settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path)) != null
                                       && settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path + ".asset")) != null, "both entries");
            var wavEntry = settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path));
            var cueEntry = settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path + ".asset"));
            Assert.AreEqual("audio", wavEntry.parentGroup.Name);
            Assert.AreEqual(path, wavEntry.address);
            Assert.AreEqual("audio-data", cueEntry.parentGroup.Name);
            Assert.AreEqual(path + ".asset", cueEntry.address);
        }

        // FR-3: the cue's key is in the catalog.
        [UnityTest]
        public IEnumerator Catalog_has_the_key_of_the_cue()
        {
            string path = Drop("catalog_key.wav", 0.5);
            Assert.IsTrue(SoundKey.TryFromAssetPath(path, out string key));

            yield return WaitFor(() =>
            {
                var catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>(CatalogPath);
                return catalog != null && catalog.Keys != null && Array.IndexOf(catalog.Keys, key) >= 0;
            }, "key in the catalog");

            var c = AssetDatabase.LoadAssetAtPath<SoundCatalog>(CatalogPath);
            int i = Array.IndexOf(c.Keys, key);
            Assert.AreSame(LoadCue(path), c.Cues[i]);
        }

        // FR-1, FR-11: the owner's edits are never overwritten.
        [UnityTest]
        public IEnumerator Owner_edited_BaseVolume_survives_reimport_and_Run()
        {
            string path = Drop("edited.wav", 0.5);
            yield return WaitFor(() => LoadCue(path) != null, "cue");

            var cue = LoadCue(path);
            cue.BaseVolume = 0.37f;
            EditorUtility.SetDirty(cue);
            AssetDatabase.SaveAssets();

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            yield return null;
            SoundCueSync.Run();
            yield return null;

            Assert.AreEqual(0.37f, LoadCue(path).BaseVolume, 0.0001f);
        }

        // FR-1: a deleted cue is made again with the defaults.
        [UnityTest]
        public IEnumerator Deleted_cue_is_made_again()
        {
            string path = Drop("remade.wav", 0.5);
            yield return WaitFor(() => LoadCue(path) != null, "cue");

            Assert.IsTrue(AssetDatabase.DeleteAsset(path + ".asset"));
            Assert.IsNull(LoadCue(path));

            yield return WaitFor(() => LoadCue(path) != null, "cue made again");
            Assert.AreEqual(1f, LoadCue(path).BaseVolume);
            Assert.AreEqual(128, LoadCue(path).Priority);
        }

        // FR-1: an unreadable wav is listed once and the rest of the import completes.
        [UnityTest]
        public IEnumerator Corrupt_wav_is_listed_once_and_the_rest_completes()
        {
            var lines = new List<string>();
            Application.LogCallback capture = (message, stack, type) => lines.Add(message);
            Application.logMessageReceived += capture;
            try
            {
                string bad = WavFixture.Folder + "/corrupt.wav";
                Directory.CreateDirectory(WavFixture.Folder);
                File.WriteAllBytes(bad, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 });
                _wavs.Add(bad);
                // The engine's own import error stays as it is (plan 4.3); the test expects it.
                LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("corrupt[.]wav"));
                string good = WavFixture.Write("good.wav", 0.5);
                _wavs.Add(good);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                yield return WaitFor(() => LoadCue(good) != null, "the cue of the good wav");
                for (int i = 0; i < 10; i++) yield return null;
                SoundCueSync.Run();
                for (int i = 0; i < 5; i++) yield return null;

                int listed = 0;
                foreach (string line in lines)
                    if (line.Contains("corrupt.wav") && line.IndexOf("unreadable", StringComparison.OrdinalIgnoreCase) >= 0) listed++;
                Assert.AreEqual(1, listed, "the unreadable wav is listed exactly once");
                Assert.IsNotNull(LoadCue(good));
            }
            finally
            {
                Application.logMessageReceived -= capture;
            }
        }

        // FR-3: the editor-time lookup returns the cue with no scene open, running a pending rebuild first.
        [UnityTest]
        public IEnumerator Editor_load_returns_the_cue_of_a_new_wav()
        {
            string path = Drop("editor_load.wav", 0.5);
            yield return WaitFor(() => LoadCue(path) != null, "cue");

            var catalog = SoundCatalogEditor.Load();
            Assert.IsNotNull(catalog);
            Assert.IsTrue(SoundKey.TryFromAssetPath(path, out string key));
            Assert.IsTrue(catalog.TryResolve(key, out SoundCue cue));
            Assert.AreSame(LoadCue(path), cue);
        }

        // FR-1: BGM is outside the pipeline: no cue, no entry, no key.
        [UnityTest]
        public IEnumerator Bgm_file_gets_no_cue_no_entry_no_key()
        {
            string path = Drop("bgm_track.wav", 0.5, "BGM");
            SoundCueSync.Run();
            for (int i = 0; i < 10; i++) yield return null;

            Assert.IsNull(LoadCue(path), "no cue");
            Assert.IsFalse(File.Exists(path + ".asset"));
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            Assert.IsNull(settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path)), "no entry");
            var catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>(CatalogPath);
            if (catalog != null && catalog.Keys != null)
                foreach (string key in catalog.Keys)
                    StringAssert.DoesNotContain("bgm_track", key.ToLowerInvariant());
        }
    }
}
