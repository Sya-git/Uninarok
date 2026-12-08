using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0014 FR-11 (PLAN-0014 4.8): o enum de tipos de unidade do <c>skill.h</c>, sobre texto sintético.</summary>
    public class RoHerculesUnitTypesTests
    {
        const string Head = "/// The client view ids for land skills.\nenum {\n";

        static RoHerculesUnitTypes Read(string text)
        {
            Assert.IsTrue(RoHerculesUnitTypes.TryRead(text, out RoHerculesUnitTypes units, out string reason), reason);
            Assert.IsNull(reason);
            return units;
        }

        static IReadOnlyList<string> Names(RoHerculesUnitTypes units, int unitType)
        {
            Assert.IsTrue(units.TryGetNames(unitType, out IReadOnlyList<string> names), "no name for " + unitType);
            return names;
        }

        [Test]
        public void Fr11_ExplicitDecimalAndHexValues_AndImplicitIncrement()
        {
            RoHerculesUnitTypes units = Read(Head + "\tUNT_A = 0x7e,\n\tUNT_B,\n\tUNT_C = 200,\n\tUNT_D,\n\tUNT_E = 0X1F\n};\n");

            CollectionAssert.AreEqual(new[] { "UNT_A" }, Names(units, 126));
            CollectionAssert.AreEqual(new[] { "UNT_B" }, Names(units, 127));
            CollectionAssert.AreEqual(new[] { "UNT_C" }, Names(units, 200));
            CollectionAssert.AreEqual(new[] { "UNT_D" }, Names(units, 201));
            CollectionAssert.AreEqual(new[] { "UNT_E" }, Names(units, 31));
        }

        [Test]
        public void Fr11_Comments_AreIgnored()
        {
            RoHerculesUnitTypes units = Read(Head
                + "\tUNT_A = 10, // UNT_LINE,\n"
                + "\t/**\n\t * UNT_BLOCK = 50,\n\t **/\n"
                + "\tUNT_B, /* }; */\n"
                + "\t// UNT_OFF,\n"
                + "\tUNT_C,\n};\n");

            CollectionAssert.AreEqual(new[] { "UNT_B" }, Names(units, 11));
            CollectionAssert.AreEqual(new[] { "UNT_C" }, Names(units, 12));
            Assert.IsFalse(units.TryGetNames(50, out _));
        }

        [Test]
        public void Fr11_OnlyTheMarkedEnum_IsRead()
        {
            RoHerculesUnitTypes units = Read("enum {\n\tOTHER_BEFORE = 1,\n};\n" + Head + "\tUNT_A = 5\n};\nenum x {\n\tOTHER_AFTER = 6,\n};\n");

            CollectionAssert.AreEqual(new[] { "UNT_A" }, Names(units, 5));
            Assert.IsFalse(units.TryGetNames(1, out _));
            Assert.IsFalse(units.TryGetNames(6, out _));
        }

        [Test]
        public void Fr11_TwoNamesWithOneValue_AreACollision()
        {
            RoHerculesUnitTypes units = Read(Head + "\tUNT_A = 192,\n\tUNT_B,\n\tUNT_GUILD = 0xc1,\n};\n");

            CollectionAssert.AreEqual(new[] { "UNT_B", "UNT_GUILD" }, Names(units, 193));
        }

        [Test]
        public void Fr11_AValueWithoutName_ReturnsFalse()
        {
            RoHerculesUnitTypes units = Read(Head + "\tUNT_A = 5\n};\n");

            Assert.IsFalse(units.TryGetNames(6, out IReadOnlyList<string> names));
            Assert.IsEmpty(names);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("enum {\n\tUNT_A = 1,\n};\n")]
        [TestCase("/// The client view ids for land skills.\nstruct x { int a; };\nenum {\n\tUNT_A = 1,\n};\n")]
        [TestCase(Head + "\tUNT_A = 1,\n")]
        [TestCase(Head + "};\n")]
        [TestCase(Head + "\tUNT_A = 1,\n\tUNT_B = UNT_A + 4,\n\tUNT_C,\n};\n")]
        public void Fr11_AnUnusableText_ReturnsFalseWithAReason(string text)
        {
            Assert.IsFalse(RoHerculesUnitTypes.TryRead(text, out RoHerculesUnitTypes units, out string reason));
            Assert.IsNull(units);
            Assert.That(reason, Is.Not.Empty);
        }
    }
}
