namespace Uninarok.World.Chat
{
    /// <summary>
    /// Os comandos de barra do jogo, em todas as builds (SPEC-0022, plano §4.4). A resposta do servidor chega por pacote e
    /// o <see cref="OwnChat"/> a mostra; aqui só volta o que se responde sem perguntar ao servidor.
    /// </summary>
    internal static class GameCommands
    {
        public static void Register(OwnChat chat)
        {
            var commands = chat.Commands;

            // FR-12: ignorados.
            commands.Add("/ex", "bloqueia os sussurros de <nome>; sem nome, lista os bloqueados", name =>
            {
                if (name.Length == 0) chat.RequestIgnoreList();
                else chat.IgnoreWhisper(name, true);
                return null;
            });
            commands.Add("/in", "libera os sussurros de <nome>", name =>
            {
                if (name.Length == 0) return "Uso: /in <nome>";
                chat.IgnoreWhisper(name, false);
                return null;
            });
            commands.Add("/exall", "bloqueia os sussurros de todos", _ =>
            {
                chat.IgnoreAllWhispers(true);
                return null;
            });
            commands.Add("/inall", "libera os sussurros de todos", _ =>
            {
                chat.IgnoreAllWhispers(false);
                return null;
            });

            // FR-18: informação.
            commands.Add("/where", "mostra o mapa e a célula", _ => chat.WhereAmI());
            commands.Add("/who", "mostra quantos jogadores estão online (também /w)", _ =>
            {
                chat.RequestUserCount();
                return null;
            }, "/w");
            commands.Add("/help", "lista os comandos (também /h)", _ =>
            {
                chat.ShowHelp();
                return null;
            }, "/h");
        }
    }
}
