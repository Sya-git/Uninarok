using System;
using UnityEngine;

namespace Uninarok.World.Chat
{
    /// <summary>
    /// Ids da tabela de mensagens do cliente original: o número que o servidor manda é o índice da linha, base 0
    /// (SPEC-0022 FR-13, plano §1).
    /// </summary>
    internal static class ChatMessageIds
    {
        // Recusas de sussurro, na ordem dos resultados 1 a 3 do WHISPER_ACK (FR-10).
        public const int WhisperTargetOffline = 148;   // MSI_NOT_EXIST_CHARACTER
        public const int WhisperIgnoresYou = 149;      // MSI_NO_RECEIVE_MODE
        public const int WhisperIgnoresAll = 150;      // MSI_NO_RECEIVE_MODE_FOR_ALL

        public const int WhisperIgnoreListEmpty = 192; // MSI_NOWHISPERLIST

        // Salas de chat (FR-23, FR-25, FR-26).
        public const int RoomLimitExceeded = 65;       // MSI_TOO_MANY_ROOM
        public const int RoomSameTitle = 66;           // MSI_SAME_ROOM_TITLE
        public const int RoomFull = 67;                // MSI_TOO_MANY_PEOPLE_IN_ROOM
        public const int RoomKicked = 68;              // MSI_YOU_HAVE_BANNED_FROM_THE_ROOM
        public const int NotEnoughZeny = 55;           // MSI_INSUFFICIENT_MONEY
        // Loja de NPC (SPEC-0029 FR-8): resultado da compra e da venda.
        public const int ShopDealCompleted = 54;       // MSI_DEAL_SUCCESS
        public const int ShopOverweight = 56;          // peso acima do limite
        public const int ShopDealFailed = 57;          // falha na negociação
        public const int ShopTooManyItems = 221;       // itens demais, sem espaço no inventário
        public const int ShopAmountLimit = 3568;       // quantidade acima do limite

        public const int RoomEntered = 179;            // MSI_USERGETINTHEROOM
        public const int RoomLeft = 180;               // MSI_USERGETOUTOFTHEROOM
        public const int RoomMemberKicked = 181;       // MSI_USERGETOUTOFTHEROOMBYFORCE

        /// <summary>Resposta a <c>/ex nome</c> (tipo 0) e <c>/in nome</c> (tipo 1): resultado 0 sucesso, 1 falha, 2 lista cheia (FR-12).</summary>
        public static int WhisperIgnore(byte type, byte result) =>
            (type == 0 ? 193 : 196) + Math.Min((int)result, 2); // MSI_WHISPERIGNORE*, MSI_WHISPERNOIGNORE*

        /// <summary>Resposta a <c>/exall</c> (tipo 0) e <c>/inall</c> (tipo 1): resultado 0 sucesso, o resto falha (FR-12).</summary>
        public static int WhisperIgnoreAll(byte type, byte result) =>
            (type == 0 ? 58 : 60) + (result == 0 ? 0 : 1); // MSI_REFUSE_HEAR_ALL .. MSI_REQ_HEAR_ALL_FAIL

        /// <summary>Recusa da skill 1 (emote, sentar, sala): o <c>BType</c> escolhe a mensagem (FR-15).</summary>
        public static int BasicSkillRefused(int btype) => 159 + btype; // MSI_SKILL_FAIL_*

        /// <summary>
        /// Texto do id, sem preencher <c>%s</c>/<c>%d</c>. Id fora da tabela (ou sem tabela) vira <c>[msg N]</c>.
        /// <paramref name="message"/> devolve null para o id que não existe.
        /// </summary>
        public static string Text(Func<int, string> message, int id)
        {
            var text = message?.Invoke(id);
            if (!string.IsNullOrEmpty(text)) return text;
            Debug.Log($"[Chat] mensagem {id} fora da tabela do cliente.");
            return $"[msg {id}]";
        }
    }
}
