using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-5, FR-6, FR-11, FR-12, FR-10, plan 4.6, 4.7 and 6. The centre with in-test settings,
    // a fake loader, fake mixer levels and a manual clock; no audio hardware, scene or clip.
    // Every test is enabled by the task named in its [Ignore].
    public sealed class SoundCentrePlayTests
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

        // ---- given volume, routing, place (T5.4) ----

        [Test]
        public void GivenVolume_IsCueBaseTimesRequest_ForEachRequestKind_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("hit", baseVolume: 0.5f);
            var unit = _kit.Unit("u", new Vector3(1f, 0f, 1f));
            _kit.Preload(cue);

            centre.PlayAt(cue, new Vector3(2f, 0f, 0f), volume: 0.5f);
            _kit.Frame();
            Assert.AreEqual(0.25f, _kit.Active()[0].volume, 1e-5f);

            _kit.Frame(1.0);
            centre.PlayOn(cue, unit, volume: 0.5f);
            _kit.Frame();
            Assert.AreEqual(0.25f, _kit.Active()[0].volume, 1e-5f);

            _kit.Frame(1.0);
            centre.PlayUi(cue, volume: 0.5f);
            _kit.Frame();
            Assert.AreEqual(0.25f, _kit.Active()[0].volume, 1e-5f);
        }

        [Test]
        public void BaseVolumeHalf_GivesHalfTheGivenVolume_NoMasterCategoryOrSpatialFactor_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("half", baseVolume: 0.5f);
            _kit.Preload(cue);
            centre.SetMasterVolume(0.2f);
            centre.SetCategoryVolume(_kit.Units, 0.3f);

            centre.PlayAt(cue, new Vector3(3f, 0f, 0f));
            _kit.Frame();

            Assert.AreEqual(0.5f, _kit.Active()[0].volume, 1e-5f);
        }

        [Test]
        public void SourceOutput_IsTheCategorysOutput_ArgumentOrCues_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c", category: _kit.Effects);
            _kit.Preload(cue);

            centre.PlayAt(cue, Vector3.zero);
            _kit.Frame();
            Assert.AreSame(_kit.Effects.Output, _kit.Active()[0].outputAudioMixerGroup);

            _kit.Frame(1.0);
            centre.PlayAt(cue, Vector3.zero, _kit.Ui);
            _kit.Frame();
            Assert.AreSame(_kit.Ui.Output, _kit.Active()[0].outputAudioMixerGroup);
        }

        [Test]
        public void UiSource_IsTwoD_PlaceAndUnitSourcesAreThreeD_AtGroundPosition_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c");
            var unit = _kit.Unit("u", new Vector3(4f, 9f, 5f));
            _kit.Preload(cue);

            centre.PlayUi(cue);
            _kit.Frame();
            Assert.AreEqual(0f, _kit.Active()[0].spatialBlend);

            _kit.Frame(1.0);
            centre.PlayAt(cue, new Vector3(3f, 7f, 2f));
            _kit.Frame();
            var placed = _kit.Active()[0];
            AssertThreeD(placed);
            Assert.AreEqual(new Vector3(3f, 0f, 2f), placed.transform.position);

            _kit.Frame(1.0);
            centre.PlayOn(cue, unit);
            _kit.Frame();
            var followed = _kit.Active()[0];
            AssertThreeD(followed);
            Assert.AreEqual(new Vector3(4f, 0f, 5f), followed.transform.position);
        }

        // A 3D source carries the custom spatial-blend curve (plan 4.8); its spatialBlend property reads the
        // curve at distance 0, so the curve is what is asserted.
        static void AssertThreeD(AudioSource source)
        {
            Assert.AreEqual(AudioRolloffMode.Custom, source.rolloffMode);
            var blend = source.GetCustomCurve(AudioSourceCurveType.SpatialBlend);
            Assert.Greater(blend.length, 1);
            Assert.AreEqual(1f, blend.Evaluate(1f), 1e-5f);
        }

        [Test]
        public void FireAndForgetCalls_ReturnNothing_FR5()
        {
            foreach (var name in new[] { "PlayAt", "PlayOn", "PlayUi" })
                Assert.AreEqual(typeof(void), typeof(ISoundCentre).GetMethod(name).ReturnType, name);
            foreach (var name in new[] { "StartAt", "StartOn", "StartUi" })
                Assert.AreEqual(typeof(SoundHandle), typeof(ISoundCentre).GetMethod(name).ReturnType, name);
        }

        // ---- volumes and mixer writes (T5.4) ----

        [Test]
        public void SetCategoryVolume_WritesToDecibelsToThatCategorysParameterOnly_FR5_FR12()
        {
            var centre = _kit.Start();
            _kit.Frame();
            _kit.Mixers.Sets.Clear();

            centre.SetCategoryVolume(_kit.Units, 0.5f);

            Assert.AreEqual(1, _kit.Mixers.Sets.Count);
            var set = _kit.Mixers.Sets[0];
            Assert.AreSame(_kit.Units.Output.audioMixer, set.mixer);
            Assert.AreEqual("UnitsVolume", set.parameter);
            Assert.AreEqual(SoundMixerLevel.ToDecibels(0.5f), set.decibels, 1e-4f);
            Assert.AreEqual(0.5f, centre.VolumeOf(_kit.Units), 1e-6f);
            Assert.AreEqual(1f, centre.VolumeOf(_kit.Effects), 1e-6f);
        }

        [Test]
        public void SetMasterVolume_WritesOnlyTheMasterParameter_FR5_FR12()
        {
            var centre = _kit.Start();
            _kit.Frame();
            _kit.Mixers.Sets.Clear();

            centre.SetMasterVolume(0.25f);

            Assert.AreEqual(1, _kit.Mixers.Sets.Count);
            var set = _kit.Mixers.Sets[0];
            Assert.AreSame(_kit.Settings.MasterMixer, set.mixer);
            Assert.AreEqual("MasterVolume", set.parameter);
            Assert.AreEqual(SoundMixerLevel.ToDecibels(0.25f), set.decibels, 1e-4f);
            Assert.AreEqual(0.25f, centre.MasterVolume, 1e-6f);
        }

        [Test]
        public void VolumesChanged_IsRaised_AndVolumesAreClampedTo01_FR12()
        {
            var centre = _kit.Start();
            int raised = 0;
            centre.VolumesChanged += () => raised++;

            centre.SetMasterVolume(2f);
            centre.SetCategoryVolume(_kit.Effects, -1f);

            Assert.AreEqual(2, raised);
            Assert.AreEqual(1f, centre.MasterVolume);
            Assert.AreEqual(0f, centre.VolumeOf(_kit.Effects));
        }

        [Test]
        public void SettingsDefaultUnitsVolume_IsWrittenToTheUnitsParameterAtStart_FR12()
        {
            _kit.Settings.Categories = new[]
            {
                new CategoryVolume { Category = _kit.Effects, Volume = 1f },
                new CategoryVolume { Category = _kit.Units, Volume = 0.5f },
                new CategoryVolume { Category = _kit.Ui, Volume = 1f },
            };
            var centre = _kit.Start();

            _kit.Frame();   // the first Tick writes the defaults

            bool found = false;
            foreach (var set in _kit.Mixers.Sets)
            {
                if (set.parameter != "UnitsVolume") continue;
                found = true;
                Assert.AreEqual(SoundMixerLevel.ToDecibels(0.5f), set.decibels, 1e-4f);
            }
            Assert.IsTrue(found, "units default volume was not written");
            Assert.AreEqual(0.5f, centre.VolumeOf(_kit.Units), 1e-6f);
        }

        // ---- clip and pitch (T5.4) ----

        [Test]
        public void ThreeClips_ThirtyPlays_UseAllThree_FR11()
        {
            var centre = _kit.Start(seed: 7);
            var cue = _kit.Cue("three", clips: 3);
            _kit.Preload(cue);

            var seen = new HashSet<string>();
            for (int i = 0; i < 30; i++)
            {
                centre.PlayAt(cue, Vector3.zero);
                _kit.Frame();
                foreach (var s in _kit.Active()) seen.Add(s.clip.name);
                _kit.Frame(1.0);
            }

            Assert.AreEqual(3, seen.Count);
        }

        [Test]
        public void PitchVariation005_StaysWithin095And105_FR11()
        {
            var centre = _kit.Start(seed: 3);
            var cue = _kit.Cue("pitch", pitchVariation: 0.05f);
            _kit.Preload(cue);

            var pitches = new HashSet<float>();
            for (int i = 0; i < 30; i++)
            {
                centre.PlayAt(cue, Vector3.zero);
                _kit.Frame();
                foreach (var s in _kit.Active())
                {
                    Assert.GreaterOrEqual(s.pitch, 0.95f - 1e-5f);
                    Assert.LessOrEqual(s.pitch, 1.05f + 1e-5f);
                    pitches.Add(s.pitch);
                }
                _kit.Frame(1.0);
            }

            Assert.Greater(pitches.Count, 1);
        }

        // ---- priority (T5.4) ----

        [Test]
        public void Priority_UiZero_OwnCharacterRaised64_MonsterAtCuePriority_FR6()
        {
            var centre = _kit.Start();
            var own = _kit.Unit("own", Vector3.zero);
            var monster = _kit.Unit("monster", new Vector3(2f, 0f, 0f));
            _kit.Listener.Own = own;
            var cue = _kit.Cue("p", priority: 128);
            _kit.Preload(cue);

            Assert.AreEqual(0, PriorityOfOne(centre, c => c.PlayUi(cue)));
            Assert.AreEqual(64, PriorityOfOne(centre, c => c.PlayOn(cue, own)));
            Assert.AreEqual(128, PriorityOfOne(centre, c => c.PlayOn(cue, monster)));
        }

        [Test]
        public void Priority_PlayAtTheOwnCharactersPosition_IsNotRaised_FR6()
        {
            var centre = _kit.Start();
            var own = _kit.Unit("own", new Vector3(1f, 0f, 1f));
            _kit.Listener.Own = own;
            var cue = _kit.Cue("p", priority: 128);
            _kit.Preload(cue);

            Assert.AreEqual(128, PriorityOfOne(centre, c => c.PlayAt(cue, own.position)));
        }

        [Test]
        public void Priority_OwnCharacterNearTheTop_StaysAtLeastOne_FR6()
        {
            var centre = _kit.Start();
            var own = _kit.Unit("own", Vector3.zero);
            _kit.Listener.Own = own;
            var cue = _kit.Cue("p", priority: 30);
            _kit.Preload(cue);

            Assert.AreEqual(1, PriorityOfOne(centre, c => c.PlayOn(cue, own)));
        }

        [Test]
        public void Priority_RuleEditInTheSettings_ChangesTheValues_FR6_FR12()
        {
            _kit.Settings.Priority = new SoundPriorityRule { UiPriority = 5, OwnCharacterBoost = 100, MostImportantNonUi = 10 };
            var centre = _kit.Start();
            var own = _kit.Unit("own", Vector3.zero);
            _kit.Listener.Own = own;
            var cue = _kit.Cue("p", priority: 128);
            _kit.Preload(cue);

            Assert.AreEqual(5, PriorityOfOne(centre, c => c.PlayUi(cue)));
            Assert.AreEqual(28, PriorityOfOne(centre, c => c.PlayOn(cue, own)));
        }

        int PriorityOfOne(SoundCentre centre, Action<SoundCentre> play)
        {
            _kit.Frame(1.0);   // previous voices ended
            play(centre);
            _kit.Frame();
            var active = _kit.Active();
            Assert.AreEqual(1, active.Count);
            return active[0].priority;
        }

        // ---- flush rules (T5.5) ----

        [Test]
        public void ThirtyRequestsOfOneCueInAFrame_GiveOneSourceAtTheNearestPlace_FR6()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c");
            _kit.Preload(cue);
            _kit.Listener.Own = _kit.Unit("own", Vector3.zero);

            for (int i = 0; i < 30; i++)
                centre.PlayAt(cue, new Vector3(9f - i * 0.2f, 0f, 0f));   // the last one is nearest
            _kit.Frame();

            var active = _kit.Active();
            Assert.AreEqual(1, active.Count);
            Assert.AreEqual(9f - 29 * 0.2f, active[0].transform.position.x, 1e-4f);
        }

        [Test]
        public void FifthFireAndForgetCopyOfAMax4Cue_IsDroppedAndCounted_FR6()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c", maxCopies: 4);
            _kit.Preload(cue);

            for (int frame = 0; frame < 5; frame++)
            {
                centre.PlayAt(cue, new Vector3(1f, 0f, 0f));
                _kit.Frame();   // no time passes: every voice still plays
            }

            Assert.AreEqual(4, _kit.Active().Count);
            Assert.AreEqual(1, centre.Counters.DroppedCopies);
        }

        [Test]
        public void Request25CellsAway_TakesNoSource_DroppedSilent_FR6()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c");
            _kit.Preload(cue);
            _kit.Listener.Own = _kit.Unit("own", Vector3.zero);

            centre.PlayAt(cue, new Vector3(25 * 0.5f, 0f, 0f));
            _kit.Frame();

            Assert.AreEqual(0, _kit.Active().Count);
            Assert.AreEqual(1, centre.Counters.DroppedSilent);
        }

        [Test]
        public void ZeroGivenVolume_TakesNoSource_DroppedZeroVolume_FR6()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c", baseVolume: 0f);
            _kit.Preload(cue);

            centre.PlayAt(cue, Vector3.zero);
            _kit.Frame();

            Assert.AreEqual(0, _kit.Active().Count);
            Assert.AreEqual(1, centre.Counters.DroppedZeroVolume);
        }

        [Test]
        public void StoredMasterZero_TakesNoSourceForAnyRequest_DroppedMuted_FR6()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c");
            var unit = _kit.Unit("u", Vector3.zero);
            _kit.Preload(cue);
            centre.SetMasterVolume(0f);

            centre.PlayAt(cue, Vector3.zero);
            _kit.Frame();
            centre.PlayOn(cue, unit);
            _kit.Frame();
            centre.PlayUi(cue);
            _kit.Frame();

            Assert.AreEqual(0, _kit.Active().Count);
            Assert.AreEqual(3, centre.Counters.DroppedMuted);
        }

        [Test]
        public void UnitsVolumeZero_DropsAUnitsRequest_ButAnEffectsRequestPlays_FR6()
        {
            var centre = _kit.Start();
            var units = _kit.Cue("units", category: _kit.Units);
            var effects = _kit.Cue("effects", category: _kit.Effects);
            _kit.Preload(units, effects);
            centre.SetCategoryVolume(_kit.Units, 0f);

            centre.PlayAt(units, Vector3.zero);
            _kit.Frame();
            Assert.AreEqual(0, _kit.Active().Count);
            Assert.AreEqual(1, centre.Counters.DroppedMuted);

            centre.PlayAt(effects, Vector3.zero);
            _kit.Frame();
            Assert.AreEqual(1, _kit.Active().Count);
        }

        [Test]
        public void UiCue_WithNoListenerSourceAndNoMap_Plays_FR5()
        {
            var centre = _kit.Start();
            centre.Listener = null;
            var cue = _kit.Cue("click", category: _kit.Ui);
            _kit.Preload(cue);

            centre.PlayUi(cue);
            _kit.Frame();

            Assert.AreEqual(1, _kit.Active().Count);
        }

        [Test]
        public void UnitSound_FollowsTheUnit_AndStaysWhereItIsWhenTheUnitIsDeactivated_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c");
            var unit = _kit.Unit("u", new Vector3(1f, 0f, 1f));
            _kit.Preload(cue);

            centre.PlayOn(cue, unit);
            _kit.Frame();
            var source = _kit.Active()[0];
            Assert.AreEqual(new Vector3(1f, 0f, 1f), source.transform.position);

            unit.position = new Vector3(3f, 5f, 2f);
            _kit.Frame();
            Assert.AreEqual(new Vector3(3f, 0f, 2f), source.transform.position);

            unit.gameObject.SetActive(false);
            unit.position = new Vector3(8f, 0f, 8f);
            _kit.Frame();
            Assert.AreEqual(new Vector3(3f, 0f, 2f), source.transform.position);
            Assert.IsTrue(source.gameObject.activeInHierarchy);
        }

        [Test]
        public void OneShot_EndsByTheClock_AndItsSourceIsPooledAgain_FR6()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c");
            _kit.Preload(cue);

            centre.PlayAt(cue, Vector3.zero);
            _kit.Frame();
            Assert.AreEqual(1, _kit.Active().Count);

            _kit.Frame(1.0);   // the fake clip is a few milliseconds long
            Assert.AreEqual(0, _kit.Active().Count);
        }

        [Test]
        public void OnDemandListSize2_AThirdCueUnloadsTheOldest_FR4_FR12()
        {
            _kit.Settings.OnDemandCapacity = 2;
            var centre = _kit.Start();
            var a = _kit.Cue("a");
            var b = _kit.Cue("b");
            var c = _kit.Cue("c");

            foreach (var cue in new[] { a, b, c })
            {
                centre.PlayAt(cue, Vector3.zero);
                _kit.Frame();
                _kit.Frame(1.0);   // the one-shot ends
            }

            Assert.AreEqual(1, _kit.Loader.UnloadCount(a));
            Assert.AreEqual(0, _kit.Loader.UnloadCount(b));
            Assert.AreEqual(0, _kit.Loader.UnloadCount(c));
        }

        [Test]
        public void LoadingDelay300_LetsA200msLoadPlay_FR4_FR12()
        {
            _kit.Settings.LoadingDelayMs = 300f;
            var centre = _kit.Start();
            var cue = _kit.Cue("slow", loadSeconds: 0.2);

            centre.PlayAt(cue, Vector3.zero);
            _kit.Frame();
            Assert.AreEqual(0, _kit.Active().Count);

            _kit.Frame(0.25);
            Assert.AreEqual(1, _kit.Active().Count);
            Assert.AreEqual(0, centre.Counters.DroppedLoads);
        }

        [Test]
        public void CueRemovedFromAlwaysPreload_IsLeftUnloadedAtStart_FR4_FR12()
        {
            var kept = _kit.Cue("kept", category: _kit.Ui);
            var removed = _kit.Cue("removed", category: _kit.Ui);
            _kit.Settings.AlwaysPreload = new[] { kept };
            _kit.Start();

            _kit.Frame();

            Assert.AreEqual(0, _kit.Loader.LoadCount(removed));
        }

        // ---- handle-bearing family (T5.6) ----

        [Test]
        public void HandleBearingLoop_StopsOnItsHandle_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("loop");
            _kit.Preload(cue);

            var handle = centre.StartAt(cue, Vector3.zero, loop: true);
            Assert.IsTrue(handle.IsValid);
            _kit.Frame();
            Assert.AreEqual(1, _kit.Active().Count);
            Assert.IsTrue(centre.IsPlaying(handle));
            Assert.IsTrue(_kit.Active()[0].loop);

            _kit.Frame(10.0);   // a loop does not end by the clock
            Assert.IsTrue(centre.IsPlaying(handle));

            centre.Stop(handle);
            _kit.Frame();
            Assert.IsFalse(centre.IsPlaying(handle));
            Assert.AreEqual(0, _kit.Active().Count);
        }

        [Test]
        public void HandleBearingLoop_StopsAtEndMapScope_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("loop");
            _kit.Preload(cue);
            var handle = centre.StartAt(cue, Vector3.zero, loop: true);
            _kit.Frame();
            Assert.IsTrue(centre.IsPlaying(handle));

            centre.EndMapScope();

            Assert.IsFalse(centre.IsPlaying(handle));
            Assert.AreEqual(0, _kit.Active().Count);
        }

        [Test]
        public void TwoStartAtOfOneCueInAFrame_EachGetASource_AndDoNotCountTowardCopies_FR6()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c", maxCopies: 1);
            _kit.Preload(cue);

            var h1 = centre.StartAt(cue, new Vector3(1f, 0f, 0f), loop: false);
            var h2 = centre.StartAt(cue, new Vector3(2f, 0f, 0f), loop: false);
            _kit.Frame();
            Assert.AreEqual(2, _kit.Active().Count);
            Assert.AreNotEqual(h1, h2);

            // Copies is still 0: a fire-and-forget request of the same max-1 cue plays.
            centre.PlayAt(cue, new Vector3(3f, 0f, 0f));
            _kit.Frame();
            Assert.AreEqual(3, _kit.Active().Count);
            Assert.AreEqual(0, centre.Counters.DroppedCopies);
        }

        [Test]
        public void StopWhileStillBuffered_CancelsTheRequest_FR5()
        {
            var centre = _kit.Start();
            var cue = _kit.Cue("c");
            _kit.Preload(cue);

            var handle = centre.StartUi(cue, loop: true);
            centre.Stop(handle);
            _kit.Frame();

            Assert.AreEqual(0, _kit.Active().Count);
            Assert.IsFalse(centre.IsPlaying(handle));
        }

        [Test]
        public void HandleBearingOfALoadingCue_StartsWhenReady_AndStopWhileParkedCancels_FR4_FR5()
        {
            var centre = _kit.Start();
            var slow = _kit.Cue("slow", loadSeconds: 0.05);
            var stopped = _kit.Cue("stopped", loadSeconds: 0.05);
            var h1 = centre.StartUi(slow, loop: false);
            var h2 = centre.StartUi(stopped, loop: false);
            _kit.Frame();
            Assert.AreEqual(0, _kit.Active().Count);
            Assert.IsTrue(centre.IsPlaying(h1));

            centre.Stop(h2);
            Assert.IsFalse(centre.IsPlaying(h2));
            _kit.Frame(0.06);

            Assert.AreEqual(1, _kit.Active().Count);
            Assert.IsTrue(centre.IsPlaying(h1));
            Assert.IsFalse(centre.IsPlaying(h2));
            Assert.AreEqual(0, centre.Counters.DroppedLoads);
        }

        [Test]
        public void NullCue_GivesAnInvalidHandle_AndAnInvalidHandleIsNotPlaying_FR5()
        {
            var centre = _kit.Start();
            Assert.IsFalse(centre.StartUi(null, loop: false).IsValid);
            Assert.IsFalse(centre.IsPlaying(default));
            centre.Stop(default);   // ignored
        }
    }
}
