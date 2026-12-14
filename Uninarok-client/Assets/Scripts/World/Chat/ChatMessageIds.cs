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
