using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.Audio.Testing;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-10: the fixture writes wavs Unity imports with the length asked for.
    public sealed class WavFixtureTests
    {
        [TearDown]
        public void TearDown() => WavFixture.DeleteAll();

        [TestCase("half.wav", 0.5)]
        [TestCase("one_half.wav", 1.5)]
        public void Written_wav_imports_with_the_requested_length(string name, double seconds)
        {
            string path = WavFixture.Write(name, seconds);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Assert.IsNotNull(clip);
            Assert.AreEqual(seconds, clip.length, 0.05);
        }

        [Test]
        public void DeleteAll_removes_the_folder()
        {
            WavFixture.Write("x.wav", 0.1);
            WavFixture.DeleteAll();
            Assert.IsFalse(System.IO.Directory.Exists(WavFixture.Folder));
        }
    }
}
