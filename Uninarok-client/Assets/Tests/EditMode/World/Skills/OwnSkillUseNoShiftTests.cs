using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-9 (plano §4.7, §6): OwnSkillUse.NoShift. Skill de suporte em monstro só com Shift ou com a opção. Escritos antes
    // do código (T2.1); T2.6 troca os corpos pelos reais e retira o Ignore.
    public sealed class OwnSkillUseNoShiftTests
    {
        [Test, Ignore("pending T2.6")]
        public void SuporteEmMonstro_SemShiftENoShiftDesligado_NaoUsa()
        {
            Assert.Fail("pending T2.6");
        }

        [Test, Ignore("pending T2.6")]
        public void SuporteEmMonstro_ComShift_Usa()
        {
            Assert.Fail("pending T2.6");
        }

        [Test, Ignore("pending T2.6")]
        public void SuporteEmMonstro_ComNoShiftLigado_UsaSemShift()
        {
            Assert.Fail("pending T2.6");
        }

        [Test, Ignore("pending T2.6")]
        public void SuporteEmAliado_NaoDependeDeNoShift()
        {
            Assert.Fail("pending T2.6");
        }

        [Test, Ignore("pending T2.6")]
        public void SkillOfensivaEmMonstro_NaoMudaComNoShift()
        {
            Assert.Fail("pending T2.6");
        }
    }
}
