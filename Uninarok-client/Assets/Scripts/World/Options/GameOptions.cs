using System;
using UnityEngine;
using Uninarok.Audio;

namespace Uninarok.World
{
    /// <summary>
    /// As opções de jogo e de áudio (SPEC-0024 FR-8, FR-9, FR-10, FR-12, FR-13, plano §4.3). Sem <see cref="IGameOptionsPrefs"/>
    /// valem só em memória; com elas, cada mudança é gravada na hora. Thread principal.
    /// </summary>
    public sealed class GameOptions
    {
        public const int MaxVolume = 127;

        // A ordem é a de GameOption.
        static readonly string[] OptionKeys = { "effects", "shake", "miss", "monsterHp", "noCtrl", "noShift", "confineMouse", "farZoom", "muteUnfocused" };
        static readonly bool[] OptionDefaults = { true, true, true, true, false, false, false, false, false };
        static readonly int ChannelCount = Enum.GetValues(typeof(SoundChannel)).Length;

        readonly bool[] _options = (bool[])OptionDefaults.Clone();
        readonly bool[] _channelOn = new bool[ChannelCount];
        readonly int[] _channelVolume = new int[ChannelCount];
        IGameOptionsPrefs _prefs;

        public GameOptions()
        {
            for (int i = 0; i < ChannelCount; i++)
            {
                _channelOn[i] = true;
                _channelVolume[i] = MaxVolume;
            }
        }

        /// <summary>Qualquer mudança, ou a leitura das prefs: quem aplica relê o que lhe interessa.</summary>
        public event Action Changed;

        /// <summary>A chave guardada de uma opção de jogo.</summary>
        public static string KeyOf(GameOption option) => OptionKeys[(int)option];

        /// <summary>A chave guardada do liga e desliga de um canal.</summary>
        public static string OnKeyOf(SoundChannel channel) => "audio." + ChannelName(channel) + ".on";

        /// <summary>A chave guardada do volume de um canal.</summary>
        public static string VolumeKeyOf(SoundChannel channel) => "audio." + ChannelName(channel) + ".volume";

        /// <summary>Lê as prefs, prende a faixa e avisa. Valor que não é 0 ou 1 numa opção volta ao padrão, com um aviso.</summary>
        public void Load(IGameOptionsPrefs prefs)
        {
            _prefs = prefs ?? throw new ArgumentNullException(nameof(prefs));
            for (int i = 0; i < _options.Length; i++)
                _options[i] = ReadFlag(OptionKeys[i], OptionDefaults[i]);
            for (int i = 0; i < ChannelCount; i++)
            {
                var channel = (SoundChannel)i;
                _channelOn[i] = ReadFlag(OnKeyOf(channel), true);
                _channelVolume[i] = Clamp(prefs.Get(VolumeKeyOf(channel), MaxVolume));
            }
            Changed?.Invoke();
        }

        public bool Get(GameOption option) => _options[(int)option];

        /// <summary>Inverte uma opção e diz o novo estado.</summary>
        public bool Toggle(GameOption option)
        {
            Set(option, !Get(option));
            return Get(option);
        }

        public void Set(GameOption option, bool on)
        {
            if (SetOption(option, on)) Changed?.Invoke();
        }

        public bool IsOn(SoundChannel channel) => _channelOn[(int)channel];

        public void SetOn(SoundChannel channel, bool on)
        {
            if (SetChannelOn(channel, on)) Changed?.Invoke();
        }

        /// <summary>0 a <see cref="MaxVolume"/>.</summary>
        public int Volume(SoundChannel channel) => _channelVolume[(int)channel];

        /// <summary>Prende o volume em 0 a <see cref="MaxVolume"/>.</summary>
        public void SetVolume(SoundChannel channel, int volume)
        {
            if (SetChannelVolume(channel, volume)) Changed?.Invoke();
        }

        /// <summary>Efeitos, tremor, miss e HP ligados; os demais desligados. Não toca no áudio.</summary>
        public void ResetGame()
        {
            bool changed = false;
            for (int i = 0; i < _options.Length; i++)
            {
                if ((GameOption)i == GameOption.MuteUnfocused) continue;
                changed |= SetOption((GameOption)i, OptionDefaults[i]);
            }
            if (changed) Changed?.Invoke();
        }

        /// <summary>Canais ligados, volume 127 e <see cref="GameOption.MuteUnfocused"/> desligado. Não toca nas opções de jogo.</summary>
        public void ResetAudio()
        {
            bool changed = SetOption(GameOption.MuteUnfocused, OptionDefaults[(int)GameOption.MuteUnfocused]);
            for (int i = 0; i < ChannelCount; i++)
            {
                changed |= SetChannelOn((SoundChannel)i, true);
                changed |= SetChannelVolume((SoundChannel)i, MaxVolume);
            }
            if (changed) Changed?.Invoke();
        }

        bool ReadFlag(string key, bool fallback)
        {
            int value = _prefs.Get(key, fallback ? 1 : 0);
            if (value == 0 || value == 1) return value == 1;
            Debug.LogWarning("[World] stored option '" + key + "' is unreadable: using its default");
            return fallback;
        }

        bool SetOption(GameOption option, bool on)
        {
            if (_options[(int)option] == on) return false;
            _options[(int)option] = on;
            _prefs?.Set(OptionKeys[(int)option], on ? 1 : 0);
            return true;
        }

        bool SetChannelOn(SoundChannel channel, bool on)
        {
            if (_channelOn[(int)channel] == on) return false;
            _channelOn[(int)channel] = on;
            _prefs?.Set(OnKeyOf(channel), on ? 1 : 0);
            return true;
        }

        bool SetChannelVolume(SoundChannel channel, int volume)
        {
            volume = Clamp(volume);
            if (_channelVolume[(int)channel] == volume) return false;
            _channelVolume[(int)channel] = volume;
            _prefs?.Set(VolumeKeyOf(channel), volume);
            return true;
        }

        static int Clamp(int volume) => Math.Max(0, Math.Min(MaxVolume, volume));

        static string ChannelName(SoundChannel channel)
        {
            switch (channel)
            {
                case SoundChannel.General: return "general";
                case SoundChannel.Music: return "music";
                case SoundChannel.Ambient: return "ambient";
                case SoundChannel.Effects: return "effects";
                case SoundChannel.Units: return "units";
                default: return "interface";
            }
        }
    }
}
