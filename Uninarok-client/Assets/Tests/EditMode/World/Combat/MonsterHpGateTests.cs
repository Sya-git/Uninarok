using NUnit.Framework;
using Uninarok.World.View;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-8 (plano 4.9): com a opção desligada o CombatOverlay não desenha barra de monstro; o resto segue.
    public sealed class MonsterHpGateTests
    {
        [Test]
        public void ShowMonsterHp_DefaultsToTrue()
        {
            var go = new UnityEngine.GameObject("o");
            try { Assert.IsTrue(go.AddComponent<CombatOverlay>().ShowMonsterHp); }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void DamagedMonster_ShowsBarOnlyWhenTheOptionIsOn()
        {
            Assert.IsTrue(CombatOverlay.ShowsMonsterBar(EntityKind.Monster, EntityState.Standing, 50, 100, true));
            Assert.IsFalse(CombatOverlay.ShowsMonsterBar(EntityKind.Monster, EntityState.Standing, 50, 100, false));
        }

        [Test]
        public void NonMonsterOrFullOrDeadMonster_NeverShowsBar()
        {
            Assert.IsFalse(CombatOverlay.ShowsMonsterBar(EntityKind.Player, EntityState.Standing, 50, 100, true));
            Assert.IsFalse(CombatOverlay.ShowsMonsterBar(EntityKind.Monster, EntityState.Standing, 100, 100, true));
            Assert.IsFalse(CombatOverlay.ShowsMonsterBar(EntityKind.Monster, EntityState.Dead, 50, 100, true));
            Assert.IsFalse(CombatOverlay.ShowsMonsterBar(EntityKind.Monster, EntityState.Standing, 0, 100, true));
        }
    }
}
