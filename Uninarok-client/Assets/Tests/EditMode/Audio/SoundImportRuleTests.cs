using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.Audio.Editor;
using Uninarok.Audio.Testing;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-2, FR-10: the import rule choice and the settings it writes (plan 4.3).
    // Settings are read through the importer's sample settings, never the obsolete property.
    public sealed class SoundImportRuleTests
    {
        const string Pending = "pending T7.3";

        SoundImportRules _rules;

        [SetUp]
        public void SetUp()
        {
            _rules = ScriptableObject.CreateInstance<SoundImportRules>();
            _rules.ShortUnderSeconds = 1f;
            _rules.LongQuality = 0.7f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_rules);
            WavFixture.DeleteAll();
        }

        static AudioImporter ImportFixture(string name)
        {
            string path = WavFixture.Write(name, 0.5);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return (AudioImporter)AssetImporter.GetAtPath(path);
        }

        [Test, Ignore(Pending)]
        public void Choose_below_the_threshold_is_Short()
        {
            Assert.AreEqual(SoundBucket.Short, _rules.Choose(0.99f));
        }

        [Test, Ignore(Pending)]
        public void Choose_at_the_threshold_is_Long()
        {
            Assert.AreEqual(SoundBucket.Long, _rules.Choose(1.0f));
        }

        [Test, Ignore(Pending)]
        public void Apply_Short_is_mono_PCM_decompress_on_load_with_preload()
        {
            var importer = ImportFixture("short.wav");
            _rules.Apply(importer, SoundBucket.Short);

            Assert.IsTrue(importer.forceToMono);
            Assert.IsTrue(importer.loadInBackground);
            var s = importer.defaultSampleSettings;
            Assert.AreEqual(AudioSampleRateSetting.PreserveSampleRate, s.sampleRateSetting);
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, s.loadType);
            Assert.AreEqual(AudioCompressionFormat.PCM, s.compressionFormat);
            Assert.IsTrue(s.preloadAudioData);
        }

        [Test, Ignore(Pending)]
        public void Apply_Long_is_mono_Vorbis_compressed_in_memory_with_LongQuality_and_preload()
        {
            _rules.LongQuality = 0.55f;
            var importer = ImportFixture("long.wav");
            _rules.Apply(importer, SoundBucket.Long);

            Assert.IsTrue(importer.forceToMono);
            Assert.IsTrue(importer.loadInBackground);
            var s = importer.defaultSampleSettings;
            Assert.AreEqual(AudioSampleRateSetting.PreserveSampleRate, s.sampleRateSetting);
            Assert.AreEqual(AudioClipLoadType.CompressedInMemory, s.loadType);
            Assert.AreEqual(AudioCompressionFormat.Vorbis, s.compressionFormat);
            Assert.AreEqual(0.55f, s.quality, 0.001f);
            Assert.IsTrue(s.preloadAudioData);
        }

        [TestCase(SoundBucket.Short)]
        [TestCase(SoundBucket.Long)]
        [Ignore(Pending)]
        public void Apply_never_streams(SoundBucket bucket)
        {
            var importer = ImportFixture("nostream.wav");
            var s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = s;

            _rules.Apply(importer, bucket);

            Assert.AreNotEqual(AudioClipLoadType.Streaming, importer.defaultSampleSettings.loadType);
        }

        [Test, Ignore(Pending)]
        public void Apply_clears_platform_overrides()
        {
            var importer = ImportFixture("override.wav");
            string platform = "Standalone";
            importer.SetOverrideSampleSettings(platform, importer.defaultSampleSettings);
            Assert.IsTrue(importer.ContainsSampleSettingsOverride(platform));

            _rules.Apply(importer, SoundBucket.Short);

            Assert.IsFalse(importer.ContainsSampleSettingsOverride(platform));
        }
    }
}
