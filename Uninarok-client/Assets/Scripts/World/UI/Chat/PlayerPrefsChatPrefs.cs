using UnityEngine;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-32; PLAN-0022 4.5. O modo do campo de mensagem, lembrado neste computador. Lido uma vez: quem pergunta é
    // o chat a cada frame.
    public sealed class PlayerPrefsChatPrefs : IChatPrefs
    {
        public const string AlwaysFocusKey = "Uninarok.chat.alwaysFocus";

        bool _alwaysFocus = PlayerPrefs.GetInt(AlwaysFocusKey, 0) != 0;

        public bool AlwaysFocus
        {
            get => _alwaysFocus;
            set
            {
                _alwaysFocus = value;
                // Grava já: só muda por ação do usuário.
                PlayerPrefs.SetInt(AlwaysFocusKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
