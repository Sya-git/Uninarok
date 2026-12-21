using NUnit.Framework;
using UnityEngine;

namespace Uninarok.World.Tests
{
    // TASKS-0006 T15.2 (FR-17, D36): `SkillPlace.Point` guarda um ponto do mundo com a altura dele. Ignorado até a T15.3.
    public class SkillPlacePointTests
    {
        [Test, Ignore("pending T15.3")]
        public void Point_KeepsThePositionAndTheKind()
        {
            var p = SkillPlace.Point(new Vector3(12f, 3.5f, -7f));
            Assert.AreEqual(SkillPlaceKind.Point, p.Kind);
            Assert.AreEqual(new Vector3(12f, 3.5f, -7f), p.Position);
        }

        [Test, Ignore("pending T15.3")]
        public void Point_HasNoUnitOrCell()
        {
            var p = SkillPlace.Point(Vector3.one);
            Assert.AreEqual(0u, p.UnitId);
            Assert.AreEqual(0, p.X);
            Assert.AreEqual(0, p.Y);
        }
    }
}
