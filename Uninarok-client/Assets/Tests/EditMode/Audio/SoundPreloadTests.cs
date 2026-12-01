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
        const string Pending = "pending T4.5";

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

        [Test, Ignore(Pending)]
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

        [Test, Ignore(Pending)]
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

        [Test, Ignore(Pending)]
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

        [Test, Ignore(Pending)]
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

        [Test, Ignore(Pending)]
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

        [Test, Ignore(Pending)]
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

        [Test, Ignore(Pending)]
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

        [Test, Ignore(Pending)]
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

        [Test, Ignore(Pending)]
        public void LoaderReportingReadyCueAsUnloaded_ResetsTheRow_AndReloads()
        {
            var table = Table();
            var a = Cue("a");
            Assert.AreEqual(SoundLoadState.Ready, table.Request(a));
            _loader.Unload(a);   // released behind the back of the table

            Assert.AreEqual(SoundLoadState.Ready, table.Request(a));
            Assert.AreEqual(2, _loader.LoadCount(a));
        }

        [Test, Ignore(Pending)]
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
    }
}
