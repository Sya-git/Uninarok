using System;
using Uninarok.Audio;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Leva o áudio de <see cref="GameOptions"/> ao <see cref="SoundSystem"/>, um <see cref="SoundChannel"/> por vez
    /// (SPEC-0024 plano §4.3 e §4.4). Aplicador provisório: o <c>GameOptionsBinder</c> (task própria) assume o carregamento das
    /// preferências, o <c>MuteUnfocused</c> e o cursor. Thread principal.
    /// </summary>
    internal static class GameOptionsAudio
    {
        /// <summary>Aplica os seis canais do <paramref name="options"/>.</summary>
        public static void Apply(GameOptions options)
        {
            foreach (SoundChannel channel in Enum.GetValues(typeof(SoundChannel)))
                SoundSystem.SetChannel(channel, options.IsOn(channel), options.Volume(channel) / (float)GameOptions.MaxVolume);
        }
    }
}
