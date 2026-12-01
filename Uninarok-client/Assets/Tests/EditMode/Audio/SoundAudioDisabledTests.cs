using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-10, plan 6 and V10. The centre boots, plays, preloads and ends one-shots without logging
    // anything unexpected. It touches no audio device, so it holds with audio disabled; the evidence run is made
    // once with Project Settings > Audio > Disable Unity Audio on (manual set-up of the run).
    public sealed class SoundAudioDisabledTests
    {
        SoundCentreKit _kit;

        [SetUp]
        public void SetUp() => _kit = new SoundCentreKit();

        [TearDown]
        public void TearDown() => _kit.Dispose();

        [Test]
        public void CentreBootsPlaysPreloadsAndEndsOneShots_LogsNothingUnexpected_FR10()
        {
            var centre = _kit.Start();
            var a = _kit.Cue("a");
            var b = _kit.Cue("b", _kit.Ui);
            var c = _kit.Cue("c");
            var unit = _kit.Unit("u", new Vector3(2f, 0f, 1f));

            var preload = centre.Preload(new[] { a, b, c });
            _kit.Frame();
            Assert.IsTrue(centre.IsDone(preload));

            centre.PlayAt(a, new Vector3(1f, 0f, 1f));
            centre.PlayOn(c, unit);
            centre.PlayUi(b);
            _kit.Frame();
            Assert.AreEqual(3, _kit.Active().Count);

            _kit.Frame(60.0);   // past every end time (our clock, not the engine's)
            Assert.AreEqual(0, _kit.Active().Count);

            centre.Release(preload);
            _kit.Frame();
            centre.EndMapScope();
            _kit.Frame();

            LogAssert.NoUnexpectedReceived();
        }
    }
}
