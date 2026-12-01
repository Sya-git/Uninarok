using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Audio.Testing;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-4, FR-10, plan 4.5 and 6: table-level preload cases, fake loader and manual clock.
    public sealed class SoundPreloadTests
    {
        ManualSoundClock _clock;
        FakeSoundClipLoader _loader;
        SoundCueTable _table;
        readonly List<SoundCue> _cues = new List<SoundCue>();

        [SetUp]
        public void SetUp()
        {
            _clock = new ManualSoundClock();
            _loader = new FakeSoundClipLoader(_clock);
            _cues.Clear();
            _table = null;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _cues.Count; i++)
                if (_cues[i] != null) UnityEngine.Object.DestroyImmediate(_cues[i]);
            _cues.Clear();
        }

        SoundCueTable Table(int onDemandCapacity = 3)
        {
            _table = new SoundCueTable(_loader, onDemandCapacity);
            return _table;
        }

        SoundCue Cue(string name, double delay = 0)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.name = name;
            _cues.Add(cue);
            _loader.SetDelay(cue, delay);
            return cue;
        }

        static IReadOnlyList<SoundCue> Set(params SoundCue[] cues) => cues;

        [Test]
        public void TwoRequestsOnOneCue_LoadOnce_UnloadWhenBothReleased()
        {
            var table = Table();
            var a = Cue("a");
            var h1 = table.Preload(Set(a), PreloadScope.Map);
            var h2 = table.Preload(Set(a), PreloadScope.Map);
            Assert.AreEqual(1, _loader.LoadCount(a));
            Assert.AreEqual(2, table.Holds(a));

            table.Release(h1);
            Assert.AreEqual(0, _loader.UnloadCount(a));
            Assert.AreEqual(SoundLoadState.Ready, _loader.State(a));

            table.Release(h2);
            Assert.AreEqual(1, _loader.UnloadCount(a));
            Assert.AreEqual(SoundLoadState.Unloaded, _loader.State(a));
        }

        [Test]
        public void IsDone_OnlyAfterTheLastCue()
        {
            var table = Table();
            var a = Cue("a", 0.02);
            var b = Cue("b", 0.05);
            var h = table.Preload(Set(a, b), PreloadScope.Map);
            Assert.IsFalse(table.IsDone(h));

            _clock.NowSeconds = 0.02;
            table.Tick();
            Assert.IsFalse(table.IsDone(h));

            _clock.NowSeconds = 0.05;
            table.Tick();
            Assert.IsTrue(table.IsDone(h));
        }

        [Test]
        public void IsDone_Polled1000Times_Allocates0Bytes()
        {
            var table = Table();
            var a = Cue("a", 0.05);
            var h = table.Preload(Set(a), PreloadScope.Map);
            table.IsDone(h);   // warm-up

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
                table.IsDone(h);
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0, after - before);
        }

        [Test]
        public void WaitAsync_CompletesWhenTheRequestIsDone()
        {
            var table = Table();
            var a = Cue("a", 0.05);
            var h = table.Preload(Set(a), PreloadScope.Map);
            var wait = table.WaitAsync(h);
            Assert.IsFalse(wait.GetAwaiter().IsCompleted);

            _clock.NowSeconds = 0.05;
            table.Tick();
            Assert.IsTrue(wait.GetAwaiter().IsCompleted);
        }

        [Test]
        public void Release_Twice_IsIgnored()
        {
            var table = Table();
            var a = Cue("a");
            var h1 = table.Preload(Set(a), PreloadScope.Map);
            var h2 = table.Preload(Set(a), PreloadScope.Map);

            table.Release(h1);
            table.Release(h1);
            Assert.AreEqual(1, table.Holds(a));
            Assert.AreEqual(0, _loader.UnloadCount(a));

            table.Release(h2);
            Assert.AreEqual(1, _loader.UnloadCount(a));
        }

        [Test]
        public void EndMapScope_ReleasesMapKeepsSession_AndEmptiesOnDemand()
        {
            var table = Table();
            var session = Cue("session");
            var map = Cue("map");
            var onDemand = Cue("ondemand");
            table.Preload(Set(session), PreloadScope.Session);
            table.Preload(Set(map), PreloadScope.Map);
            Assert.AreEqual(SoundLoadState.Ready, table.Request(onDemand));
            Assert.IsTrue(table.IsOnDemand(onDemand));

            table.EndMapScope();

            Assert.AreEqual(SoundLoadState.Ready, _loader.State(session));
            Assert.AreEqual(1, _loader.LoadCount(session));
            Assert.AreEqual(0, _loader.UnloadCount(session));
            Assert.AreEqual(1, _loader.UnloadCount(map));
            Assert.AreEqual(1, _loader.UnloadCount(onDemand));
            Assert.IsFalse(table.IsOnDemand(onDemand));
            Assert.AreEqual(0, table.OnDemandCount);
        }

        [Test]
        public void EvictedCueStillPlaying_UnloadsOnlyWhenItsLastVoiceEnds()
        {
            var table = Table(1);
            var a = Cue("a");
            var b = Cue("b");
            Assert.AreEqual(SoundLoadState.Ready, table.Request(a));
            table.VoiceStarted(a);

            Assert.AreEqual(SoundLoadState.Ready, table.Request(b));   // evicts a
            Assert.IsFalse(table.IsOnDemand(a));
            Assert.AreEqual(0, _loader.UnloadCount(a));

            table.VoiceEnded(a);
            Assert.AreEqual(1, _loader.UnloadCount(a));
        }

        [Test]
        public void PreloadedCue_NeverEntersTheList_AndListedCueThatGetsPreloadedLeavesIt()
        {
            var table = Table();
            var a = Cue("a");
            var b = Cue("b");
            table.Preload(Set(a), PreloadScope.Map);
            Assert.AreEqual(SoundLoadState.Ready, table.Request(a));
            Assert.IsFalse(table.IsOnDemand(a));

            Assert.AreEqual(SoundLoadState.Ready, table.Request(b));
            Assert.IsTrue(table.IsOnDemand(b));
            table.Preload(Set(b), PreloadScope.Map);
            Assert.IsFalse(table.IsOnDemand(b));
            Assert.AreEqual(0, table.OnDemandCount);
            Assert.AreEqual(1, _loader.LoadCount(b));
            Assert.AreEqual(0, _loader.UnloadCount(b));
        }

        [Test]
        public void LoaderReportingReadyCueAsUnloaded_ResetsTheRow_AndReloads()
        {
            var table = Table();
            var a = Cue("a");
            Assert.AreEqual(SoundLoadState.Ready, table.Request(a));
            _loader.Unload(a);   // released behind the back of the table

            Assert.AreEqual(SoundLoadState.Ready, table.Request(a));
            Assert.AreEqual(2, _loader.LoadCount(a));
        }

        [Test]
        public void SummonedUnitRelease_UnloadsOnlyCuesNoOtherRequestHolds()
        {
            var table = Table();
            var own = Cue("own");
            var shared = Cue("shared");
            var unit = table.Preload(Set(own, shared), PreloadScope.Map);
            var other = table.Preload(Set(shared), PreloadScope.Map);

            table.Release(unit);

            Assert.AreEqual(1, _loader.UnloadCount(own));
            Assert.AreEqual(0, _loader.UnloadCount(shared));
            Assert.AreEqual(SoundLoadState.Ready, _loader.State(shared));

            table.Release(other);
            Assert.AreEqual(1, _loader.UnloadCount(shared));
        }

        // Audit cases (T4.5, plan D22): a failed cue, stale handles and slots, eviction while loading.

        [Test]
        public void FailedCue_CountsAsFinished_SoTheRequestCompletes()
        {
            var loader = new FailingLoader();
            var table = new SoundCueTable(loader, 3);
            var bad = Cue("bad");
            var h = table.Preload(Set(bad), PreloadScope.Map);
            var wait = table.WaitAsync(h);
            Assert.IsFalse(table.IsDone(h));

            loader.Fail = true;
            table.Tick();
            Assert.IsTrue(table.IsDone(h));
            Assert.IsTrue(wait.GetAwaiter().IsCompleted);
            Assert.AreEqual(SoundLoadState.Failed, table.Request(bad));
        }

        [Test]
        public void ReleasedWaitingRequest_CompletesItsAwaiter_AndItsReusedSlotIsNotCountedDown()
        {
            var table = Table();
            var a = Cue("a", 0.05);
            var b = Cue("b", 0.10);
            var session = table.Preload(Set(a), PreloadScope.Session);
            var first = table.Preload(Set(a), PreloadScope.Map);
            var wait = table.WaitAsync(first);

            table.Release(first);
            Assert.IsTrue(wait.GetAwaiter().IsCompleted);
            Assert.IsTrue(table.IsDone(first));   // stale handle: nothing left to wait for

            var second = table.Preload(Set(b), PreloadScope.Map);   // reuses the released slot
            Assert.AreEqual(first.Slot, second.Slot);
            Assert.AreNotEqual(first.Generation, second.Generation);

            _clock.NowSeconds = 0.05;
            table.Tick();                          // a turns Ready: the stale entry of `first` is skipped
            Assert.IsTrue(table.IsDone(session));
            Assert.IsFalse(table.IsDone(second));

            table.Release(first);                  // stale release ignored
            Assert.AreEqual(1, table.Holds(b));

            _clock.NowSeconds = 0.10;
            table.Tick();
            Assert.IsTrue(table.IsDone(second));
        }

        [Test]
        public void EvictedCueStillLoading_IsUnloaded_AndItsParkedRequestSeesUnloaded()
        {
            var table = Table(1);
            var a = Cue("a", 0.05);
            var b = Cue("b");
            Assert.AreEqual(SoundLoadState.Loading, table.Request(a));
            Assert.AreEqual(SoundLoadState.Loading, table.State(a));

            Assert.AreEqual(SoundLoadState.Ready, table.Request(b));   // evicts a
            Assert.AreEqual(1, _loader.UnloadCount(a));
            Assert.AreEqual(SoundLoadState.Unloaded, table.State(a));

            _clock.NowSeconds = 0.05;
            table.Tick();
            Assert.AreEqual(SoundLoadState.Unloaded, table.State(a));
            Assert.AreEqual(1, _loader.LoadCount(a));
        }

        [Test]
        public void Continuation_CallingBackIntoTheTable_SeesAConsistentTable()
        {
            var table = Table();
            var a = Cue("a", 0.05);
            var h = table.Preload(Set(a), PreloadScope.Map);
            bool ran = false;
            RunOnCompletion(table.WaitAsync(h), () =>
            {
                ran = true;
                table.Release(h);
            });

            _clock.NowSeconds = 0.05;
            table.Tick();
            Assert.IsTrue(ran);
            Assert.AreEqual(0, table.Holds(a));
            Assert.AreEqual(1, _loader.UnloadCount(a));
        }

        static void RunOnCompletion(Awaitable awaitable, Action action)
        {
            awaitable.GetAwaiter().OnCompleted(action);
        }

        sealed class FailingLoader : ISoundClipLoader
        {
            public bool Fail;
            readonly HashSet<SoundCue> _held = new HashSet<SoundCue>();

            public void Load(SoundCue cue) => _held.Add(cue);

            public SoundLoadState State(SoundCue cue) =>
                !_held.Contains(cue) ? SoundLoadState.Unloaded : Fail ? SoundLoadState.Failed : SoundLoadState.Loading;

            public AudioClip Clip(SoundCue cue, int index) => null;

            public void Unload(SoundCue cue) => _held.Remove(cue);
        }
    }
}
