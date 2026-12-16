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
        public static string Title(GameMenuButton button) => throw new NotImplementedException();

        /// <summary>Status e skills com pontos para gastar; inventário com item novo.</summary>
        public static bool HasAlert(GameMenuButton button, int statusPoints, int skillPoints, bool newItem) =>
            throw new NotImplementedException();
    }
}
