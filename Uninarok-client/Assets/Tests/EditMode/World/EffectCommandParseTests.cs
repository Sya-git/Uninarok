using NUnit.Framework;
using Uninarok.World.Dev;

namespace Uninarok.World.Tests
{
    // SPEC-0012 FR-8 (PLAN-0012 4.8): /effect arguments, parsed from the end.
    public class EffectCommandParseTests
    {
        static EffectCommand Parse(string args)
        {
            Assert.IsTrue(EffectCommand.TryParse(args, out var cmd, out var error), $"'{args}' failed: {error}");
            return cmd;
        }

        static void AssertError(string args)
        {
            Assert.IsFalse(EffectCommand.TryParse(args, out _, out var error), $"'{args}' should not parse");
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [Test]
        public void PathWithSpacesCellAndLoop()
        {
            var c = Parse("a b.str 10 20 loop");
            Assert.AreEqual(EffectCommandKind.PlayAtCell, c.Kind);
            Assert.AreEqual("a b.str", c.Path);
            Assert.AreEqual(10, c.CellX);
            Assert.AreEqual(20, c.CellY);
            Assert.IsTrue(c.Loop);
        }

        [Test]
        public void QuotedPathWithSpaces()
        {
            var c = Parse("\"x y.str\"");
            Assert.AreEqual(EffectCommandKind.PlayOnSelf, c.Kind);
            Assert.AreEqual("x y.str", c.Path);
            Assert.IsFalse(c.Loop);
        }

        [Test]
        public void QuotedPathWithCell()
        {
            var c = Parse("\"x y.str\" 10 20");
            Assert.AreEqual(EffectCommandKind.PlayAtCell, c.Kind);
            Assert.AreEqual("x y.str", c.Path);
            Assert.AreEqual(10, c.CellX);
            Assert.AreEqual(20, c.CellY);
            Assert.IsFalse(c.Loop);
        }

        [Test]
        public void PathAndLoopPlaysOnSelfLooped()
        {
            var c = Parse("p loop");
            Assert.AreEqual(EffectCommandKind.PlayOnSelf, c.Kind);
            Assert.AreEqual("p", c.Path);
            Assert.IsTrue(c.Loop);
        }

        [Test]
        public void LoopOnlyCountsAsLastToken()
        {
            // "loop" in front of the cell is part of the path (parsing from the end).
            var c = Parse("loop a.str 3 4");
            Assert.AreEqual(EffectCommandKind.PlayAtCell, c.Kind);
            Assert.AreEqual("loop a.str", c.Path);
            Assert.IsFalse(c.Loop);
            Assert.AreEqual(3, c.CellX);
            Assert.AreEqual(4, c.CellY);
        }

        [Test]
        public void StopIsCaseInsensitive()
        {
            Assert.AreEqual(EffectCommandKind.Stop, Parse("stop").Kind);
            Assert.AreEqual(EffectCommandKind.Stop, Parse("STOP").Kind);
        }

        [Test]
        public void QuotedStopIsAPath()
        {
            var c = Parse("\"stop\"");
            Assert.AreEqual(EffectCommandKind.PlayOnSelf, c.Kind);
            Assert.AreEqual("stop", c.Path);
        }

        [Test]
        public void StopWithLoopIsAPathNamedStopLooped()
        {
            var c = Parse("stop loop");
            Assert.AreEqual(EffectCommandKind.PlayOnSelf, c.Kind);
            Assert.AreEqual("stop", c.Path);
            Assert.IsTrue(c.Loop);
        }

        [Test]
        public void SingleOrNonNumericTrailingTokensStayInThePath()
        {
            // Only two trailing integers make a cell (PLAN-0012 4.8); anything else is path text.
            var one = Parse("a.str 10");
            Assert.AreEqual(EffectCommandKind.PlayOnSelf, one.Kind);
            Assert.AreEqual("a.str 10", one.Path);

            var bad = Parse("a.str x y");
            Assert.AreEqual(EffectCommandKind.PlayOnSelf, bad.Kind);
            Assert.AreEqual("a.str x y", bad.Path);

            var overflow = Parse("a.str 99999999999 5");
            Assert.AreEqual(EffectCommandKind.PlayOnSelf, overflow.Kind);
            Assert.AreEqual("a.str 99999999999 5", overflow.Path);
        }

        [Test]
        public void NegativeCellIsAccepted()
        {
            // Range checking is PlayAtCell's job, not the parser's.
            var c = Parse("a.str -3 -4");
            Assert.AreEqual(EffectCommandKind.PlayAtCell, c.Kind);
            Assert.AreEqual("a.str", c.Path);
            Assert.AreEqual(-3, c.CellX);
            Assert.AreEqual(-4, c.CellY);
        }

        [Test]
        public void MissingPathIsAnError()
        {
            AssertError("loop");
            AssertError("10 20");
            AssertError("10 20 loop");
            AssertError("\"\"");
        }

        [Test]
        public void EmptyArgumentsAreAUsageError()
        {
            AssertError("");
            AssertError("   ");
        }

        // SPEC-0012 FR-13 (plano 4.8, revisão 2026-12-07): opções on=, other= e hits=.

        [Test]
        public void WithoutOptionsTheAnchorIsSelfOrTheCell()
        {
            var self = Parse("p.str");
            Assert.AreEqual(EffectCommandEnd.Self, self.Anchor);
            Assert.AreEqual(EffectCommandEnd.None, self.Other);
            Assert.AreEqual(1, self.Hits);

            var cell = Parse("p.str 10 20");
            Assert.AreEqual(EffectCommandEnd.Cell(10, 20), cell.Anchor);
            Assert.AreEqual(EffectCommandEnd.None, cell.Other);
            Assert.AreEqual(1, cell.Hits);
        }

        [Test]
        public void OnSelfAnchorsOnTheOwnCharacter()
        {
            var c = Parse("p.str on=self");
            Assert.AreEqual("p.str", c.Path);
            Assert.AreEqual(EffectCommandEnd.Self, c.Anchor);
        }

        [Test]
        public void OnIdAnchorsOnThatUnit()
        {
            var c = Parse("p.str on=123");
            Assert.AreEqual("p.str", c.Path);
            Assert.AreEqual(EffectCommandEnd.Unit(123), c.Anchor);
        }

        [Test]
        public void OtherAcceptsACellOrAUnit()
        {
            var cell = Parse("p.str other=45,60");
            Assert.AreEqual("p.str", cell.Path);
            Assert.AreEqual(EffectCommandEnd.Cell(45, 60), cell.Other);
            Assert.AreEqual(EffectCommandEnd.Self, cell.Anchor);

            Assert.AreEqual(EffectCommandEnd.Unit(77), Parse("p.str other=77").Other);
            Assert.AreEqual(EffectCommandEnd.Self, Parse("p.str other=self").Other);
        }

        [Test]
        public void HitsFromOneTo999()
        {
            var c = Parse("p.str hits=5");
            Assert.AreEqual("p.str", c.Path);
            Assert.AreEqual(5, c.Hits);

            Assert.AreEqual(1, Parse("p.str hits=1").Hits);
            Assert.AreEqual(999, Parse("p.str hits=999").Hits);
        }

        [Test]
        public void HitsOutOfRangeIsAnError()
        {
            AssertError("p.str hits=0");
            AssertError("p.str hits=1000");
            AssertError("p.str hits=-1");
            AssertError("p.str hits=x");
        }

        [Test]
        public void OptionsComeInAnyOrder()
        {
            foreach (var args in new[]
                     {
                         "p.str on=123 other=45,60 hits=5 loop",
                         "p.str hits=5 other=45,60 on=123 loop",
                         "p.str other=45,60 on=123 hits=5 loop",
                     })
            {
                var c = Parse(args);
                Assert.AreEqual("p.str", c.Path, args);
                Assert.AreEqual(EffectCommandEnd.Unit(123), c.Anchor, args);
                Assert.AreEqual(EffectCommandEnd.Cell(45, 60), c.Other, args);
                Assert.AreEqual(5, c.Hits, args);
                Assert.IsTrue(c.Loop, args);
            }
        }

        [Test]
        public void RepeatedOptionIsAnError()
        {
            AssertError("p.str on=self on=123");
            AssertError("p.str other=1 other=2");
            AssertError("p.str hits=2 on=self hits=2");
        }

        [Test]
        public void UnknownOptionIsAnError()
        {
            AssertError("p.str foo=1");
            AssertError("p.str hits=2 foo=1 loop");
        }

        [Test]
        public void MalformedEndIsAnError()
        {
            AssertError("p.str on=");
            AssertError("p.str on=45,60");
            AssertError("p.str on=-1");
            AssertError("p.str on=bob");
            AssertError("p.str other=");
            AssertError("p.str other=45,");
            AssertError("p.str other=1,2,3");
        }

        [Test]
        public void OptionsWithoutAPathAreAnError()
        {
            AssertError("on=self");
            AssertError("10 20 hits=2 loop");
        }

        [Test]
        public void PathWithSpacesAndOptions()
        {
            var c = Parse("blast mine.str 10 20 other=77 hits=3 loop");
            Assert.AreEqual(EffectCommandKind.PlayAtCell, c.Kind);
            Assert.AreEqual("blast mine.str", c.Path);
            Assert.AreEqual(EffectCommandEnd.Cell(10, 20), c.Anchor);
            Assert.AreEqual(EffectCommandEnd.Unit(77), c.Other);
            Assert.AreEqual(3, c.Hits);
            Assert.IsTrue(c.Loop);

            var quoted = Parse("\"fire dragon.str\" on=123");
            Assert.AreEqual("fire dragon.str", quoted.Path);
            Assert.AreEqual(EffectCommandEnd.Unit(123), quoted.Anchor);
        }

        [Test]
        public void PathEndingInSlashIsKeptAsAFolder()
        {
            var plain = Parse("texture/effect/_imported/24/");
            Assert.AreEqual("texture/effect/_imported/24/", plain.Path);
            Assert.AreEqual(EffectCommandEnd.Self, plain.Anchor);

            var c = Parse("texture/effect/_imported/24/ on=123 other=self hits=5 loop");
            Assert.AreEqual("texture/effect/_imported/24/", c.Path);
            Assert.AreEqual(EffectCommandEnd.Unit(123), c.Anchor);
            Assert.AreEqual(EffectCommandEnd.Self, c.Other);
            Assert.AreEqual(5, c.Hits);
            Assert.IsTrue(c.Loop);
        }
    }
}
