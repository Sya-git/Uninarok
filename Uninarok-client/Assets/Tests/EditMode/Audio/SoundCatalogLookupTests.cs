using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Audio.Editor;
using Object = UnityEngine.Object;

namespace Uninarok.Audio.Tests
{
    // T2.5: run-time lookup cases of SoundCatalog (SPEC-0013 FR-3, FR-9).
    public class SoundCatalogLookupTests
    {
        SoundCatalog _catalog;
        SoundCue _cue;
        readonly List<string> _events = new List<string>();

        const string TempFolder = "Assets/Audio/__soundtests/lookup";
        const string TempCatalog = TempFolder + "/SoundCatalog.asset";
        const string TempCue = TempFolder + "/poring_attack.wav.asset";
        static readonly string TempMissingFile = Path.Combine(Path.GetTempPath(), "uninarok-sound-missing-names-test.txt");

        void OnMissing(string name) => _events.Add(name);

        [SetUp]
        public void SetUp()
        {
            _events.Clear();
            SoundMissingNames.PathOverride = TempMissingFile; // keep the real Library file clean
            SoundMissingNames.ResetForTests();
            if (File.Exists(TempMissingFile)) File.Delete(TempMissingFile);
            _catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _cue = ScriptableObject.CreateInstance<SoundCue>();
            _catalog.Keys = new[] { "poring_attack" };
            _catalog.Cues = new[] { _cue };
            _catalog.Rebuild();
            SoundCatalog.MissingNameRecorded += OnMissing;
        }

        [TearDown]
        public void TearDown()
        {
            SoundCatalog.MissingNameRecorded -= OnMissing;
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_cue);

            SoundMissingNames.PathOverride = null;
            SoundMissingNames.ResetForTests();
            if (File.Exists(TempMissingFile)) File.Delete(TempMissingFile);
            if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder);
            if (AssetDatabase.IsValidFolder("Assets/Audio/__soundtests") && AssetDatabase.FindAssets("", new[] { "Assets/Audio/__soundtests" }).Length == 0)
                AssetDatabase.DeleteAsset("Assets/Audio/__soundtests");
        }

        [Test]
        public void KnownName_ResolvesWithoutWarning_FR3()
        {
            Assert.IsTrue(_catalog.TryResolve("Poring_Attack.WAV", out var cue));
            Assert.AreSame(_cue, cue);
            Assert.AreEqual(0, _events.Count);
        }

        [Test]
        public void UnknownName_Asked50Times_OneWarningOneEvent_FR3_FR9()
        {
            LogAssert.Expect(LogType.Warning, "[Audio] no sound for 'spore_move.wav'");
            for (int i = 0; i < 50; i++)
            {
                Assert.IsFalse(_catalog.TryResolve("spore_move.wav", out var cue));
                Assert.IsNull(cue);
            }

            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual("spore_move.wav", _events[0]);
            Assert.AreEqual(1, _catalog.MissingCount);
        }

        [Test]
        public void UnknownName_SpellingVariantsCountAsOneMiss_FR3()
        {
            LogAssert.Expect(LogType.Warning, "[Audio] no sound for 'spore_move.wav'");
            _catalog.TryResolve("spore_move.wav", out _);
            _catalog.TryResolve("SPORE_MOVE", out _);
            Assert.AreEqual(1, _events.Count);
        }

        // FR-3: the editor hook writes each missed name once to the Library file (redirected to a temp file here).
        [Test]
        public void UnknownName_Asked50Times_OneLineInMissingNamesFile_FR3()
        {
            LogAssert.Expect(LogType.Warning, "[Audio] no sound for 'spore_move.wav'");
            for (int i = 0; i < 50; i++)
                _catalog.TryResolve("spore_move.wav", out _);

            var lines = File.ReadAllLines(TempMissingFile);
            Assert.AreEqual(1, lines.Length);
            Assert.AreEqual("spore_move.wav", lines[0]);
        }

        // FR-3: an editor-time cue held by a serialized catalog still resolves after a domain reload.
        [UnityTest]
        public IEnumerator EditorCue_SerializedInTempAsset_StillResolvesAfterDomainReload_FR3()
        {
            Directory.CreateDirectory(TempFolder);
            AssetDatabase.Refresh();
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            AssetDatabase.CreateAsset(cue, TempCue);
            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            catalog.Keys = new[] { "poring_attack.wav" };
            catalog.Cues = new[] { AssetDatabase.LoadAssetAtPath<SoundCue>(TempCue) };
            AssetDatabase.CreateAsset(catalog, TempCatalog);
            AssetDatabase.SaveAssets();

            EditorUtility.RequestScriptReload();
            yield return new WaitForDomainReload();

            var loaded = AssetDatabase.LoadAssetAtPath<SoundCatalog>(TempCatalog);
            Assert.IsNotNull(loaded);
            Assert.IsTrue(loaded.TryResolve("Poring_Attack", out var resolved));
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<SoundCue>(TempCue), resolved);
        }
    }
}
