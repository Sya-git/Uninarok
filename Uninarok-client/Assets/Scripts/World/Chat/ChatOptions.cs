using System;

namespace Uninarok.World.Chat
{
    // A ordem é a de Keys e Defaults em ChatOptions.
    internal enum ChatOption { SkillFail, PublicTalk }

    /// <summary>
    /// Os liga e desliga do chat (SPEC-0022 FR-19, plano §4.9). As opções de jogo e de áudio que viviam aqui passaram para
    /// <see cref="GameOptions"/> (SPEC-0024 plano §4.7). Sem <see cref="IChatPrefs"/> valem só em memória; com elas, são lidos
    /// e guardados neste computador. Thread principal.
    /// </summary>
    public sealed class ChatOptions
    {
        static readonly string[] Keys = { "skillfail", "nm" };
        static readonly int[] Defaults = { 1, 1 };

        readonly int[] _values = (int[])Defaults.Clone();
        IChatPrefs _prefs;

        /// <summary>Um estado mudou ou as preferências foram lidas: quem aplica relê o que lhe interessa.</summary>
        public event Action Changed;

        public bool SkillFail => IsOn(ChatOption.SkillFail);
        /// <summary><c>/nm</c>: as falas públicas aparecem no chat.</summary>
        public bool PublicTalk => IsOn(ChatOption.PublicTalk);

        public void Load(IChatPrefs prefs)
        {
            _prefs = prefs ?? throw new ArgumentNullException(nameof(prefs));
            for (int i = 0; i < _values.Length; i++)
                _values[i] = Math.Max(0, Math.Min(1, prefs.GetOption(Keys[i], Defaults[i])));
            Changed?.Invoke();
        }

        /// <summary>Inverte um liga e desliga e diz o novo estado.</summary>
        internal bool Toggle(ChatOption option)
        {
            Set(option, IsOn(option) ? 0 : 1);
            return IsOn(option);
        }

        internal void Set(ChatOption option, int value)
        {
            _values[(int)option] = value;
            _prefs?.SetOption(Keys[(int)option], value);
            Changed?.Invoke();
        }

        bool IsOn(ChatOption option) => _values[(int)option] != 0;
    }
}
