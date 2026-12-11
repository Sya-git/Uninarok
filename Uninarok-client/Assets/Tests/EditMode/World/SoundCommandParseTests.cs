using NUnit.Framework;
using Uninarok.World.Dev;
using UnityEngine;

namespace Uninarok.World.Tests
{
    // SPEC-0013 FR-8, FR-10 (PLAN-0013 4.10): sound dev command arguments, parsed from the end like /effect.
    public class SoundCommandParseTests
    {
        static SoundCommand Parse(string verb, string args)
        {
            Assert.IsTrue(SoundCommand.TryParse(verb, args, out var cmd, out var error), $"/{verb} {args} failed: {error}");
            return cmd;
        }

        static void AssertRefused(string verb, string args, string reasonPart)
        {
            Assert.IsFalse(SoundCommand.TryParse(verb, args, out _, out var error), $"/{verb} {args} should not parse");
            Assert.IsFalse(string.IsNullOrEmpty(error));
            StringAssert.Contains(reasonPart, error.ToLowerInvariant());
        }

        [Test]
        public void SoundNamePlaysOnSelf()
        {
            var c = Parse("sound", "a.wav");
            Assert.AreEqual(SoundCommandKind.PlayOnSelf, c.Kind);
            Assert.AreEqual("a.wav", c.Name);
        }

        [Test]
        public void QuotedNameWithCellPlaysAtCell()
        {
            var c = Parse("sound", "\"a b.wav\" 10 20");
            Assert.AreEqual(SoundCommandKind.PlayAtCell, c.Kind);
            Assert.AreEqual("a b.wav", c.Name);
            Assert.AreEqual(10, c.CellX);
            Assert.AreEqual(20, c.CellY);
        }

        [Test]
        public void SoundWithoutNameIsRefused()
        {
            AssertRefused("sound", "", "usage");
        }

        [Test]
        public void VolumeCategory()
        {
            var c = Parse("volume", "units 0");
            Assert.AreEqual(SoundCommandKind.Volume, c.Kind);
            Assert.AreEqual("units", c.Target);
            Assert.AreEqual(0f, c.Value);
        }

        [Test]
        public void VolumeMaster()
        {
            var c = Parse("volume", "master 0.5");
            Assert.AreEqual(SoundCommandKind.Volume, c.Kind);
            Assert.AreEqual("master", c.Target);
            Assert.AreEqual(0.5f, c.Value, 1e-6f);
        }

        // SPEC-0016 FR-9: música e ambiente são alvos de /volume.
        [TestCase("music")]
        [TestCase("ambient")]
        public void VolumeMusicAndAmbient(string target)
        {
            var c = Parse("volume", target.ToUpperInvariant() + " 0.3");
            Assert.AreEqual(SoundCommandKind.Volume, c.Kind);
            Assert.AreEqual(target, c.Target);
            Assert.AreEqual(0.3f, c.Value, 1e-6f);
        }

        [Test]
        public void VolumeBadValuesAreRefused()
        {
            AssertRefused("volume", "units abc", "number");
            AssertRefused("volume", "units 1.5", "0");
            AssertRefused("volume", "units -0.1", "0");
            AssertRefused("volume", "units", "usage");
            AssertRefused("volume", "nothing 0.5", "master, effects, units, ui, music, ambient");
            AssertRefused("volume", "nothing 0.5", "category");
        }

        [Test]
        public void RangeTakesThreeDistances()
        {
            var c = Parse("soundrange", "5 10 20");
            Assert.AreEqual(SoundCommandKind.Range, c.Kind);
            Assert.AreEqual(5f, c.Radius);
            Assert.AreEqual(10f, c.FullPan);
            Assert.AreEqual(20f, c.Silent);
        }

        [Test]
        public void RangeResetAndBadRange()
        {
            Assert.AreEqual(SoundCommandKind.RangeReset, Parse("soundrange", "reset").Kind);
            AssertRefused("soundrange", "5 10", "usage");
            AssertRefused("soundrange", "5 x 20", "number");
        }

        [Test]
        public void FallOffLinearIsOneToZero()
        {
            var c = Parse("soundfalloff", "linear");
            Assert.AreEqual(SoundCommandKind.FallOff, c.Kind);
            Assert.AreEqual(new[] { new Vector2(0f, 1f), new Vector2(1f, 0f) }, c.Points);
        }

        [Test]
        public void FallOffPoints()
        {
            var c = Parse("soundfalloff", "0:1 1:0");
            Assert.AreEqual(new[] { new Vector2(0f, 1f), new Vector2(1f, 0f) }, c.Points);
        }

        [Test]
        public void BlendLinearIsZeroToOne()
        {
            var c = Parse("soundblend", "linear");
            Assert.AreEqual(SoundCommandKind.Blend, c.Kind);
            Assert.AreEqual(new[] { new Vector2(0f, 0f), new Vector2(1f, 1f) }, c.Points);
        }

        [Test]
        public void BlendThreePoints()
        {
            var c = Parse("soundblend", "0:0 0.3:0.7 1:1");
            Assert.AreEqual(new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0.7f), new Vector2(1f, 1f) }, c.Points);
        }

        [Test]
        public void ShapeRefusalsGiveTheirReason()
        {
            Assert.IsFalse(SoundCommand.TryParseShape("0:1", false, out _, out var one));
            StringAssert.Contains("two", one.ToLowerInvariant());

            Assert.IsFalse(SoundCommand.TryParseShape("0:1 0:0", false, out _, out var same));
            StringAssert.Contains("increasing", same.ToLowerInvariant());
            Assert.IsFalse(SoundCommand.TryParseShape("0.5:1 0.2:0", false, out _, out var back));
            StringAssert.Contains("increasing", back.ToLowerInvariant());

            Assert.IsFalse(SoundCommand.TryParseShape("0:1 1.5:0", false, out _, out var xOut));
            StringAssert.Contains("0 to 1", xOut.ToLowerInvariant());
            Assert.IsFalse(SoundCommand.TryParseShape("0:1 1:-0.5", false, out _, out var yOut));
            StringAssert.Contains("0 to 1", yOut.ToLowerInvariant());

            Assert.IsFalse(SoundCommand.TryParseShape("0:1 a:0", false, out _, out var nan));
            StringAssert.Contains("number", nan.ToLowerInvariant());
            Assert.IsFalse(SoundCommand.TryParseShape("0:1 1", false, out _, out var noColon));
            StringAssert.Contains("x:y", noColon.ToLowerInvariant());
        }

        [Test]
        public void ShapeCommandsRefuseThroughTryParse()
        {
            AssertRefused("soundfalloff", "0:1", "two");
            AssertRefused("soundblend", "0:0 2:1", "0 to 1");
        }
    }
}
