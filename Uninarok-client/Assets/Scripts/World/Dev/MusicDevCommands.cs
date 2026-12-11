using System;
using Uninarok.Audio;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// <c>/music &lt;nome ou número&gt;</c> e <c>/music stop</c> (SPEC-0016 FR-9, plano 4.6). Só dev (guarda no assembly).
    /// </summary>
    internal sealed class MusicDevCommands
    {
        readonly IMusicPlayer _music;
        readonly MusicTable _table;   // nula quando a música está desligada

        internal MusicDevCommands(IMusicPlayer music, MusicTable table)
        {
            _music = music ?? throw new ArgumentNullException(nameof(music));
            _table = table;
        }

        /// <summary>Adiciona <c>/music</c> à linha de comando de um mundo.</summary>
        internal static void Register(DevCommandLine line)
        {
            var commands = new MusicDevCommands(SoundSystem.Music, SoundSystem.MusicTable);
            line.AddWithArguments("/music", commands.Run);
        }

        /// <summary>Executa <c>/music</c>; devolve a mensagem a mostrar.</summary>
        internal string Run(string args)
        {
            var arg = (args ?? string.Empty).Trim();
            if (arg.Length == 0) return "usage: /music <name|number> | /music stop";
            if (_table == null) return "music is off (no sound settings)";
            if (string.Equals(arg, "stop", StringComparison.OrdinalIgnoreCase))
            {
                _music.Stop();
                return "music stopped";
            }

            // O arquivo vem da tabela: CurrentTrack só muda depois do fade e da carga.
            if (!_table.TryResolve(arg, out int track) || !_music.PlayTrack(arg)) return "unknown track: " + arg;
            return "playing " + _table.Tracks[track].File;
        }
    }
}
