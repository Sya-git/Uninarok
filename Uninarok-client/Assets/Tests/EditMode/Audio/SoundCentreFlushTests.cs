using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-4, FR-5, FR-6, plan 4.5, 4.6, D22, D23 (T5.5 audit): parked requests, map change while
    // loading, failed loads, destroyed units and Dispose.
    public sealed class SoundCentreFlushTests
    {
        SoundCentreKit _kit;

        [SetUp]
        public void SetUp()
        {
            _kit = new SoundCentreKit();
        }

        [TearDown]
        public void TearDown()
        {
            _kit.Dispose();
        }

        [Test]
        public void ParkedRequestsOfOneCueFromSeveralFrames_StartOneVoiceWhenReady_D23_FR6()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("slow", maxCopies: 4, loadSeconds: 0.05);

            for (int i = 0; i < 6; i++)
            {
                centre.PlayAt(cue, Vector3.zero);
                _kit.Frame(i == 0 ? 0.0 : 0.005);
            }
            Assert.AreEqual(0, _kit.Active().Count);

            _kit.Frame(0.04);   // t = 0.065: Ready, every deadline still ahead

            Assert.AreEqual(1, _kit.Active().Count);
            Assert.AreEqual(0, centre.Counters.DroppedLoads);
            Assert.AreEqual(0, centre.Counters.DroppedCopies);
            Assert.AreEqual(1, _kit.Loader.LoadCount(cue));
        }

        [Test]
        public void EndMapScope_DropsAParkedRequestOfACueItUnloads_AndItNeverPlays_D23_FR4()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("slow", loadSeconds: 0.05);

            centre.PlayAt(cue, Vector3.zero);
            _kit.Frame();   // parked, cue on the on-demand list

            centre.EndMapScope();
            Assert.AreEqual(1, centre.Counters.DroppedLoads);
            Assert.AreEqual(1, _kit.Loader.UnloadCount(cue));

            _kit.Frame(0.06);
            Assert.AreEqual(0, _kit.Active().Count);
            Assert.AreEqual(1, _kit.Loader.LoadCount(cue));
            Assert.AreEqual(1, centre.Counters.DroppedLoads);
        }

        [Test]
        public void ParkedRequestOfAPreloadedCueStillLoading_PlaysWithoutEnteringTheList_FR4()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("held", loadSeconds: 0.05);
            centre.Preload(new[] { cue }, PreloadScope.Session);

            centre.PlayAt(cue, Vector3.zero);
            _kit.Frame();
            centre.EndMapScope();   // the session hold keeps it loading: the parked request stays

            _kit.Frame(0.06);
            Assert.AreEqual(1, _kit.Active().Count);
            Assert.AreEqual(0, centre.Counters.DroppedLoads);
        }

        [Test]
        public void FailedLoad_DropsThePlay_CountsDroppedLoadsAndOneLoadFailure_FR4()
        {
            var loader = new FailingLoader();
            var centre = new SoundCentre(_kit.Settings, loader, _kit.Mixers, _kit.Clock, _kit.RootObject.transform, 1);
            _kit.Centre = centre;
            var cue = _kit.Cue("bad");

            centre.PlayAt(cue, Vector3.zero);
            _kit.Frame();
            centre.PlayAt(cue, Vector3.zero);
            _kit.Frame();

            Assert.AreEqual(0, _kit.Active().Count);
            Assert.AreEqual(2, centre.Counters.DroppedLoads);
            Assert.AreEqual(1, centre.Counters.LoadFailures);
        }

        [Test]
        public void UnitDestroyedBeforeTheFlush_TakesNoSource_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c");
            var unit = _kit.Unit("u", Vector3.zero);
            _kit.Preload(cue);

            centre.PlayOn(cue, unit);
            Object.DestroyImmediate(unit.gameObject);
            _kit.Frame();

            Assert.AreEqual(0, _kit.Active().Count);
        }

        [Test]
        public void UnitDestroyedWhilePlaying_SourceStaysWhereItIs_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c");
            var unit = _kit.Unit("u", new Vector3(2f, 0f, 3f));
            _kit.Preload(cue);

            centre.PlayOn(cue, unit);
            _kit.Frame();
            var source = _kit.Active()[0];

            Object.DestroyImmediate(unit.gameObject);
            _kit.Frame();

            Assert.AreEqual(new Vector3(2f, 0f, 3f), source.transform.position);
            Assert.IsTrue(source.gameObject.activeInHierarchy);
        }

        [Test]
        public void Dispose_StopsVoices_UnloadsEveryCue_CompletesAwaiters_AndIgnoresLaterCalls()
        {
            var centre = _kit.Start();
            var session = _kit.Cue("session");
            var slow = _kit.Cue("slow", loadSeconds: 0.05);
            var shot = _kit.Cue("shot");
            centre.Preload(new[] { session }, PreloadScope.Session);
            var pending = centre.Preload(new[] { slow });
            var wait = centre.WaitAsync(pending);
            centre.PlayAt(shot, Vector3.zero);
            _kit.Frame();
            Assert.AreEqual(1, _kit.Active().Count);

            centre.Dispose();

            Assert.AreEqual(0, _kit.AllSources());   // pooled sources destroyed (the prefabs are not under the root)
            Assert.AreEqual(1, _kit.Loader.UnloadCount(session));
            Assert.AreEqual(1, _kit.Loader.UnloadCount(slow));
            Assert.AreEqual(1, _kit.Loader.UnloadCount(shot));
            Assert.IsTrue(wait.GetAwaiter().IsCompleted);
            Assert.IsTrue(centre.IsDone(pending));

            centre.PlayAt(shot, Vector3.zero);
            centre.Tick();
            centre.EndMapScope();
            Assert.IsFalse(centre.Preload(new[] { shot }).IsValid);
            centre.Dispose();
            Assert.AreEqual(1, _kit.Loader.LoadCount(shot));
        }

        sealed class FailingLoader : ISoundClipLoader
        {
            readonly HashSet<SoundCue> _held = new HashSet<SoundCue>();
            public void Load(SoundCue cue) => _held.Add(cue);
            public SoundLoadState State(SoundCue cue) => _held.Contains(cue) ? SoundLoadState.Failed : SoundLoadState.Unloaded;
            public AudioClip Clip(SoundCue cue, int index) => null;
            public void Unload(SoundCue cue) => _held.Remove(cue);
        }
    }
}
