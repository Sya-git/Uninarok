using NUnit.Framework;
using Uninarok.Networking.Packets;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-9 (plano §4.7, §6): OwnSkillUse.NoShift. Skill de suporte em monstro só com Shift ou com a opção.
    // O monstro está a 2 células do personagem (150, 200), dentro do alcance de Increase AGI.
    public sealed class OwnSkillUseNoShiftTests
    {
        const uint Poring = MonsterA;

        SkillRig _r;

        [SetUp]
        public void SetUp() => _r = new SkillRig(null, Bash, IncreaseAgi);

        [TearDown]
        public void TearDown() => _r.Dispose();

        OwnSkillUse Use => _r.Session.SkillUse;

        [Test]
        public void SuporteEmMonstro_SemShiftENoShiftDesligado_NaoUsa()
        {
            _r.Monster(Poring, 152, 200);
            Use.Choose(IncreaseAgi.Id);

            Assert.AreEqual(SkillUseResult.NotAllowedTarget, Use.UseOnUnit(Poring, false));
            Assert.AreEqual(0, _r.Count(PacketIds.USE_SKILL_TO_ID));
            Assert.AreEqual(SkillUseState.Armed, Use.State, "segue armada");
        }

        [Test]
        public void SuporteEmMonstro_ComShift_Usa()
        {
            _r.Monster(Poring, 152, 200);
            Use.Choose(IncreaseAgi.Id);

            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(Poring, true));
            Assert.AreEqual(1, _r.Count(PacketIds.USE_SKILL_TO_ID));
        }

        [Test]
        public void SuporteEmMonstro_ComNoShiftLigado_UsaSemShift()
        {
            _r.Monster(Poring, 152, 200);
            _r.Session.Options.Set(GameOption.NoShift, true);
            Assert.IsTrue(Use.NoShift, "a sessão levou a opção a OwnSkillUse");
            Use.Choose(IncreaseAgi.Id);

            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(Poring, false));
            Assert.AreEqual(1, _r.Count(PacketIds.USE_SKILL_TO_ID));
        }

        [Test]
        public void SuporteEmAliado_NaoDependeDeNoShift()
        {
            _r.Player(PlayerB, 152, 200);
            Use.Choose(IncreaseAgi.Id);
            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(PlayerB, false), "sem a opção");

            Use.Cancel();
            _r.Rig.Client.ClearRecords();
            _r.Session.Options.Set(GameOption.NoShift, true);
            Use.Choose(IncreaseAgi.Id);
            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(PlayerB, false), "com a opção");
        }

        [Test]
        public void SkillOfensivaEmMonstro_NaoMudaComNoShift()
        {
            _r.Monster(Poring, 151, 200);
            _r.Player(PlayerB, 150, 201);
            _r.Session.Options.Set(GameOption.NoShift, true);
            Use.Choose(Bash.Id);

            Assert.AreEqual(SkillUseResult.NotAllowedTarget, Use.UseOnUnit(PlayerB, false), "ofensiva em jogador segue recusada");
            Assert.AreEqual(SkillUseResult.Sent, Use.UseOnUnit(Poring, false), "em monstro segue permitida");
        }
    }
}
