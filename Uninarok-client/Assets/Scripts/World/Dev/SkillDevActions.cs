using System;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// O que os botões da janela dev fazem, sem uGUI (SPEC-0015 FR-3, D19): aprender envia <c>@skpoint 1</c> e depois
    /// chama <see cref="OwnSkillUse.Learn"/>, só com <see cref="SkillDevRow.CanLearn"/>; usar chama
    /// <see cref="OwnSkillUse.Choose"/>.
    /// </summary>
    internal sealed class SkillDevActions
    {
        readonly OwnSkillUse _use;
        readonly Func<string, string> _command;

        /// <param name="command">Envia um comando de GM (<c>OwnCharacter.Command</c>); devolve a linha enviada ou nulo.</param>
        internal SkillDevActions(OwnSkillUse use, Func<string, string> command)
        {
            _use = use ?? throw new ArgumentNullException(nameof(use));
            _command = command ?? throw new ArgumentNullException(nameof(command));
        }

        /// <summary>Sem <see cref="SkillDevRow.CanLearn"/> não envia nada e devolve falso.</summary>
        internal bool Learn(in SkillDevRow row)
        {
            if (!row.CanLearn) return false;
            if (_command("@skpoint 1") == null) return false; // sem personagem em jogo: nada foi enviado
            return _use.Learn(row.SkillId);
        }

        /// <summary>Nível 0: o aprendido. O resultado vai para a linha.</summary>
        internal SkillUseResult Use(in SkillDevRow row, int level) => _use.Choose(row.SkillId, level <= 0 ? row.Learned : level);
    }
}
