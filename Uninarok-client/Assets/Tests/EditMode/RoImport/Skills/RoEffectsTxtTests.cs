using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Effects;
using Uninarok.RoImport.Core.Skills;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0014 FR-11, FR-4, FR-5 (PLAN-0014 4.8): leitura do effects.txt sobre texto sintético.</summary>
    public class RoEffectsTxtTests
    {
        static RoEffectsTxt Parse(params string[] lines) => RoEffectsTxt.Parse(string.Join("\n", lines), "abc123");

        static string Describe(RoEffectsTxtRelation r) => $"{r.Role} {r.SkillId} {r.EffectId} {r.SkillWhen ?? "-"} @{r.Line}";

        [Test]
        public void Str_KeepsFileFolderAndFlags()
        {
            var source = Parse(
                "str\t10\tmaemor\t-\t1",
                "str\t87\tlexdivina\tcross\t0\tonce",
                "str\t668\tdfear\t-\t1\thold");

            RoEffectsTxtStr plain = source.Strs[10].Single();
            Assert.AreEqual(10, plain.EffectId);
            Assert.AreEqual(1, plain.Line);
            Assert.AreEqual("maemor", plain.File);
            Assert.AreEqual(string.Empty, plain.TextureFolder);
            Assert.IsTrue(plain.Attached);
            Assert.IsFalse(plain.Once);
            Assert.IsFalse(plain.Hold);
            Assert.AreEqual(0, plain.RandomTo);

            RoEffectsTxtStr once = source.Strs[87].Single();
            Assert.AreEqual("cross", once.TextureFolder);
            Assert.IsFalse(once.Attached);
            Assert.IsTrue(once.Once);

            Assert.IsTrue(source.Strs[668].Single().Hold);
            Assert.IsEmpty(source.Problems);
            Assert.AreEqual("abc123", source.Revision);
        }

        [Test]
        public void StrAndWav_ReadTheRandomRange_FR4()
        {
            var source = Parse(
                "str\t25\tfirewall%d\t-\t0\t1\t2",
                "wav\t26\teffect\\ef_icearrow%d\t192\t1\t3",
                "wav\t227\teffect\\EF_Bash\t0\tlistener");

            RoEffectsTxtStr str = source.Strs[25].Single();
            Assert.AreEqual("firewall%d", str.File);
            Assert.AreEqual(1, str.RandomFrom);
            Assert.AreEqual(2, str.RandomTo);

            RoEffectsTxtWav random = source.Wavs[26].Single();
            Assert.AreEqual("effect\\ef_icearrow%d", random.File);
            Assert.AreEqual(192, random.DelayMs);
            Assert.AreEqual(1, random.RandomFrom);
            Assert.AreEqual(3, random.RandomTo);

            RoEffectsTxtWav listener = source.Wavs[227].Single();
            Assert.AreEqual(0, listener.RandomTo);
            Assert.AreEqual(1, source.UnsupportedCounts["wav listener"]);
            Assert.IsEmpty(source.Problems);
        }

        [Test]
        public void Rows_GoToTheRowParser_WithIndexPerIdAndKind_FR4()
        {
            var source = Parse(
                "part\t15\t3D\tduration=500",
                "ring\t15\theight=2",
                "part\t15\t2D\tduration=600",
                "spr\t15\tsome\t1\t-",
                "func\t15\tquake\t10\t200",
                "part\t16\t3D\tduration=500");

            var rows = source.Rows[15];
            CollectionAssert.AreEqual(
                new[] { RoEffectRowKind.Part, RoEffectRowKind.Ring, RoEffectRowKind.Part, RoEffectRowKind.Spr, RoEffectRowKind.Quake },
                rows.Select(r => r.Kind));
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 0, 0 }, rows.Select(r => r.Index));
            Assert.AreEqual(3, rows[2].Line);
            Assert.AreEqual(0, source.Rows[16].Single().Index);
            Assert.AreEqual(3, source.LineCounts["part"]);
            Assert.IsEmpty(source.Problems);
            Assert.IsEmpty(source.UnsupportedCounts);
        }

        [Test]
        public void Length_IsKeptInTicks_AndTheLastOneWins()
        {
            var source = Parse("length\t95\t20", "length\t95\t30");

            Assert.AreEqual(30, source.LengthTicks[95]);
            Assert.AreEqual(1, source.Repeated.Count);
        }

        [Test]
        public void Relations_FallInTheirRoles_InFileOrder_FR5()
        {
            var source = Parse(
                "hit\t5\t1\t2",
                "caster\t5\t17",
                "cast\t5\t12",
                "struck\t5\tcaster\t93",
                "struck\t5\ttarget\t94",
                "used\t5\tcaster\t3",
                "used\t5\ttarget\t4",
                "ground\t5\tground\t89",
                "ground\t5\tcaster\t90",
                "skill\t5\tbeginCastEffectId\t16");

            CollectionAssert.AreEqual(new[]
            {
                "Hit 5 1 - @1", "Hit 5 2 - @1", "Caster 5 17 - @2", "Cast 5 12 - @3", "StruckCaster 5 93 - @4",
                "StruckTarget 5 94 - @5", "UsedCaster 5 3 - @6", "UsedTarget 5 4 - @7", "GroundCell 5 89 - @8",
                "GroundCaster 5 90 - @9", "Skill 5 16 beginCastEffectId @10",
            }, source.Relations.Select(Describe));
            Assert.IsEmpty(source.Problems);
            Assert.IsEmpty(source.Repeated);
        }

        [Test]
        public void MinusOne_IsKeptAsNoEffect_FR5()
        {
            var source = Parse("hit\t5\t-1\t7", "caster\t5\t-1", "cast\t5\t-1");

            CollectionAssert.AreEqual(new[] { -1, 7, -1, -1 }, source.Relations.Select(r => r.EffectId));
            Assert.IsEmpty(source.Problems);
        }

        [Test]
        public void HitCasterAndUnit_Repeated_TheLastLineWins_FR5()
        {
            var source = Parse(
                "hit\t11\t1\t2",
                "caster\t11\t3",
                "unit\t126\t315",
                "cast\t11\t12",
                "hit\t11\t4\t-1",
                "caster\t11\t5",
                "unit\t126\t316\tonce");

            CollectionAssert.AreEqual(new[] { "Cast 11 12 - @4", "Hit 11 4 - @5", "Hit 11 -1 - @5", "Caster 11 5 - @6" },
                source.Relations.Select(Describe));
            RoEffectsTxtUnit unit = source.Units.Single();
            Assert.AreEqual(126, unit.UnitType);
            Assert.AreEqual(316, unit.EffectId);
            Assert.AreEqual(7, unit.Line);
            Assert.IsTrue(unit.Once);
            Assert.AreEqual(3, source.Repeated.Count);
        }

        [Test]
        public void AccumulatingLines_KeepEveryEntry_AndListTheRepetition_FR5()
        {
            var source = Parse(
                "struck\t84\tcaster\t93",
                "struck\t84\tcaster\t93",
                "used\t84\ttarget\t1",
                "used\t84\ttarget\t2",
                "skill\t84\teffectId\t1",
                "skill\t84\teffectId\t2");

            Assert.AreEqual(6, source.Relations.Count);
            Assert.AreEqual(1, source.Repeated.Count);
            StringAssert.Contains("struck", source.Repeated[0]);
        }

        [Test]
        public void UnknownTypes_AreCountedAsUnsupported_FR11()
        {
            var source = Parse("# comentário", "", "misc\t1\t2", "status\t1\t2", "status\t3\t4", "novo\tx", "func\t1\tflash\t0\t1");

            Assert.AreEqual(1, source.UnsupportedCounts["misc"]);
            Assert.AreEqual(2, source.UnsupportedCounts["status"]);
            Assert.AreEqual(1, source.UnsupportedCounts["novo"]);
            Assert.AreEqual(1, source.UnsupportedCounts["func"]);
            Assert.AreEqual(2, source.LineCounts["status"]);
            Assert.IsEmpty(source.Problems);
        }

        [TestCase("str\t10\tmaemor\t-")]
        [TestCase("str\t10\tmaemor\t-\t2")]
        [TestCase("str\t10\tmaemor\t-\t1\t3")]
        [TestCase("str\t10\tmaemor\t-\t1\t3\t1")]
        [TestCase("wav\t10\tx\tsoon")]
        [TestCase("wav\t10\tx\t0\tloud")]
        [TestCase("length\tx\t20")]
        [TestCase("hit\t5\t1")]
        [TestCase("caster\t5\t-2")]
        [TestCase("cast\t-1\t12")]
        [TestCase("struck\t5\tground\t93")]
        [TestCase("ground\t5\ttarget\t93")]
        [TestCase("skill\t5\t\t93")]
        [TestCase("unit\t126\t315\ttwice")]
        [TestCase("part\t15\t4D\tduration=500")]
        public void BadLine_IsListedWithItsNumber_AndSkipped_FR11(string bad)
        {
            var source = Parse("# cabeçalho", bad, "cast\t1\t2");

            Assert.AreEqual(1, source.Problems.Count);
            StringAssert.StartsWith("linha 2: ", source.Problems[0]);
            Assert.IsEmpty(source.Strs);
            Assert.IsEmpty(source.Wavs);
            Assert.IsEmpty(source.Rows);
            Assert.IsEmpty(source.LengthTicks);
            Assert.IsEmpty(source.Units);
            Assert.AreEqual("Cast 1 2 - @3", Describe(source.Relations.Single()));
        }

        [Test]
        public void CrLfAndByteOrderMark_AreAccepted()
        {
            var source = RoEffectsTxt.Parse((char)0xFEFF + "# x\r\ncast\t1\t2\r\n", "abc123");

            Assert.AreEqual("Cast 1 2 - @2", Describe(source.Relations.Single()));
            Assert.IsEmpty(source.Problems);
            Assert.IsEmpty(source.UnsupportedCounts);
        }
    }
}
