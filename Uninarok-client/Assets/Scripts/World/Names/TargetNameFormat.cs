using Uninarok.ClientData;

namespace Uninarok.World
{
    /// <summary>
    /// O texto do nome de um alvo (SPEC-0021 FR-7, FR-8, FR-9; PLAN-0021 4.7). Puro: recebe o que já foi buscado no
    /// cache e nas tabelas do cliente. Cria uma string nova a cada chamada; quem exibe compõe só quando o dado muda e
    /// a guarda. Duas linhas vêm na mesma string, separadas por <c>\n</c>. Devolve nulo quando não há nada a mostrar.
    /// </summary>
    public static class TargetNameFormat
    {
        /// <summary>
        /// O texto de uma unidade. <paramref name="name"/> nulo: nome ainda desconhecido. <paramref name="title"/> é o
        /// texto do título do jogador, nulo ou vazio quando não há.
        /// </summary>
        public static string Unit(TargetKind kind, UnitName name, string title)
        {
            if (name == null || string.IsNullOrEmpty(name.Name))
                return null;

            switch (kind)
            {
                case TargetKind.Player:
                case TargetKind.Own:
                    return Player(name, title);
                case TargetKind.Npc:
                case TargetKind.Monster:
                    return NonPlayer(name);
                default:
                    return null;
            }
        }

        /// <summary>
        /// O texto de um item no chão. <paramref name="template"/> é a mensagem 183 do cliente e
        /// <paramref name="itemName"/> o nome que o <c>ItemDatabase</c> dá, identificado ou não.
        /// </summary>
        public static string Item(string template, string itemName, int amount) =>
            string.IsNullOrEmpty(template) || string.IsNullOrEmpty(itemName)
                ? null
                : ClientText.Format(template, itemName, amount);

        static string Player(UnitName name, string title)
        {
            var text = name.Name;
            if (!string.IsNullOrEmpty(title))
                text = $"[{title}] {text}";
            if (!string.IsNullOrEmpty(name.Party))
                text = $"{text} ({name.Party})";
            return string.IsNullOrEmpty(name.Guild) ? text : $"{text}\n{GuildLine(name)}";
        }

        // NPC e monstro: o trecho a partir do '#' é oculto. O servidor manda ou o nível/HP (no campo do grupo) ou a
        // guild do guardião, nunca os dois; se vierem, o nível/HP vale.
        static string NonPlayer(UnitName name)
        {
            var hash = name.Name.IndexOf('#');
            var text = hash < 0 ? name.Name : name.Name.Substring(0, hash);
            if (text.Length == 0)
                return null;

            if (!string.IsNullOrEmpty(name.Party))
                return $"{text}\n{name.Party}";
            return string.IsNullOrEmpty(name.Guild) ? text : $"{text}\n{GuildLine(name)}";
        }

        // Cargo do jogador ou castelo do guardião
        static string GuildLine(UnitName name) =>
            string.IsNullOrEmpty(name.Position) ? name.Guild : $"{name.Guild} [{name.Position}]";
    }
}
