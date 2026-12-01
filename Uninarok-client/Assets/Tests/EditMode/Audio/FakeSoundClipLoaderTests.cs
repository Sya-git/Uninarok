using NUnit.Framework;
using Uninarok.Audio.Testing;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-4, FR-10
    public sealed class FakeSoundClipLoaderTests
    {
        [Test]
        public void Load_WithDelay_IsLoadingUntilTheClockPassesIt()
        {
            var clock = new ManualSoundClock();
            var loader = new FakeSoundClipLoader(clock);
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            try
            {
                Assert.AreEqual(SoundLoadState.Unloaded, loader.State(cue));
                loader.SetDelay(cue, 0.05);
                loader.Load(cue);
                clock.NowSeconds = 0.04;
                Assert.AreEqual(SoundLoadState.Loading, loader.State(cue));
                clock.NowSeconds = 0.05;
                Assert.AreEqual(SoundLoadState.Ready, loader.State(cue));
                Assert.IsNotNull(loader.Clip(cue, 0));
                Assert.AreEqual(1, loader.LoadCount(cue));
                loader.Unload(cue);
                Assert.AreEqual(SoundLoadState.Unloaded, loader.State(cue));
                Assert.AreEqual(1, loader.UnloadCount(cue));
            }
            finally
            {
                Object.DestroyImmediate(cue);
            }
        }
    }
}
