using System;

namespace Uninarok.World
{
    /// <summary>Botões do menu do jogo; a ordem é a da tela, em 5 colunas (SPEC-0025 FR-7; PLAN-0025 4.1).</summary>
    public enum GameMenuButton : byte
    {
        Status, Equipment, Inventory, Skills, Party,
        Guild, Quests, Map, Navigation, Options,
        Bank, Replay, Mail, Achievements, Tips,
        CashShop, Shortcuts, Attendance, AdventurerAgency, Reputation,
        Probabilities,
    }

    /// <summary>Nomes e avisos dos botões do menu (SPEC-0025 FR-8, FR-9; PLAN-0025 4.1).</summary>
    public static class GameMenuButtons
    {
        public const int Count = 21;

        /// <summary>Nome do tooltip, em pt-BR.</summary>
        public static string Title(GameMenuButton button) => button switch
        {
            GameMenuButton.Status => "Status",
            GameMenuButton.Equipment => "Equipamento",
            GameMenuButton.Inventory => "Inventário",
            GameMenuButton.Skills => "Skills",
            GameMenuButton.Party => "Grupo",
            GameMenuButton.Guild => "Guild",
            GameMenuButton.Quests => "Quests",
            GameMenuButton.Map => "Mapa",
            GameMenuButton.Navigation => "Navegação",
            GameMenuButton.Options => "Opções",
            GameMenuButton.Bank => "Banco",
            GameMenuButton.Replay => "Replay",
            GameMenuButton.Mail => "Correio",
            GameMenuButton.Achievements => "Conquistas",
            GameMenuButton.Tips => "Dicas",
            GameMenuButton.CashShop => "Loja de cash",
            GameMenuButton.Shortcuts => "Atalhos",
            GameMenuButton.Attendance => "Presença",
            GameMenuButton.AdventurerAgency => "Agência de aventureiros",
            GameMenuButton.Reputation => "Reputação",
            GameMenuButton.Probabilities => "Probabilidades",
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, null),
        };

        /// <summary>Status e skills com pontos para gastar; inventário com item novo.</summary>
        public static bool HasAlert(GameMenuButton button, int statusPoints, int skillPoints, bool newItem) =>
            button switch
            {
                GameMenuButton.Status => statusPoints > 0,
                GameMenuButton.Skills => skillPoints > 0,
                GameMenuButton.Inventory => newItem,
                _ => false,
            };
    }
}
