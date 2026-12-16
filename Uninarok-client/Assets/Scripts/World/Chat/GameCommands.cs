using System.Globalization;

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

            // SPEC-0031 FR-13: grupo. O argumento inteiro é o nome, e a resposta vem do servidor.
            commands.Add("/organize", "cria um grupo chamado <nome>", name =>
            {
                if (name.Length == 0) return "Uso: /organize <nome>";
                chat.Party.Create(name, pickupShared: false, shareShared: false);
                return null;
            });
            commands.Add("/invite", "convida <nome> para o grupo", name =>
            {
                if (name.Length == 0) return "Uso: /invite <nome>";
                chat.Party.Invite(name);
                return null;
            });
            commands.Add("/leave", "sai do grupo", _ =>
            {
                chat.Party.Leave(); // sem confirmação, ao contrário do botão da janela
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

            // FR-19: liga e desliga e volumes; quem aplica ouve ChatOptions.Changed.
            Toggle(chat, "/noctrl", "liga e desliga o ataque contínuo no clique simples (também /nc)", ChatOption.NoCtrl,
                "Ataque contínuo ligado", "Ataque contínuo desligado", "/nc");
            Toggle(chat, "/bgm", "liga e desliga a música", ChatOption.Bgm, "Música ligada", "Música desligada");
            Toggle(chat, "/sound", "liga e desliga os sons", ChatOption.Sound, "Sons ligados", "Sons desligados");
            Toggle(chat, "/effect", "liga e desliga os efeitos de skill", ChatOption.Effect,
                "Efeitos de skill ligados", "Efeitos de skill desligados");
            Toggle(chat, "/miss", "liga e desliga o texto de erro", ChatOption.Miss,
                "Texto de erro ligado", "Texto de erro desligado");
            Toggle(chat, "/skillfail", "liga e desliga as mensagens de falha de skill", ChatOption.SkillFail,
                "Mensagens de falha de skill ligadas", "Mensagens de falha de skill desligadas");
            Toggle(chat, "/nm", "liga e desliga as falas públicas no chat", ChatOption.PublicTalk,
                "Falas públicas no chat ligadas", "Falas públicas no chat desligadas");
            Volume(chat, "/bv", "volume da música, de 0 a 127", ChatOption.BgmVolume, "Volume da música");
            Volume(chat, "/v", "volume dos sons, de 0 a 127", ChatOption.SfxVolume, "Volume dos sons");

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

            // FR-30.
            commands.Add("/savechat", "salva a aba atual em um arquivo de texto", _ =>
            {
                chat.SaveCurrentTab();
                return null;
            });
        }

        // FR-21: um por emote do cliente, com os apelidos que ele declara. A recusa volta como falha da skill 1 (H4).
        public static void Emote(OwnChat chat, int type, string command, string[] aliases) =>
            chat.Commands.Add(command, "faz o emote", _ =>
            {
                chat.RequestEmote(type);
                return null;
            }, aliases);

        static void Toggle(OwnChat chat, string name, string help, ChatOption option, string on, string off,
            params string[] aliases) =>
            chat.Commands.Add(name, help, _ => chat.Options.Toggle(option) ? on : off, aliases);

        static void Volume(OwnChat chat, string name, string help, ChatOption option, string label) =>
            chat.Commands.Add(name, help, argument =>
            {
                // NumberStyles.None: só dígitos, sem sinal.
                if (!int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out int volume)
                    || volume > ChatOptions.MaxVolume)
                    return $"Uso: {name} <0-{ChatOptions.MaxVolume}>";
                chat.Options.Set(option, volume);
                return $"{label}: {volume}";
            });
    }
}
