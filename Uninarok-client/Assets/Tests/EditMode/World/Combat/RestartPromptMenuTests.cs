using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-1, FR-2, FR-6 (PLAN-0024 4.6): o aviso de morte vira o menu do jogo.
    public class RestartPromptMenuTests
    {
        Rig _rig;
        CombatSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            _settings = ScriptableObject.CreateInstance<CombatSettings>();
            _rig.Session.UseCombat(_settings);
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
            Object.DestroyImmediate(_settings);
        }

        RestartPrompt Prompt => _rig.Session.Restart;
        uint Own => _rig.Flow.Context.AccountId;
        uint Now => _rig.Clock.Now;

        void Frame(int ms = 50)
        {
            _rig.Local.AdvanceMs(ms);
            _rig.Model?.Advance(Now);
            _rig.Session.Timeline.Advance(Now);
            Prompt.Update(Now);
        }

        void Die() => _rig.Client.Deliver(VanishPacket(Own, 1));

        void Raise() => _rig.Client.Deliver(new RESURRECTION(Hex(Le(Own) + "0000")));

        [Test]
        public void Escape_Alive_OpensAndCloses()
        {
            // FR-1: Esc vivo e em jogo abre o menu (MenuOpen, Visible) e o segundo Esc fecha.
            Frame();
            Prompt.ToggleByEscape();
            Frame();
            Assert.IsTrue(Prompt.MenuOpen);
            Assert.IsTrue(Prompt.Visible);
            Assert.IsFalse(Prompt.IsOpen, "o aviso de morte não abre vivo");
            Assert.IsFalse(Prompt.IsDead);
            Prompt.ToggleByEscape();
            Assert.IsFalse(Prompt.MenuOpen);
            Assert.IsFalse(Prompt.Visible);
            Prompt.ToggleByEscape();
            Prompt.CloseMenu();
            Assert.IsFalse(Prompt.MenuOpen, "Continuar fecha o menu");
        }

        [Test]
        public void Escape_Dead_BehavesAsBefore()
        {
            // FR-2: Esc morto segue a regra da SPEC-0011 (aviso aberto, Close, sem MenuOpen).
            Die();
            Frame();
            Assert.IsTrue(Prompt.IsDead);
            Assert.IsTrue(Prompt.IsOpen);
            Assert.IsTrue(Prompt.Visible);
            Prompt.ToggleByEscape();
            Assert.IsFalse(Prompt.IsOpen, "Esc fecha o aviso");
            Assert.IsFalse(Prompt.MenuOpen);
            Assert.IsFalse(Prompt.Visible);
            Prompt.ToggleByEscape();
            Assert.IsTrue(Prompt.IsOpen, "e o abre de novo");
            Assert.IsFalse(Prompt.MenuOpen);
        }

        [Test]
        public void Dying_WithMenuOpen_SwapsForDeathPrompt()
        {
            // FR-2: morrer com o menu aberto fecha MenuOpen e abre o aviso (IsOpen), com IsDead.
            Frame();
            Prompt.ToggleByEscape();
            Assert.IsTrue(Prompt.MenuOpen);
            Die();
            Frame();
            Assert.IsFalse(Prompt.MenuOpen);
            Assert.IsTrue(Prompt.IsOpen);
            Assert.IsTrue(Prompt.IsDead);
        }

        [Test]
        public void Resurrecting_ClosesPrompt()
        {
            // FR-6: levantar fecha o aviso e o menu não reabre sozinho.
            Die();
            Frame();
            Assert.IsTrue(Prompt.IsOpen);
            Raise();
            Frame();
            Assert.IsFalse(Prompt.IsOpen);
            Assert.IsFalse(Prompt.IsDead);
            Assert.IsFalse(Prompt.MenuOpen, "não reabre sozinho");
            Assert.IsFalse(Prompt.Visible);
        }

        [Test]
        public void LeavingInGame_ClosesMenu()
        {
            // FR-1: fora de InGame o Update fecha MenuOpen.
            Frame();
            Prompt.ToggleByEscape();
            Assert.IsTrue(Prompt.MenuOpen);
            _rig.Session.EndMap();
            Prompt.Update(Now);
            Assert.IsFalse(Prompt.MenuOpen);
            Prompt.ToggleByEscape();
            Assert.IsFalse(Prompt.MenuOpen, "fora de jogo o Esc não abre o menu");
        }
    }
}
