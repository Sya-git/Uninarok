using System.Globalization;
using Uninarok.Audio;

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

            // SPEC-0024 FR-14, plano §4.7: as opções de jogo e de áudio são do GameOptions da sessão, em toda build; quem
            // aplica ouve GameOptions.Changed. /skillfail e /nm seguem em ChatOptions.
            Toggle(chat, "/effect", "liga e desliga os efeitos de skill", GameOption.Effects,
                "Efeitos de skill ligados", "Efeitos de skill desligados");
            Toggle(chat, "/quake", "liga e desliga o tremor de tela", GameOption.Shake,
                "Tremor de tela ligado", "Tremor de tela desligado");
            Toggle(chat, "/miss", "liga e desliga o texto de erro", GameOption.Miss,
                "Texto de erro ligado", "Texto de erro desligado");
            Toggle(chat, "/monsterhp", "liga e desliga a barra de HP dos monstros", GameOption.MonsterHp,
                "Barra de HP dos monstros ligada", "Barra de HP dos monstros desligada");
            Toggle(chat, "/noctrl", "liga e desliga o ataque contínuo no clique simples (também /nc)", GameOption.NoCtrl,
                "Ataque contínuo ligado", "Ataque contínuo desligado", "/nc");
            Toggle(chat, "/noshift", "liga e desliga curar monstros sem Shift (também /ns)", GameOption.NoShift,
                "Curar monstros sem Shift ligado", "Curar monstros sem Shift desligado", "/ns");
            ToggleChannel(chat, "/bgm", "liga e desliga a música", SoundChannel.Music, "Música ligada", "Música desligada");
            ToggleChannel(chat, "/sound", "liga e desliga os sons de efeitos", SoundChannel.Effects, "Sons ligados", "Sons desligados");
            ToggleChat(chat, "/skillfail", "liga e desliga as mensagens de falha de skill", ChatOption.SkillFail,
                "Mensagens de falha de skill ligadas", "Mensagens de falha de skill desligadas");
            ToggleChat(chat, "/nm", "liga e desliga as falas públicas no chat", ChatOption.PublicTalk,
                "Falas públicas no chat ligadas", "Falas públicas no chat desligadas");
            Volume(chat, "/bv", "volume da música, de 0 a 127", SoundChannel.Music, "Volume da música");
            Volume(chat, "/v", "volume dos sons de efeitos, de 0 a 127", SoundChannel.Effects, "Volume dos sons");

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

        // O GameOptions é lido na hora do comando: a sessão troca a instância em UseOptions.
        static void Toggle(OwnChat chat, string name, string help, GameOption option, string on, string off,
            params string[] aliases) =>
            chat.Commands.Add(name, help, _ => chat.GameOptions.Toggle(option) ? on : off, aliases);

        static void ToggleChannel(OwnChat chat, string name, string help, SoundChannel channel, string on, string off) =>
            chat.Commands.Add(name, help, _ =>
            {
                var options = chat.GameOptions;
                bool now = !options.IsOn(channel);
                options.SetOn(channel, now);
                return now ? on : off;
            });

        static void ToggleChat(OwnChat chat, string name, string help, ChatOption option, string on, string off) =>
            chat.Commands.Add(name, help, _ => chat.Options.Toggle(option) ? on : off);

        static void Volume(OwnChat chat, string name, string help, SoundChannel channel, string label) =>
            chat.Commands.Add(name, help, argument =>
            {
                // NumberStyles.None: só dígitos, sem sinal.
                if (!int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out int volume)
                    || volume > GameOptions.MaxVolume)
                    return $"Uso: {name} <0-{GameOptions.MaxVolume}>";
                chat.GameOptions.SetVolume(channel, volume);
                return $"{label}: {volume}";
            });
    }
}
