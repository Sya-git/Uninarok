using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.Audio.Editor;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-1, FR-3, FR-10: the catalog build and write (plan 4.4). A cue path is its wav path plus ".asset".
    public sealed class SoundCatalogBuilderTests
    {
        const string TempFolder = "Assets/Audio/__soundtests/catalog";
        const string TempCatalog = TempFolder + "/SoundCatalog.asset";

        SoundCue _a, _b, _c;

        [SetUp]
        public void SetUp()
        {
            _a = ScriptableObject.CreateInstance<SoundCue>();
            _b = ScriptableObject.CreateInstance<SoundCue>();
            _c = ScriptableObject.CreateInstance<SoundCue>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
            Object.DestroyImmediate(_c);
            if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder);
            if (AssetDatabase.IsValidFolder("Assets/Audio/__soundtests") && AssetDatabase.FindAssets("", new[] { "Assets/Audio/__soundtests" }).Length == 0)
                AssetDatabase.DeleteAsset("Assets/Audio/__soundtests");
        }

        [Test]
        [Ignore("pending T7.9")]
        public void KeysAreSortedOrdinally()
        {
            var result = SoundCatalogBuilder.Build(new[]
            {
                ("Assets/Audio/effect/z.wav.asset", _c),
                ("Assets/Audio/b.wav.asset", _b),
                ("Assets/Audio/a.wav.asset", _a),
            });

            CollectionAssert.AreEqual(new[] { "a", "b", "effect/z" }, result.Keys);
            Assert.AreSame(_a, result.Cues[0]);
            Assert.AreSame(_b, result.Cues[1]);
            Assert.AreSame(_c, result.Cues[2]);
            CollectionAssert.IsEmpty(result.Duplicates);
        }

        [Test]
        [Ignore("pending T7.9")]
        public void DuplicateKeyKeepsTheOrdinalFirstPathAndReportsTheOther()
        {
            // 'E' sorts before 'e' ordinally, so the capitalised folder wins.
            var result = SoundCatalogBuilder.Build(new[]
            {
                ("Assets/Audio/effect/fire.wav.asset", _b),
                ("Assets/Audio/Effect/Fire.wav.asset", _a),
            });

            CollectionAssert.AreEqual(new[] { "effect/fire" }, result.Keys);
            Assert.AreEqual(1, result.Cues.Length);
            Assert.AreSame(_a, result.Cues[0]);
            CollectionAssert.AreEqual(new[] { "Assets/Audio/effect/fire.wav.asset" }, result.Duplicates);
        }

        [Test]
        [Ignore("pending T7.9")]
        public void BgmNeverAppears()
        {
            var result = SoundCatalogBuilder.Build(new[]
            {
                ("Assets/Audio/BGM/theme.wav.asset", _b),
                ("Assets/Audio/a.wav.asset", _a),
            });

            CollectionAssert.AreEqual(new[] { "a" }, result.Keys);
            CollectionAssert.IsEmpty(result.Duplicates);
        }

        [Test]
        [Ignore("pending T7.9")]
        public void EmptyInputGivesAnEmptyCatalog()
        {
            var result = SoundCatalogBuilder.Build(new (string, SoundCue)[0]);

            CollectionAssert.IsEmpty(result.Keys);
            CollectionAssert.IsEmpty(result.Cues);
        }

        [Test]
        [Ignore("pending T7.9")]
        public void WriteRewritesOnlyOnChange()
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), TempFolder));
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(Object.Instantiate(_a), TempFolder + "/a.wav.asset");
            AssetDatabase.CreateAsset(Object.Instantiate(_b), TempFolder + "/b.wav.asset");
            var cueA = AssetDatabase.LoadAssetAtPath<SoundCue>(TempFolder + "/a.wav.asset");
            var cueB = AssetDatabase.LoadAssetAtPath<SoundCue>(TempFolder + "/b.wav.asset");

            var one = new SoundCatalogBuildResult(new[] { "a" }, new[] { cueA }, new string[0]);
            var two = new SoundCatalogBuildResult(new[] { "a", "b" }, new[] { cueA, cueB }, new string[0]);

            Assert.IsTrue(SoundCatalogBuilder.Write(one, TempCatalog), "absent: created");
            Assert.IsTrue(File.Exists(TempCatalog));
            Assert.IsFalse(SoundCatalogBuilder.Write(one, TempCatalog), "same input: untouched");
            Assert.IsTrue(SoundCatalogBuilder.Write(two, TempCatalog), "changed keys and cues: rewritten");
            Assert.IsFalse(SoundCatalogBuilder.Write(two, TempCatalog), "same input again: untouched");

            var catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>(TempCatalog);
            CollectionAssert.AreEqual(new[] { "a", "b" }, catalog.Keys);
            Assert.AreSame(cueB, catalog.Cues[1]);
        }
    }
}
