using NUnit.Framework;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-8 (PLAN-0013 4.10): the centre-wide part of the F8 list, over a real centre on the fake loader.
    public class SoundDebugStateTests
    {
        [Test]
        public void FillDebugState_OnACentre_ReportsPreloadCuesOnDemandAndVolumes()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                var held = kit.Cue("held");
                var demand = kit.Cue("demand");
                kit.Preload(held);
                centre.PlayUi(demand);
                kit.Frame(0.0);
                centre.SetMasterVolume(0.5f);

                var state = new SoundDebugState { OnDemandCapacity = 99 };
                state.OnDemand.Add("stale");
                centre.FillDebugState(state);

                Assert.AreEqual(1, state.Preloads.Count);
                Assert.AreEqual(1, state.Preloads[0].Cues);
                Assert.IsTrue(state.Preloads[0].Done);
                Assert.AreEqual(2, state.LoadedCues.Count);
                Assert.AreEqual(new[] { "demand" }, state.OnDemand.ToArray());
                Assert.AreEqual(kit.Settings.OnDemandCapacity, state.OnDemandCapacity);
                Assert.AreEqual("master", state.Volumes[0].Name);
                Assert.AreEqual(0.5f, state.Volumes[0].Volume);
                Assert.AreEqual(-6.02f, state.Volumes[0].Decibels, 0.01f);
                Assert.AreEqual(4, state.Volumes.Count, "master and the three categories");
            }
        }
    }
}
