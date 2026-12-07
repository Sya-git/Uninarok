using System;
using System.Text;
using Uninarok.SkillData;
using Uninarok.World.View;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// <c>/skill &lt;id ou nome&gt; [nível]</c> (SPEC-0015 FR-3, PLAN-0015 4.10): resolve a skill entre as próprias e chama
    /// <see cref="OwnSkillUse.Choose"/>. Dev apenas (guarda do assembly).
    /// </summary>
    internal sealed class SkillDevCommands
    {
        const string Usage = "usage: /skill <id or name> [level]";

        readonly SkillDatabase _db;
        readonly OwnSkills _skills;
        readonly OwnSkillUse _use;

        internal SkillDevCommands(SkillDatabase db, OwnSkills skills, OwnSkillUse use)
        {
            _db = db;
            _skills = skills ?? throw new ArgumentNullException(nameof(skills));
            _use = use ?? throw new ArgumentNullException(nameof(use));
        }

        /// <summary>Acrescenta <c>/skill</c> à linha de comando de um mundo. A sessão é lida a cada uso (muda a cada mapa).</summary>
        internal static void Register(DevCommandLine line, WorldBootstrap world) =>
            line.AddWithArguments("/skill", args =>
            {
                var session = world.Session;
                if (session == null || world.SkillDb == null) return "no skills";
                return new SkillDevCommands(world.SkillDb, session.Skills, session.SkillUse).Run(args);
            });

        /// <summary>Separa <c>chave [nível]</c>; nível ausente = 0 (o aprendido). Falha com a mensagem de uso ou do número.</summary>
        internal static bool TryParse(string args, out string key, out int level, out string error)
        {
            key = null;
            level = 0;
            error = null;
            var parts = (args ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || parts.Length > 2)
            {
                error = Usage;
                return false;
            }
            key = parts[0];
            if (parts.Length == 2 && (!int.TryParse(parts[1], out level) || level < 0))
            {
                error = "the level must be a number, 0 or more: " + parts[1];
                return false;
            }
            return true;
        }

        /// <summary>Resolve entre as skills próprias: id, <c>IdName</c> com ou sem prefixo, ou nome sem espaços, sem diferenciar maiúsculas.</summary>
        internal bool TryResolve(string key, out int skillId, out string error)
        {
            skillId = 0;
            error = null;
            int found = 0;
            StringBuilder names = null;
            bool numeric = int.TryParse(key, out int number);
            for (int i = 0; i < _skills.Count; i++)
            {
                ref readonly var s = ref _skills[i];
                if (!Matches(s.Id, key, numeric, number)) continue;
                if (found++ == 0) skillId = s.Id;
                else (names ??= new StringBuilder(NameOf(skillId))).Append(", ").Append(NameOf(s.Id));
            }
            if (found == 1) return true;
            skillId = 0;
            error = found == 0 ? "unknown skill: " + key : "ambiguous skill '" + key + "': " + names;
            return false;
        }

        bool Matches(int id, string key, bool numeric, int number)
        {
            if (numeric) return id == number;
            if (_db == null || !_db.TryGetSkill(id, out var record)) return false;
            string idName = record.IdName ?? string.Empty;
            if (string.Equals(idName, key, StringComparison.OrdinalIgnoreCase)) return true;
            int underscore = idName.IndexOf('_');
            if (underscore >= 0 && string.Equals(idName.Substring(underscore + 1), key, StringComparison.OrdinalIgnoreCase)) return true;
            string name = _db.DisplayName(id);
            return name != null && string.Equals(name.Replace(" ", string.Empty), key, StringComparison.OrdinalIgnoreCase);
        }

        string NameOf(int id) => _db != null && _db.TryGetSkill(id, out var r) && !string.IsNullOrEmpty(r.IdName) ? r.IdName : id.ToString();

        /// <summary>Roda os argumentos de <c>/skill</c>; devolve a mensagem a mostrar.</summary>
        internal string Run(string args)
        {
            if (!TryParse(args, out string key, out int level, out string error)) return error;
            if (!TryResolve(key, out int id, out error)) return error;
            var result = _use.Choose(id, level);
            _skills.TryGet(id, out var own);
            switch (result)
            {
                case SkillUseResult.Armed: return $"armed {NameOf(id)} level {_use.ArmedLevel}; click the target";
                case SkillUseResult.Sent: return $"sent {NameOf(id)} level {_use.ArmedLevel}";
                case SkillUseResult.LevelTooHigh: return $"level {level} above learned {own.Level}";
                default: return $"{NameOf(id)} refused: {result}";
            }
        }
    }
}
