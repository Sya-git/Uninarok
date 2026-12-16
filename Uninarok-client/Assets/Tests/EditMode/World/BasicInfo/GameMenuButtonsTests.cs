using System;
using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0025 FR-7, FR-8, FR-9 (PLAN-0025 4.1): ordem, nomes e avisos dos botões do menu.
    public class GameMenuButtonsTests
    {
        // A ordem da tela (FR-7), linha a linha, em 5 colunas
        private readonly (GameMenuButton Button, string Title)[] _expected =
        {
            (GameMenuButton.Status, "Status"),
            (GameMenuButton.Equipment, "Equipamento"),
            (GameMenuButton.Inventory, "Inventário"),
            (GameMenuButton.Skills, "Skills"),
            (GameMenuButton.Party, "Grupo"),

            (GameMenuButton.Guild, "Guild"),
            (GameMenuButton.Quests, "Quests"),
            (GameMenuButton.Map, "Mapa"),
            (GameMenuButton.Navigation, "Navegação"),
            (GameMenuButton.Options, "Opções"),

            (GameMenuButton.Bank, "Banco"),
            (GameMenuButton.Replay, "Replay"),
            (GameMenuButton.Mail, "Correio"),
            (GameMenuButton.Achievements, "Conquistas"),
            (GameMenuButton.Tips, "Dicas"),

            (GameMenuButton.CashShop, "Loja de cash"),
            (GameMenuButton.Shortcuts, "Atalhos"),
            (GameMenuButton.Attendance, "Presença"),
            (GameMenuButton.AdventurerAgency, "Agência de aventureiros"),
            (GameMenuButton.Reputation, "Reputação"),

            (GameMenuButton.Probabilities, "Probabilidades"),
        };

        [Test, Ignore("pending T1.7")]
        public void Buttons_AreTwentyOneInScreenOrder()
        {
            var buttons = (GameMenuButton[])Enum.GetValues(typeof(GameMenuButton));

            Assert.AreEqual(21, GameMenuButtons.Count);
            Assert.AreEqual(GameMenuButtons.Count, buttons.Length);
            for (int i = 0; i < buttons.Length; i++)
            {
                Assert.AreEqual(_expected[i].Button, buttons[i], $"posição {i}");
                Assert.AreEqual(i, (int)buttons[i], "o valor é o índice na grade");
            }
        }

        [Test, Ignore("pending T1.7")]
        public void Title_IsThePortugueseNameOfEachButton()
        {
            foreach (var (button, title) in _expected)
                Assert.AreEqual(title, GameMenuButtons.Title(button), button.ToString());
        }

        [Test, Ignore("pending T1.7")]
        public void HasAlert_StatusFollowsStatusPointsOnly()
        {
            Assert.IsTrue(GameMenuButtons.HasAlert(GameMenuButton.Status, 1, 0, false));
            Assert.IsFalse(GameMenuButtons.HasAlert(GameMenuButton.Status, 0, 1, true));
        }

        [Test, Ignore("pending T1.7")]
        public void HasAlert_SkillsFollowsSkillPointsOnly()
        {
            Assert.IsTrue(GameMenuButtons.HasAlert(GameMenuButton.Skills, 0, 1, false));
            Assert.IsFalse(GameMenuButtons.HasAlert(GameMenuButton.Skills, 1, 0, true));
        }

        [Test, Ignore("pending T1.7")]
        public void HasAlert_InventoryFollowsNewItemOnly()
        {
            Assert.IsTrue(GameMenuButtons.HasAlert(GameMenuButton.Inventory, 0, 0, true));
            Assert.IsFalse(GameMenuButtons.HasAlert(GameMenuButton.Inventory, 1, 1, false));
        }

        [Test, Ignore("pending T1.7")]
        public void HasAlert_OtherButtonsNeverAlert()
        {
            foreach (var (button, _) in _expected)
            {
                if (button is GameMenuButton.Status or GameMenuButton.Skills or GameMenuButton.Inventory)
                    continue;

                Assert.IsFalse(GameMenuButtons.HasAlert(button, 1, 1, true), button.ToString());
            }
        }
    }
}
