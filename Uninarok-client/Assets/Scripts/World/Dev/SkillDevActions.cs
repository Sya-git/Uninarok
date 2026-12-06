using System;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// stub de T6.1, substituído em T6.2. O que os botões da janela dev fazem, sem uGUI (SPEC-0015 FR-3, D19): aprender envia
    /// <c>@skpoint 1</c> e depois <c>UPGRADE_SKILL</c>, só com <see cref="SkillDevRow.CanLearn"/>; usar chama
    /// <see cref="OwnSkillUse.Choose"/>.
    /// </summary>
    internal sealed class SkillDevActions
    {
        /// <param name="command">Envia um comando de GM (<c>OwnCharacter.Command</c>); devolve a linha enviada ou nulo.</param>
        /// <param name="upgrade">Envia <c>UPGRADE_SKILL(id)</c>; falso se nada foi enviado.</param>
        internal SkillDevActions(OwnSkillUse use, Func<string, string> command, Func<ushort, bool> upgrade) =>
            throw new NotImplementedException("stub de T6.1, substituído em T6.2");

        /// <summary>Sem <see cref="SkillDevRow.CanLearn"/> não envia nada e devolve falso.</summary>
        internal bool Learn(in SkillDevRow row) =>
            throw new NotImplementedException("stub de T6.1, substituído em T6.2");

        /// <summary>Nível 0: o aprendido. O resultado vai para a linha.</summary>
        internal SkillUseResult Use(in SkillDevRow row, int level) =>
            throw new NotImplementedException("stub de T6.1, substituído em T6.2");
    }
}
