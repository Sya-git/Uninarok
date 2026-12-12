using NUnit.Framework;
using Uninarok.RoImport.Core.Catalog.Tables;

namespace Uninarok.RoImport.Tests.Catalog
{
    // TASKS-0017 T2.2 (FR-4; PLAN-0017 4.4): a tabela de sons de acerto, sobre texto Lua sintético.
    public class RoWeaponHitTableTests
    {
        const string Ids = "Weapon_IDs = { WEAPONTYPE_NONE = 0, WEAPONTYPE_BOW = 11, WPCLASS_GUN_HANDGUN = 17, WEAPONTYPE_Main_Gauche = 31 }\n";

        [Test]
        public void ReadsEachEntryInTypeOrderWithItsConstantName()
        {
            const string lua = Ids +
                "WeaponHitWaveNameTable = {\n" +
                "  [Weapon_IDs.WEAPONTYPE_Main_Gauche] = \"_hit_sword.wav\",\n" +
                "  [Weapon_IDs.WPCLASS_GUN_HANDGUN] = \"_hit_권총.wav\",\n" +
                "  [Weapon_IDs.WEAPONTYPE_NONE] = \"_hit_mace.wav\",\n" +
                "  [Weapon_IDs.WEAPONTYPE_BOW] = \"_hit_arrow.wav\"\n" +
                "}";

            Assert.That(RoWeaponHitTable.TryRead(lua, out var rows, out string reason), Is.True, reason);

            Assert.That(rows, Is.EqualTo(new[]
            {
                (0, "WEAPONTYPE_NONE", "_hit_mace.wav"),
                (11, "WEAPONTYPE_BOW", "_hit_arrow.wav"),
                (17, "WPCLASS_GUN_HANDGUN", "_hit_권총.wav"),
                (31, "WEAPONTYPE_Main_Gauche", "_hit_sword.wav"),
            }));
        }

        [Test]
        public void ATypeWithoutAnEntryIsNotListed()
        {
            const string lua = Ids + "WeaponHitWaveNameTable = { [Weapon_IDs.WEAPONTYPE_BOW] = \"_hit_arrow.wav\" }";

            Assert.That(RoWeaponHitTable.TryRead(lua, out var rows, out string reason), Is.True, reason);

            Assert.That(rows.Count, Is.EqualTo(1));
            Assert.That(rows[0].Type, Is.EqualTo(11));
        }

        [TestCase("WeaponHitWaveNameTable = {}", "Weapon_IDs")]
        [TestCase(Ids, "WeaponHitWaveNameTable")]
        [TestCase(Ids + "WeaponHitWaveNameTable = {}", "no entries")]
        [TestCase("WeaponHitWaveNameTable = {", RoViewIdTables.WeaponTableFile)]
        [TestCase(null, RoViewIdTables.WeaponTableFile)]
        public void AnUnreadableTableGivesTheReason(string lua, string expected)
        {
            Assert.That(RoWeaponHitTable.TryRead(lua, out var rows, out string reason), Is.False);

            Assert.That(rows, Is.Null);
            Assert.That(reason, Does.Contain(RoViewIdTables.WeaponTableFile).And.Contain(expected));
        }
    }
}
