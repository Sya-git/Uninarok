using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Skills;

namespace Uninarok.RoImport.Tests
{
    /// <summary>SPEC-0014 FR-11 (PLAN-0014 6): o <c>skill.h</c> real do Hercules. NeedsData: ignorado quando o arquivo não existe.</summary>
    [Category("NeedsData")]
    public class RoHerculesUnitTypesReferenceTests
    {
        RoHerculesUnitTypes _units;

        [OneTimeSetUp]
        public void Read()
        {
            string db = RoSkillDataImporter.SkillDbPathFor(new RoImportOptions());
            string skillH = RoSkillDataImporter.FindSkillH(db);
            if (skillH == null) Assert.Ignore("Hercules skill.h not found beside " + db);
            Assert.IsTrue(RoHerculesUnitTypes.TryRead(File.ReadAllText(skillH), out _units, out string reason), reason);
        }

        [TestCase(126, "UNT_SAFETYWALL")]
        [TestCase(127, "UNT_FIREWALL")]
        [TestCase(128, "UNT_WARP_WAITING")]
        [TestCase(129, "UNT_WARP_ACTIVE")]
        [TestCase(261, "UNT_FIRE_RAIN")]
        public void Fr11_TheRealEnum_NamesTheUnitType(int unitType, string name)
        {
            Assert.IsTrue(_units.TryGetNames(unitType, out IReadOnlyList<string> names), "no name for " + unitType);
            CollectionAssert.AreEqual(new[] { name }, names);
        }

        [Test]
        public void Fr11_TheRealEnum_CollidesAt193()
        {
            Assert.IsTrue(_units.TryGetNames(193, out IReadOnlyList<string> names));
            Assert.AreEqual(2, names.Count, string.Join(", ", names));
            CollectionAssert.Contains(names, "UNT_GD_LEADERSHIP");
        }
    }
}
