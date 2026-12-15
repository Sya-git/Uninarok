using System;
using UnityEngine;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-21; PLAN-0022 4.8, D8, D18. Os emotes que o jogador faz por comando (Assets/Data/UI/ChatEmotes.asset),
    // gerado dos dados do cliente por Tools/Ragnarok/UI/Import Chat Emotes: não editar à mão.
    public sealed class ChatEmotes : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            /// <summary>O tipo de emote do servidor (<c>ET_*</c>).</summary>
            public int Type;
            /// <summary>O comando principal: o texto de <c>MSI_EMOTION_*</c>, ou o primeiro declarado quando não há texto.</summary>
            public string Command;
            /// <summary>Os outros comandos que o cliente declara para o mesmo emote.</summary>
            public string[] Aliases;
        }

        // Na ordem de EMOTION_ORDERLIST; no fim, os que têm comando e não estão nela.
        public Entry[] Entries = Array.Empty<Entry>();
    }
}
