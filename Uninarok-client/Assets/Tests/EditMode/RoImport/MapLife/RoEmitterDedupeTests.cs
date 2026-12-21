using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.RoImport.Core.MapLife;

namespace Uninarok.RoImport.Tests.MapLife
{
    // TASKS-0006 T15.2 (FR-29): "sem duplicar", com dados sintéticos. Regra do plano: mesma textura, a menos de 1 célula. Ignorados até a T15.7.
    public class RoEmitterDedupeTests
    {
        const string Pending = "pending T15.7";
        const float Cell = 5f;

        static RoEmitterInfo Emitter(Vector3 pos, string texture) =>
            new RoEmitterInfo(Vector3.zero, Vector3.zero, Vector3.zero, pos, Vector3.one, Vector2.one, Vector2.one, Vector2.one, 1f,
                              Vector4.one, texture, 5, 2, 10, true);

        static RoEffectSite Site(Vector3 pos, params string[] textures) => new RoEffectSite(pos, textures);

        [Test, Ignore(Pending)]
        public void Keep_DropsAnEmitterNearAnRswEffectWithTheSameTexture()
        {
            var kept = RoEmitterDedupe.Keep(new[] { Emitter(new Vector3(10, 0, 10), @"effect\smoke1.bmp") },
                                            new[] { Site(new Vector3(12, 0, 10), "smoke1.bmp", "other.bmp") }, Cell);
            Assert.IsEmpty(kept);
        }

        [Test, Ignore(Pending)]
        public void Keep_KeepsAnEmitterFartherThanOneCell()
        {
            var kept = RoEmitterDedupe.Keep(new[] { Emitter(new Vector3(10, 0, 10), "smoke1.bmp") },
                                            new[] { Site(new Vector3(10 + Cell + 1f, 0, 10), "smoke1.bmp") }, Cell);
            Assert.AreEqual(1, kept.Count);
        }

        [Test, Ignore(Pending)]
        public void Keep_KeepsAnEmitterNearAnEffectWithAnotherTexture()
        {
            var kept = RoEmitterDedupe.Keep(new[] { Emitter(new Vector3(10, 0, 10), "smoke1.bmp") },
                                            new[] { Site(new Vector3(10, 0, 10), "fire.bmp") }, Cell);
            Assert.AreEqual(1, kept.Count);
        }

        [Test, Ignore(Pending)]
        public void Keep_DropsOnlyTheMatchingEmitter_AndKeepsTheRestInOrder()
        {
            var a = Emitter(new Vector3(0, 0, 0), "smoke1.bmp");
            var b = Emitter(new Vector3(100, 0, 0), "smoke1.bmp");
            var c = Emitter(new Vector3(1, 0, 0), "fire.bmp");
            var kept = RoEmitterDedupe.Keep(new[] { a, b, c }, new[] { Site(new Vector3(1, 0, 0), @"EFFECT\Smoke1.bmp") }, Cell);
            Assert.AreEqual(2, kept.Count);
            Assert.AreEqual(b.Pos, kept[0].Pos);
            Assert.AreEqual(c.Pos, kept[1].Pos);
        }

        [Test, Ignore(Pending)]
        public void Keep_WithoutRswEffects_KeepsEverything()
        {
            var kept = RoEmitterDedupe.Keep(new[] { Emitter(Vector3.zero, "smoke1.bmp") }, new List<RoEffectSite>(), Cell);
            Assert.AreEqual(1, kept.Count);
        }
    }
}
