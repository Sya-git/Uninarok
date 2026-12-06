using NUnit.Framework;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-11 (PLAN-0015 4.2): unidades de skill de chão como entidades do modelo. Teste primeiro: ignorados até T2.2.
    public class SkillUnitsTests
    {
        const string Pending = "pending T2.2";
        const uint A = 0x068EB5F0, B = 0x068EB5F1, Creator = 2000003;
        const int FireWallUnit = 0x7F;

        [Test, Ignore(Pending)]
        public void SkillUnits_Upsert_AddsAUnitWithItsFields()
        {
            var units = new SkillUnits();
            int i = units.Upsert(UnitEntry(A, Creator, 152, 203, FireWallUnit, radius: 3, level: 5));
            Assert.AreEqual(1, units.Count);
            ref readonly var u = ref units[i];
            Assert.AreEqual((A, Creator, FireWallUnit, 3, 5), (u.Id, u.CreatorId, u.UnitType, u.Radius, u.Level));
            Assert.AreEqual((152, 203, true), ((int)u.X, (int)u.Y, u.Visible));
            Assert.IsTrue(units.TryGet(A, out int found));
            Assert.AreEqual(i, found);
        }

        [Test, Ignore(Pending)]
        public void SkillUnits_Upsert_OfTheSameId_UpdatesInPlace()
        {
            var units = new SkillUnits();
            int first = units.Upsert(UnitEntry(A, Creator, 152, 203, FireWallUnit));
            int version = units[first].Version;
            int second = units.Upsert(UnitEntry(A, Creator, 153, 204, FireWallUnit, level: 6));
            Assert.AreEqual(first, second, "o mesmo índice: sem remover e recriar");
            Assert.AreEqual(1, units.Count);
            Assert.AreEqual((153, 204, 6), ((int)units[second].X, (int)units[second].Y, units[second].Level));
            Assert.AreNotEqual(version, units[second].Version);
        }

        [Test, Ignore(Pending)]
        public void SkillUnits_HiddenUnit_IsKept_NotVisible()
        {
            var units = new SkillUnits();
            int i = units.Upsert(UnitEntry(A, Creator, 152, 203, 0xB0, visible: false));
            Assert.AreEqual(1, units.Count);
            Assert.IsFalse(units[i].Visible);
            units.Upsert(UnitEntry(A, Creator, 152, 203, 0xB0, visible: true));
            Assert.IsTrue(units[units.Count - 1].Visible);
            Assert.AreEqual(1, units.Count, "aparecer não duplica");
        }

        [Test, Ignore(Pending)]
        public void SkillUnits_Remove_ReturnsTheUnit_AndKeepsTheOthers()
        {
            var units = new SkillUnits();
            units.Upsert(UnitEntry(A, Creator, 152, 203, FireWallUnit));
            units.Upsert(UnitEntry(B, Creator, 153, 203, FireWallUnit));
            Assert.IsTrue(units.Remove(A, out var removed));
            Assert.AreEqual((A, 152), (removed.Id, (int)removed.X));
            Assert.AreEqual(1, units.Count);
            Assert.IsFalse(units.TryGet(A, out _));
            Assert.IsTrue(units.TryGet(B, out int i));
            Assert.AreEqual(B, units[i].Id);
        }

        [Test, Ignore(Pending)]
        public void SkillUnits_Remove_OfAnUnknownId_IsFalse()
        {
            var units = new SkillUnits();
            units.Upsert(UnitEntry(A, Creator, 152, 203, FireWallUnit));
            Assert.IsFalse(units.Remove(B, out _));
            Assert.AreEqual(1, units.Count);
        }

        [Test, Ignore(Pending)]
        public void SkillUnits_Clear_RemovesEverything()
        {
            var units = new SkillUnits();
            units.Upsert(UnitEntry(A, Creator, 152, 203, FireWallUnit));
            units.Upsert(UnitEntry(B, Creator, 153, 203, 0xB0, visible: false));
            units.Clear();
            Assert.AreEqual(0, units.Count);
            Assert.IsFalse(units.TryGet(A, out _));
        }

        [Test, Ignore(Pending)]
        public void SkillUnits_ThroughTheSession_FollowTheServer_AndTheMapEnd()
        {
            using var rig = new SkillRig(null, FireWall);
            rig.Rig.Client.Deliver(UnitEntry(A, rig.Own, 152, 203, FireWallUnit));
            rig.Rig.Client.Deliver(UnitEntry(B, rig.Own, 153, 203, FireWallUnit));
            Assert.AreEqual(2, rig.Session.SkillUnits.Count);
            rig.Rig.Client.Deliver(new Uninarok.Networking.Packets.In.Map.SKILL_UNIT_REMOVE(WorldSessionTests.Hex(WorldSessionTests.Le(A))));
            Assert.AreEqual(1, rig.Session.SkillUnits.Count);
            rig.Session.EndMap();
            Assert.AreEqual(0, rig.Session.SkillUnits.Count, "EndMap limpa");
        }
    }
}
