using System;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// stub de T6.1, substituído em T6.2. <c>/skill &lt;id ou nome&gt; [nível]</c> (SPEC-0015 FR-3, PLAN-0015 4.10): resolve a skill
    /// entre as próprias e chama <see cref="OwnSkillUse.Choose"/>. Dev apenas (guarda do assembly).
    /// </summary>
    internal sealed class SkillDevCommands
    {
        internal SkillDevCommands(Uninarok.SkillData.SkillDatabase db, OwnSkills skills, OwnSkillUse use) =>
            throw new NotImplementedException("stub de T6.1, substituído em T6.2");

        /// <summary>Separa <c>chave [nível]</c>; nível ausente = 0 (o aprendido). Falha com a mensagem de uso ou do número.</summary>
        internal static bool TryParse(string args, out string key, out int level, out string error) =>
            throw new NotImplementedException("stub de T6.1, substituído em T6.2");

        /// <summary>Resolve entre as skills próprias: id, <c>IdName</c> com ou sem prefixo, ou nome sem espaços, sem diferenciar maiúsculas.</summary>
        internal bool TryResolve(string key, out int skillId, out string error) =>
            throw new NotImplementedException("stub de T6.1, substituído em T6.2");

        /// <summary>Roda os argumentos de <c>/skill</c>; devolve a mensagem a mostrar.</summary>
        internal string Run(string args) =>
            throw new NotImplementedException("stub de T6.1, substituído em T6.2");
    }
}
