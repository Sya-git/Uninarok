using System;

namespace Uninarok.World.Chat
{
    // A ordem é a de Keys e Defaults em ChatOptions.
    internal enum ChatOption { NoCtrl, Bgm, Sound, Effect, Miss, SkillFail, PublicTalk, BgmVolume, SfxVolume }

    /// <summary>
    /// Os liga e desliga e os volumes do chat (SPEC-0022 FR-19, plano §4.9). Sem <see cref="IChatPrefs"/> valem só em
    /// memória; com elas, são lidos e guardados neste computador. Thread principal.
    /// </summary>
    public sealed class ChatOptions
    {
        public const int MaxVolume = 127;

        static readonly string[] Keys = { "noctrl", "bgm", "sound", "effect", "miss", "skillfail", "nm", "bgmVolume", "sfxVolume" };
        static readonly int[] Defaults = { 0, 1, 1, 1, 1, 1, 1, MaxVolume, MaxVolume };

        readonly int[] _values = (int[])Defaults.Clone();
        IChatPrefs _prefs;

        /// <summary>Um estado mudou ou as preferências foram lidas: quem aplica relê o que lhe interessa.</summary>
        public event Action Changed;

        /// <summary><c>/noctrl</c>: o clique simples ataca sem parar.</summary>
        public bool NoCtrl => IsOn(ChatOption.NoCtrl);
        public bool Bgm => IsOn(ChatOption.Bgm);
        public bool Sound => IsOn(ChatOption.Sound);
        public bool Effect => IsOn(ChatOption.Effect);
        public bool Miss => IsOn(ChatOption.Miss);
        public bool SkillFail => IsOn(ChatOption.SkillFail);
        /// <summary><c>/nm</c>: as falas públicas aparecem no chat.</summary>
        public bool PublicTalk => IsOn(ChatOption.PublicTalk);
        /// <summary>0 a <see cref="MaxVolume"/>.</summary>
        public int BgmVolume => _values[(int)ChatOption.BgmVolume];
        /// <summary>0 a <see cref="MaxVolume"/>.</summary>
        public int SfxVolume => _values[(int)ChatOption.SfxVolume];

        public void Load(IChatPrefs prefs)
        {
            _prefs = prefs ?? throw new ArgumentNullException(nameof(prefs));
            for (int i = 0; i < _values.Length; i++)
                _values[i] = Math.Max(0, Math.Min(MaxVolume, prefs.GetOption(Keys[i], Defaults[i])));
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
