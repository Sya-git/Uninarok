using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Uninarok.Audio;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-8 a FR-10, FR-12, FR-13; plano §4.3, D10. As opções de jogo e de áudio, lembradas neste computador.
    // Chave nova ausente: lê a antiga do chat (SPEC-0022), para o jogador não perder o que já escolheu.
    [NoAutoStaticsCleanup] // tabela só de leitura, nada a repor ao entrar no Play Mode
    public sealed class PlayerPrefsGameOptionsPrefs : IGameOptionsPrefs
    {
        public const string Prefix = "Uninarok.Options.";
        const string LegacyPrefix = "Uninarok.chat.";

        // Nome novo -> nome antigo em Uninarok.chat.*. bgm/bgmVolume viram o canal Música; sound/sfxVolume, o canal Efeitos.
        static readonly Dictionary<string, string> Legacy = new Dictionary<string, string>
        {
            { GameOptions.KeyOf(GameOption.NoCtrl), "noctrl" },
            { GameOptions.KeyOf(GameOption.Effects), "effect" },
            { GameOptions.KeyOf(GameOption.Miss), "miss" },
            { GameOptions.OnKeyOf(SoundChannel.Music), "bgm" },
            { GameOptions.OnKeyOf(SoundChannel.Effects), "sound" },
            { GameOptions.VolumeKeyOf(SoundChannel.Music), "bgmVolume" },
            { GameOptions.VolumeKeyOf(SoundChannel.Effects), "sfxVolume" },
        };

        public int Get(string name, int fallback)
        {
            string key = Prefix + name;
            if (PlayerPrefs.HasKey(key))
            {
                // Uma chave guardada com outro tipo não devolve o inteiro: volta ao padrão.
                int value = PlayerPrefs.GetInt(key, int.MinValue);
                if (value != int.MinValue) return value;
                Debug.LogWarning("[World] stored option '" + key + "' is unreadable: using its default");
                return fallback;
            }

            if (Legacy.TryGetValue(name, out string old) && PlayerPrefs.HasKey(LegacyPrefix + old))
                return PlayerPrefs.GetInt(LegacyPrefix + old, fallback);
            return fallback;
        }

        public void Set(string name, int value)
        {
            PlayerPrefs.SetInt(Prefix + name, value);
            PlayerPrefs.Save();
        }
    }
}
