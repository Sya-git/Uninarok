using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-1, FR-2, FR-6 (PLAN-0024 4.6): o aviso de morte vira o menu do jogo.
    // Escritos antes do código; os corpos reais entram em T4.2 (junto de RestartPromptTests, SPEC-0011).
    public class RestartPromptMenuTests
    {
        [Test, Ignore("pending T4.2")]
        public void Escape_Alive_OpensAndCloses()
        {
            // FR-1: Esc vivo e em jogo abre o menu (MenuOpen, Visible) e o segundo Esc fecha.
            Assert.Fail("pending T4.2");
        }

        [Test, Ignore("pending T4.2")]
        public void Escape_Dead_BehavesAsBefore()
        {
            // FR-2: Esc morto segue a regra da SPEC-0011 (aviso aberto, Close, sem MenuOpen).
            Assert.Fail("pending T4.2");
        }

        [Test, Ignore("pending T4.2")]
        public void Dying_WithMenuOpen_SwapsForDeathPrompt()
        {
            // FR-2: morrer com o menu aberto fecha MenuOpen e abre o aviso (IsOpen), com IsDead.
            Assert.Fail("pending T4.2");
        }

        [Test, Ignore("pending T4.2")]
        public void Resurrecting_ClosesPrompt()
        {
            // FR-6: levantar fecha o aviso e o menu não reabre sozinho.
            Assert.Fail("pending T4.2");
        }

        [Test, Ignore("pending T4.2")]
        public void LeavingInGame_ClosesMenu()
        {
            // FR-1: fora de InGame o Update fecha MenuOpen.
            Assert.Fail("pending T4.2");
        }
    }
}
