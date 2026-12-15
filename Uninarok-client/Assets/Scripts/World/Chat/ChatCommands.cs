using System;
using System.Collections.Generic;

namespace Uninarok.World.Chat
{
    /// <summary>
    /// A tabela dos comandos de barra do chat (SPEC-0022 FR-18, plano §4.4). Os nomes incluem a barra e não diferenciam
    /// maiúsculas de minúsculas. Registrar de novo um nome ou apelido troca o que ele executa.
    /// </summary>
    public sealed class ChatCommands
    {
        readonly Dictionary<string, Func<string, string>> _byName = new Dictionary<string, Func<string, string>>(StringComparer.OrdinalIgnoreCase);
        readonly List<(string Name, string Help)> _all = new List<(string Name, string Help)>();

        /// <summary>Os comandos na ordem do registro, sem os apelidos (a lista do <c>/help</c>).</summary>
        public IEnumerable<(string Name, string Help)> All => _all;

        /// <summary><paramref name="run"/> recebe o que vem depois do nome e devolve a resposta a mostrar, ou null.</summary>
        public void Add(string name, string help, Func<string, string> run, params string[] aliases)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (run == null) throw new ArgumentNullException(nameof(run));

            _byName[name] = run;
            foreach (var alias in aliases) _byName[alias] = run;

            int index = _all.FindIndex(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
            if (index < 0) _all.Add((name, help));
            else _all[index] = (name, help);
        }

        /// <summary>false quando o comando não existe; <paramref name="reply"/> fica null nesse caso.</summary>
        public bool TryRun(string name, string arguments, out string reply)
        {
            reply = null;
            if (!_byName.TryGetValue(name, out var run)) return false;
            reply = run(arguments);
            return true;
        }
    }
}
