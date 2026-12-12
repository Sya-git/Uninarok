using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Audio.Testing;
using UnityEngine;
using UnityEngine.TestTools;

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
            _kit?.Dispose();
            _kit = null;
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

            Assert.That(() => System.GC.KeepAlive(new byte[64]), UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()); // controle: a medição enxerga uma alocação
            Assert.That(() =>
            {
                for (int i = 0; i < 1000; i++)
                    table.IsDone(h);
            }, new NUnit.Framework.Constraints.NotConstraint(UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()));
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

        // ---- play level (centre with the fake loader and manual clock; enabled by T5.5) ----

        SoundCentreKit _kit;

        SoundCentreKit Kit()
        {
            _kit = new SoundCentreKit();
            return _kit;
        }

        [Test]
        public void PreloadedCue_PlaysInTheFrameAsked_FR4()
        {
            var kit = Kit();
            var centre = kit.Start();
            var cue = kit.Cue("a");
            kit.Preload(cue);

            centre.PlayAt(cue, Vector3.zero);
            kit.Frame();

            Assert.AreEqual(1, kit.Active().Count);
            Assert.AreEqual(0, centre.Counters.DroppedLoads);
        }

        [Test]
        public void NotPreloaded_50msLoad_PlaysWithinTheDelay_FR4()
        {
            var kit = Kit();
            var centre = kit.Start();
            var cue = kit.Cue("a", loadSeconds: 0.05);

            centre.PlayAt(cue, Vector3.zero);
            kit.Frame();
            Assert.AreEqual(0, kit.Active().Count);   // parked, not played from a half-loaded cue

            kit.Frame(0.06);
            Assert.AreEqual(1, kit.Active().Count);
            Assert.AreEqual(0, centre.Counters.DroppedLoads);
        }

        [Test]
        public void NotPreloaded_200msLoad_IsDroppedPastTheDelay_AndCounted_FR4()
        {
            var kit = Kit();
            var centre = kit.Start();
            var cue = kit.Cue("a", loadSeconds: 0.2);

            centre.PlayAt(cue, Vector3.zero);
            kit.Frame();
            kit.Frame(0.12);   // past the 100 ms delay, the load is not done

            Assert.AreEqual(0, kit.Active().Count);
            Assert.AreEqual(1, centre.Counters.DroppedLoads);

            kit.Frame(0.5);    // the load finishes later: nothing plays by itself
            Assert.AreEqual(0, kit.Active().Count);
            Assert.AreEqual(1, centre.Counters.DroppedLoads);
        }

        [Test]
        public void NotPreloaded_RequestWhileLoading_NeverWaitsForTheLoader_FR4()
        {
            var kit = Kit();
            var centre = kit.Start();
            var cue = kit.Cue("a", loadSeconds: 0.05);

            centre.PlayAt(cue, Vector3.zero);
            kit.Frame();   // the clock has not moved: a synchronous wait would never return

            Assert.AreEqual(SoundLoadState.Loading, kit.Loader.State(cue));
            Assert.AreEqual(0, kit.Active().Count);
            Assert.AreEqual(1, kit.Loader.LoadCount(cue));
        }

        [Test]
        public void OnDemandListOf3_OldestUnloadsInTurn_AndReloadsWhenAskedAgain_FR4()
        {
            var kit = Kit();
            kit.Settings.OnDemandCapacity = 3;
            var centre = kit.Start();
            var a = kit.Cue("a");
            var b = kit.Cue("b");
            var c = kit.Cue("c");
            var d = kit.Cue("d");
            var e = kit.Cue("e");

            foreach (var cue in new[] { a, b, c })
            {
                centre.PlayAt(cue, Vector3.zero);
                kit.Frame();
                kit.Frame(1.0);
            }
            Assert.AreEqual(0, kit.Loader.UnloadCount(a));

            centre.PlayAt(d, Vector3.zero);
            kit.Frame();
            kit.Frame(1.0);
            Assert.AreEqual(1, kit.Loader.UnloadCount(a));
            Assert.AreEqual(0, kit.Loader.UnloadCount(b));

            centre.PlayAt(e, Vector3.zero);
            kit.Frame();
            kit.Frame(1.0);
            Assert.AreEqual(1, kit.Loader.UnloadCount(b));

            centre.PlayAt(a, Vector3.zero);   // the oldest asked again: loads again and plays from a loaded clip
            kit.Frame();
            Assert.AreEqual(2, kit.Loader.LoadCount(a));
            var active = kit.Active();
            Assert.AreEqual(1, active.Count);
            Assert.IsNotNull(active[0].clip);
        }

        [Test]
        public void EvictedCueStillPlayingAOneShot_UnloadsOnlyWhenItEnds_FR4()
        {
            var kit = Kit();
            kit.Settings.OnDemandCapacity = 1;
            var centre = kit.Start();
            var a = kit.Cue("a");
            var b = kit.Cue("b");

            centre.PlayAt(a, Vector3.zero);
            kit.Frame();
            centre.PlayAt(b, Vector3.zero);   // evicts a while its one-shot plays
            kit.Frame();
            Assert.AreEqual(0, kit.Loader.UnloadCount(a));

            kit.Frame(1.0);
            Assert.AreEqual(1, kit.Loader.UnloadCount(a));
        }

        [Test]
        public void MapChange_LeavesTheAlwaysSetAndPlayingOneShots_AndUnloadsTheRest_FR4()
        {
            var kit = Kit();
            var centre = kit.Start();
            var always = kit.Cue("always", category: kit.Ui);
            var mapCue = kit.Cue("map");
            var shot = kit.Cue("shot");
            centre.Preload(new[] { always }, PreloadScope.Session);
            centre.Preload(new[] { mapCue }, PreloadScope.Map);
            kit.Frame();
            centre.PlayAt(shot, Vector3.zero);
            kit.Frame();
            Assert.AreEqual(1, kit.Active().Count);

            centre.EndMapScope();

            Assert.AreEqual(0, kit.Loader.UnloadCount(always));
            Assert.AreEqual(1, kit.Loader.UnloadCount(mapCue));
            Assert.AreEqual(0, kit.Loader.UnloadCount(shot));   // still playing
            Assert.AreEqual(1, kit.Active().Count);

            kit.Frame(1.0);   // the one-shot ends
            Assert.AreEqual(1, kit.Loader.UnloadCount(shot));
            Assert.AreEqual(0, kit.Active().Count);
            Assert.AreEqual(1, kit.Loader.LoadCount(always));     // never reloaded
            Assert.AreEqual(0, kit.Loader.UnloadCount(always));
        }

        // ---- tabela de sons de acerto (SPEC-0017 FR-4, plano 4.4) ----

        [Test]
        public void Boot_PreloadsWeaponHitCuesInSession_AndTheySurviveEndMapScope_FR4()
        {
            var kit = Kit();
            var hits = ScriptableObject.CreateInstance<WeaponHitSounds>();
            try
            {
                // Sem clipes: o carregador real dá a cue por pronta sem tocar no Addressables.
                hits.Rows[1].Sound = kit.Cue("sword", clips: 0);
                hits.BareSwing.Sound = kit.Cue("swing", clips: 0);
                hits.NonPlayerSound = kit.Cue("nonplayer", clips: 0);
                kit.Settings.WeaponHits = hits;

                SoundSystem.Boot(kit.Settings);

                Assert.AreSame(hits, SoundSystem.WeaponHits);
                Assert.AreSame(kit.Units, SoundSystem.UnitsCategory);

                SoundSystem.Game.Preload(new[] { kit.Cue("map", clips: 0) }, PreloadScope.Map);   // controle
                SoundSystem.Game.EndMapScope();

                var state = new SoundDebugState();
                SoundSystem.Game.FillDebugState(state);
                CollectionAssert.AreEquivalent(new[] { "sword", "swing", "nonplayer" },
                    state.LoadedCues.ConvertAll(c => c.Name));
                Assert.IsTrue(state.LoadedCues.TrueForAll(c => c.Always));
            }
            finally
            {
                SoundSystem.Shutdown();
                UnityEngine.Object.DestroyImmediate(hits);
            }
        }

        [Test]
        public void EmptyCentre_HasNoWeaponHitsNorUnitsCategory_FR4()
        {
            SoundSystem.Shutdown();
            Assert.IsNull(SoundSystem.WeaponHits);
            Assert.IsNull(SoundSystem.UnitsCategory);

            try
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[Audio\] no SoundSettings"));
                SoundSystem.Boot(null);

                Assert.IsNull(SoundSystem.WeaponHits);
                Assert.IsNull(SoundSystem.UnitsCategory);
                LogAssert.NoUnexpectedReceived();
            }
            finally { SoundSystem.Shutdown(); }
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
