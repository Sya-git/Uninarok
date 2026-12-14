using UnityEngine;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-5, FR-32; PLAN-0022 4.5, 4.6. As preferências do chat, lembradas neste computador. Lidas uma vez: quem
    // pergunta é o chat a cada frame.
    public sealed class PlayerPrefsChatPrefs : IChatPrefs
    {
        public const string AlwaysFocusKey = "Uninarok.chat.alwaysFocus";
        public const string HeightKey = "Uninarok.chat.height";
        public const string HiddenKey = "Uninarok.chat.hidden";

        bool _alwaysFocus = PlayerPrefs.GetInt(AlwaysFocusKey, 0) != 0;
        float _height = PlayerPrefs.GetFloat(HeightKey, 0f);
        bool _hidden = PlayerPrefs.GetInt(HiddenKey, 0) != 0;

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

        public float Height
        {
            get => _height;
            set
            {
                _height = value;
                PlayerPrefs.SetFloat(HeightKey, value);
                PlayerPrefs.Save();
            }
        }

        public bool Hidden
        {
            get => _hidden;
            set
            {
                _hidden = value;
                PlayerPrefs.SetInt(HiddenKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
