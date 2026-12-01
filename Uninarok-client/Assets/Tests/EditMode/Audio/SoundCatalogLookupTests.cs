using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Uninarok.Audio.Tests
{
    // T2.5: run-time lookup cases of SoundCatalog (SPEC-0013 FR-3, FR-9).
    public class SoundCatalogLookupTests
    {
        SoundCatalog _catalog;
        SoundCue _cue;
        readonly List<string> _events = new List<string>();

        void OnMissing(string name) => _events.Add(name);

        [SetUp]
        public void SetUp()
        {
            _events.Clear();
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
    }
}
