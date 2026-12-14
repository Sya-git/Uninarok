namespace Uninarok.World.Chat
{
    /// <summary>
    /// Os comandos de barra do jogo, em todas as builds (SPEC-0022, plano §4.4). A resposta do servidor chega por pacote e
    /// o <see cref="OwnChat"/> a mostra; aqui só volta o que se responde sem perguntar ao servidor.
    /// </summary>
    internal static class GameCommands
    {
        public static void Register(OwnChat chat, OwnCharacter own)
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

            // FR-17: ações do personagem próprio. Sem poder agir nada é enviado, e não há resposta.
            commands.Add("/sit", "senta; de novo, levanta", _ =>
            {
                own.ToggleSit();
                return null;
            });
            commands.Add("/doridori", "vira a cabeça de um lado para o outro", _ =>
            {
                own.Doridori();
                return null;
            });
            commands.Add("/bangbang", "gira o corpo no sentido horário", _ =>
            {
                own.Bangbang();
                return null;
            });
            commands.Add("/bingbing", "gira o corpo no sentido anti-horário", _ =>
            {
                own.Bingbing();
                return null;
            });

            // FR-32: modo do campo de mensagem.
            commands.Add("/bm", "alterna entre o Enter e o campo sempre focado (também /battlemode)",
                _ => chat.ToggleAlwaysFocus(), "/battlemode");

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
