using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-11, FR-13 (PLAN-0024 §4.5, §6): vídeo com prazo de confirmação.
    // Escritos antes do código (T3.1); T3.2 cria o VideoModel e escreve os corpos reais.
    public class VideoModelTests
    {
        const string Pending = "pending T3.2";

        [Test, Ignore(Pending)]
        public void Apply_GuardaAAnteriorEAplicaEIniciaOPrazo() => Assert.Fail(Pending);

        [Test, Ignore(Pending)]
        public void Keep_GravaNasPrefsEEncerraOPrazo() => Assert.Fail(Pending);

        [Test, Ignore(Pending)]
        public void Revert_ReaplicaAAnteriorENaoGrava() => Assert.Fail(Pending);

        [Test, Ignore(Pending)]
        public void Tick_PrazoDe15sAcabando_RevertEDevolveVerdadeiro() => Assert.Fail(Pending);

        [Test, Ignore(Pending)]
        public void Tick_SemAplicar_NaoFazNada() => Assert.Fail(Pending);

        [Test, Ignore(Pending)]
        public void ApplySaved_AplicaAsPrefsSemPrazo() => Assert.Fail(Pending);
    }
}
