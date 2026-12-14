using System;

namespace Uninarok.World.Chat
{
    /// <summary>
    /// Comandos de fora do chat, tentados quando o nome não está em <see cref="ChatCommands"/> (SPEC-0022, plano §4.4, D5).
    /// Só ferramentas de dev implementam: no release não há nenhuma.
    /// </summary>
    public interface IChatCommandSource
    {
        /// <summary>false quando a linha não é um comando desta fonte; <paramref name="reply"/> null não mostra nada.</summary>
        bool TryRun(string line, out string reply);

        /// <summary>Respostas que chegam depois da execução.</summary>
        event Action<string> Replied;
    }
}
