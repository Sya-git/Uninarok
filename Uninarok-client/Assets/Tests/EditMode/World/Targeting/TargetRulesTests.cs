using NUnit.Framework;
using Uninarok.World.View;

namespace Uninarok.World.Tests
{
    // SPEC-0021 FR-4, FR-5, FR-6 (PLAN-0021 4.3): as regras puras da escolha do alvo.
    public class TargetRulesTests
    {
        const uint OwnId = 1;

        static Entity Unit(EntityKind kind, EntityState state = EntityState.Standing, short job = 1002, uint id = 50) =>
            new Entity { Id = id, Kind = kind, State = state, Look = new EntityLook { Job = job } };

        static TargetKind KindOf(Entity e, bool invisible = false) => TargetRules.KindOf(in e, OwnId, invisible);

        static TargetCandidate At(TargetKind kind, TargetHit hit = TargetHit.Drawing, float depth = 10f) =>
            new TargetCandidate((uint)kind, kind, hit, depth);

        static bool Better(TargetCandidate a, TargetCandidate b, AimMode mode = AimMode.Walk) => TargetRules.Better(in a, in b, mode);

        // a vence b, e nunca o contrário
        static void AssertWins(TargetCandidate a, TargetCandidate b, AimMode mode = AimMode.Walk)
        {
            Assert.IsTrue(Better(a, b, mode), $"{a.Kind}/{a.Hit}/{a.Depth} deve vencer {b.Kind}/{b.Hit}/{b.Depth} em {mode}");
            Assert.IsFalse(Better(b, a, mode), $"{b.Kind}/{b.Hit}/{b.Depth} não pode vencer {a.Kind}/{a.Hit}/{a.Depth} em {mode}");
        }

        static void AssertRanks(AimMode mode, params (TargetKind kind, int rank)[] rows)
        {
            foreach (var r in rows) Assert.AreEqual(r.rank, TargetRules.Rank(r.kind, mode), $"{r.kind} em {mode}");
        }

        [Test]
        public void TargetRules_Order_MonsterItemNpc()
        {
            AssertRanks(AimMode.Walk,
                (TargetKind.None, -1), (TargetKind.Monster, 0), (TargetKind.Item, 1), (TargetKind.Npc, 2), (TargetKind.Portal, 3),
                (TargetKind.Player, 4), (TargetKind.Companion, 4), (TargetKind.Pet, 4), (TargetKind.Own, 5));

            // O tipo vale mais que o acerto e a profundidade.
            AssertWins(At(TargetKind.Monster, TargetHit.Cell, 20f), At(TargetKind.Item, TargetHit.Drawing, 5f));
            AssertWins(At(TargetKind.Item, TargetHit.Cell, 20f), At(TargetKind.Npc, TargetHit.Drawing, 5f));
            AssertWins(At(TargetKind.Npc, depth: 20f), At(TargetKind.Portal, depth: 5f));
            AssertWins(At(TargetKind.Portal, depth: 20f), At(TargetKind.Player, depth: 5f));
            AssertWins(At(TargetKind.Player, depth: 20f), At(TargetKind.Own, depth: 5f));

            Assert.AreEqual(TargetKind.Monster, KindOf(Unit(EntityKind.Monster)));
            Assert.AreEqual(TargetKind.Item, KindOf(Unit(EntityKind.Item, job: 0)));
            Assert.AreEqual(TargetKind.Npc, KindOf(Unit(EntityKind.Npc, job: 112)));
            Assert.AreEqual(TargetKind.Portal, KindOf(Unit(EntityKind.Npc, job: 45)));
            Assert.AreEqual(TargetKind.None, KindOf(Unit(EntityKind.Npc, job: 139)), "portal oculto");
            Assert.AreEqual(TargetKind.Player, KindOf(Unit(EntityKind.Player, job: 0)));
            Assert.AreEqual(TargetKind.Own, KindOf(Unit(EntityKind.Player, job: 0, id: OwnId)));
            Assert.AreEqual(TargetKind.Pet, KindOf(Unit(EntityKind.Pet)));
            Assert.AreEqual(TargetKind.Companion, KindOf(Unit(EntityKind.Homunculus)));
            Assert.AreEqual(TargetKind.Companion, KindOf(Unit(EntityKind.Mercenary)));
            Assert.AreEqual(TargetKind.Companion, KindOf(Unit(EntityKind.Elemental)));

            Assert.IsTrue(TargetRules.TakesPress(TargetKind.Monster));
            Assert.IsTrue(TargetRules.TakesPress(TargetKind.Item));
            Assert.IsTrue(TargetRules.TakesPress(TargetKind.Npc));
            foreach (var kind in new[] { TargetKind.None, TargetKind.Portal, TargetKind.Player, TargetKind.Own, TargetKind.Companion, TargetKind.Pet })
                Assert.IsFalse(TargetRules.TakesPress(kind), kind.ToString());
        }

        [Test]
        public void TargetRules_DrawingBeatsCell_ThenDepth()
        {
            foreach (var kind in new[] { TargetKind.Monster, TargetKind.Item })
            {
                // O desenho vence a célula mesmo estando mais longe.
                AssertWins(At(kind, TargetHit.Drawing, 20f), At(kind, TargetHit.Cell, 5f));
                // Com o mesmo acerto, o mais perto da câmera.
                AssertWins(At(kind, TargetHit.Drawing, 5f), At(kind, TargetHit.Drawing, 20f));
                AssertWins(At(kind, TargetHit.Cell, 5f), At(kind, TargetHit.Cell, 20f));
                Assert.IsFalse(Better(At(kind), At(kind)), "empate total não troca o alvo");
            }
        }

        [Test]
        public void TargetRules_DeadMonsterInvisible_NotTarget()
        {
            foreach (var kind in new[] { EntityKind.Monster, EntityKind.Pet, EntityKind.Homunculus, EntityKind.Mercenary, EntityKind.Elemental })
                Assert.AreEqual(TargetKind.None, KindOf(Unit(kind, EntityState.Dead)), $"{kind} morto");

            foreach (var kind in new[] { EntityKind.Monster, EntityKind.Player, EntityKind.Npc, EntityKind.Pet, EntityKind.Homunculus })
                Assert.AreEqual(TargetKind.None, KindOf(Unit(kind), invisible: true), $"{kind} invisível");
            Assert.AreEqual(TargetKind.None, KindOf(Unit(EntityKind.Player, id: OwnId), invisible: true), "próprio invisível");

            foreach (var mode in new[] { AimMode.Walk, AimMode.Offensive, AimMode.Support, AimMode.GroundSkill })
                AssertRanks(mode, (TargetKind.None, -1));
        }

        // SPEC-0028 FR-13: quem decide é o predicado IsHidden que os chamadores (UnitPicker, OwnInput, TargetNamesView) passam como
        // "invisible"; o TargetRules em si não muda.
        [Test, Ignore("pending T8.7")]
        public void TargetRules_CloakedNpc_NotTarget()
        {
            var cloaked = Unit(EntityKind.Npc, job: 112);
            cloaked.Options = Entity.OptionCloak;
            Assert.AreEqual(TargetKind.None, TargetRules.KindOf(in cloaked, OwnId, !cloaked.IsItem && EntityLookMapping.IsHidden(in cloaked)));

            var visible = Unit(EntityKind.Npc, job: 112);
            Assert.AreEqual(TargetKind.Npc, TargetRules.KindOf(in visible, OwnId, !visible.IsItem && EntityLookMapping.IsHidden(in visible)));

            var player = Unit(EntityKind.Player, job: 0);
            player.Options = Entity.OptionCloak;
            Assert.AreEqual(TargetKind.Player, TargetRules.KindOf(in player, OwnId, !player.IsItem && EntityLookMapping.IsHidden(in player)), "jogador não é camuflado aqui");
        }

        [Test]
        public void TargetRules_DeadPlayer_Target()
        {
            Assert.AreEqual(TargetKind.Player, KindOf(Unit(EntityKind.Player, EntityState.Dead, job: 0)));
        }

        [Test]
        public void TargetRules_Support_PlayersFirst()
        {
            AssertRanks(AimMode.Support,
                (TargetKind.Player, 0), (TargetKind.Companion, 0), (TargetKind.Own, 1), (TargetKind.Monster, 2), (TargetKind.Pet, 3),
                (TargetKind.Item, -1), (TargetKind.Npc, -1), (TargetKind.Portal, -1));

            AssertWins(At(TargetKind.Player, depth: 20f), At(TargetKind.Monster, depth: 5f), AimMode.Support);
            AssertWins(At(TargetKind.Companion, depth: 20f), At(TargetKind.Monster, depth: 5f), AimMode.Support);
            AssertWins(At(TargetKind.Own, depth: 20f), At(TargetKind.Monster, depth: 5f), AimMode.Support);
            AssertWins(At(TargetKind.Player, depth: 20f), At(TargetKind.Own, depth: 5f), AimMode.Support);
            AssertWins(At(TargetKind.Monster, depth: 20f), At(TargetKind.Pet, depth: 5f), AimMode.Support);
        }

        [Test]
        public void TargetRules_Offensive_NoItemsNpcs()
        {
            AssertRanks(AimMode.Offensive,
                (TargetKind.Monster, 0), (TargetKind.Player, 1), (TargetKind.Companion, 1), (TargetKind.Pet, 1), (TargetKind.Own, 2),
                (TargetKind.Item, -1), (TargetKind.Npc, -1), (TargetKind.Portal, -1));

            AssertWins(At(TargetKind.Monster, depth: 20f), At(TargetKind.Player, depth: 5f), AimMode.Offensive);
            AssertWins(At(TargetKind.Player, depth: 20f), At(TargetKind.Own, depth: 5f), AimMode.Offensive);
        }

        [Test]
        public void TargetRules_GroundSkill_None()
        {
            foreach (TargetKind kind in System.Enum.GetValues(typeof(TargetKind)))
                AssertRanks(AimMode.GroundSkill, (kind, -1));
        }
    }
}
