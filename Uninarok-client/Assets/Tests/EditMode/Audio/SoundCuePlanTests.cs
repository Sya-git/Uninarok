using System;
using NUnit.Framework;
using Uninarok.Audio.Editor;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-1, FR-10: which cues to make, keep and report (plan 4.4). A cue path is its wav path plus ".asset".
    public sealed class SoundCuePlanTests
    {
        const string Pending = "pending T7.7";

        [Test, Ignore(Pending)]
        public void MakesOnlyTheMissingCues()
        {
            var result = SoundCuePlan.Decide(
                new[] { "Assets/Audio/effect/a.wav", "Assets/Audio/effect/b.wav" },
                new[] { "Assets/Audio/effect/a.wav.asset" });

            CollectionAssert.AreEqual(new[] { "Assets/Audio/effect/b.wav" }, result.Make);
        }

        [Test, Ignore(Pending)]
        public void KeepsExistingCues()
        {
            var result = SoundCuePlan.Decide(
                new[] { "Assets/Audio/effect/a.wav", "Assets/Audio/effect/b.wav" },
                new[] { "Assets/Audio/effect/a.wav.asset" });

            CollectionAssert.AreEqual(new[] { "Assets/Audio/effect/a.wav.asset" }, result.Keep);
            CollectionAssert.IsEmpty(result.Orphans);
        }

        [Test, Ignore(Pending)]
        public void ListsCuesWhoseWavIsGoneAsOrphans()
        {
            var result = SoundCuePlan.Decide(
                new[] { "Assets/Audio/effect/a.wav" },
                new[] { "Assets/Audio/effect/a.wav.asset", "Assets/Audio/effect/gone.wav.asset" });

            CollectionAssert.AreEqual(new[] { "Assets/Audio/effect/gone.wav.asset" }, result.Orphans);
            CollectionAssert.AreEqual(new[] { "Assets/Audio/effect/a.wav.asset" }, result.Keep);
            CollectionAssert.IsEmpty(result.Make);
        }

        [Test, Ignore(Pending)]
        public void ResultListsAreInOrdinalOrder()
        {
            var result = SoundCuePlan.Decide(
                new[] { "Assets/Audio/z.wav", "Assets/Audio/B.wav", "Assets/Audio/a.wav", "Assets/Audio/k.wav", "Assets/Audio/m.wav" },
                new[] { "Assets/Audio/m.wav.asset", "Assets/Audio/k.wav.asset", "Assets/Audio/y.wav.asset", "Assets/Audio/Q.wav.asset" });

            CollectionAssert.AreEqual(new[] { "Assets/Audio/B.wav", "Assets/Audio/a.wav", "Assets/Audio/z.wav" }, result.Make);
            CollectionAssert.AreEqual(new[] { "Assets/Audio/k.wav.asset", "Assets/Audio/m.wav.asset" }, result.Keep);
            CollectionAssert.AreEqual(new[] { "Assets/Audio/Q.wav.asset", "Assets/Audio/y.wav.asset" }, result.Orphans);
        }

        [Test, Ignore(Pending)]
        public void EmptyInputsGiveEmptyLists()
        {
            var result = SoundCuePlan.Decide(Array.Empty<string>(), Array.Empty<string>());

            CollectionAssert.IsEmpty(result.Make);
            CollectionAssert.IsEmpty(result.Keep);
            CollectionAssert.IsEmpty(result.Orphans);
        }
    }
}
