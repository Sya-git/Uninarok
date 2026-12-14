using System;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.SkillData;

namespace Uninarok.World.Chat
{
    /// <summary>
    /// O chat do personagem próprio (<c>WorldSession.Chat</c>; SPEC-0022 FR-8, FR-9, FR-13, FR-16; plano §4.2): roteia o que
    /// se digita e transforma os pacotes de fala e de aviso em linhas do <see cref="ChatLog"/>. Sem cena. Thread principal.
    /// </summary>
    public sealed class OwnChat
    {
        // H1: o servidor descarta em silêncio o texto com 13 espaços seguidos.
        static readonly string TooManySpaces = new string(' ', 13), MostSpaces = new string(' ', 12);

        // clif_msgtable_skill: a mensagem de tabela com nome de skill sai em lilás no cliente original.
        const uint SkillMessageColor = 0xCDCDFF;

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly NetworkFlow _flow;
        Func<int, string> _message;
        Func<uint, bool, string> _itemName;

        readonly PacketHandler<UNIT_MESSAGE> _onUnitMessage;
        readonly PacketHandler<OWN_MESSAGE> _onOwnMessage;
        readonly PacketHandler<COLOR_MESSAGE> _onColorMessage;
        readonly PacketHandler<SERVICE_MESSAGE> _onServiceMessage;
        readonly PacketHandler<TABLE_MESSAGE> _onTableMessage;
        readonly PacketHandler<TABLE_MESSAGE_VALUE> _onTableValue;
        readonly PacketHandler<TABLE_MESSAGE_SKILL> _onTableSkill;
        readonly PacketHandler<TABLE_MESSAGE_TEXT> _onTableText;
        readonly PacketHandler<TABLE_MESSAGE_TEXT_COLOR> _onTableTextColor;
        readonly PacketHandler<TABLE_MESSAGE_COLOR> _onTableColor;

        internal OwnChat(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));

            _onUnitMessage = OnUnitMessage;
            _onOwnMessage = OnOwnMessage;
            _onColorMessage = OnColorMessage;
            _onServiceMessage = OnServiceMessage;
            _onTableMessage = OnTableMessage;
            _onTableValue = OnTableValue;
            _onTableSkill = OnTableSkill;
            _onTableText = OnTableText;
            _onTableTextColor = OnTableTextColor;
            _onTableColor = OnTableColor;
        }

        public ChatLog Log { get; } = new ChatLog();

        public ChatCommands Commands { get; } = new ChatCommands();

        /// <summary>Unidade e texto: a fala que abre um balão (FR-9).</summary>
        public event Action<uint, string> Spoke;

        /// <summary>
        /// Os textos dos dados do cliente: a mensagem por id (null quando não existe) e o nome do item por id e identificação.
        /// </summary>
        public void UseTexts(Func<int, string> message, Func<uint, bool, string> itemName)
        {
            _message = message;
            _itemName = itemName;
        }

        /// <summary>
        /// Uma linha digitada: <c>@</c> e <c>#</c> vão ao servidor, <c>/</c> é comando do cliente e o resto é fala, ou
        /// sussurro quando há destinatário (FR-8, FR-16).
        /// </summary>
        public void Submit(string line, string whisperTo)
        {
            if (string.IsNullOrEmpty(line)) return;
            while (line.Contains(TooManySpaces)) line = line.Replace(TooManySpaces, MostSpaces);

            if (line[0] == '/') RunCommand(line);
            else if (line[0] == '@' || line[0] == '#' || string.IsNullOrEmpty(whisperTo)) _session.Own.Command(line);
            else if (_session.InGame) _client.Send(new WHISPER_SEND(whisperTo, line));
        }

        void RunCommand(string line)
        {
            int space = line.IndexOf(' ');
            string name = space < 0 ? line : line.Substring(0, space);
            string arguments = space < 0 ? string.Empty : line.Substring(space + 1).Trim();
            if (Commands.TryRun(name, arguments, out var reply) && !string.IsNullOrEmpty(reply))
                Add(ChatKind.Notice, ChatCategory.None, reply);
        }

        internal void Register(Subscriptions subscriptions)
        {
            subscriptions.Add(_onUnitMessage);
            subscriptions.Add(_onOwnMessage);
            subscriptions.Add(_onColorMessage);
            subscriptions.Add(_onServiceMessage);
            subscriptions.Add(_onTableMessage);
            subscriptions.Add(_onTableValue);
            subscriptions.Add(_onTableSkill);
            subscriptions.Add(_onTableText);
            subscriptions.Add(_onTableTextColor);
            subscriptions.Add(_onTableColor);
        }

        /// <summary>Outro personagem ou login: o histórico some. A troca de mapa não passa por aqui (FR-1).</summary>
        internal void Reset() => Log.ClearLines();

        // ---- fala (FR-9, FR-13) ----

        void OnUnitMessage(in UNIT_MESSAGE p)
        {
            Add(ChatKind.Talk, ChatCategory.Talk, p.Text);
            Spoke?.Invoke(p.UnitId, p.Text);
        }

        // 0x008E é tanto a própria fala de volta quanto a resposta de um comando ou um aviso: só o prefixo as separa.
        void OnOwnMessage(in OWN_MESSAGE p)
        {
            if (p.Text.Length == 0) return;
            if (IsOwnSpeech(p.Text))
            {
                Add(ChatKind.OwnTalk, ChatCategory.Talk, p.Text);
                Spoke?.Invoke(_flow.Context.AccountId, p.Text);
            }
            else Add(ChatKind.Notice, ChatCategory.Notice, p.Text, markup: true);
        }

        bool IsOwnSpeech(string text)
        {
            foreach (var c in _flow.Context.Characters)
                if (c.CharId == _flow.Context.CharacterId)
                    return text.StartsWith(c.Name.ToString() + " : ", StringComparison.Ordinal);
            return false;
        }

        // Sem marcação: os canais chegam por aqui com texto de jogador.
        void OnColorMessage(in COLOR_MESSAGE p)
        {
            Add(ChatKind.Notice, ChatCategory.Notice, p.Text, p.Color);
            if (p.UnitId != 0) Spoke?.Invoke(p.UnitId, p.Text);
        }

        void OnServiceMessage(in SERVICE_MESSAGE p) => Add(ChatKind.Notice, ChatCategory.Notice, p.Text, p.Color, true);

        // ---- mensagens de tabela (FR-13) ----

        void OnTableMessage(in TABLE_MESSAGE p) => AddTable(TableText(p.MessageId));

        void OnTableValue(in TABLE_MESSAGE_VALUE p) => AddTable(ClientText.Format(TableText(p.MessageId), p.Value));

        void OnTableText(in TABLE_MESSAGE_TEXT p) => AddTable(ClientText.Format(TableText(p.MessageId), p.Text));

        void OnTableTextColor(in TABLE_MESSAGE_TEXT_COLOR p) => AddTable(ClientText.Format(TableText(p.MessageId), p.Text), p.Color);

        void OnTableColor(in TABLE_MESSAGE_COLOR p) => AddTable(TableText(p.MessageId), p.Color);

        void OnTableSkill(in TABLE_MESSAGE_SKILL p)
        {
            string skill = _session.Skills.Database?.DisplayName(p.SkillId, SkillLanguage.PtBr);
            string text = TableText(p.MessageId);
            AddTable(string.IsNullOrEmpty(skill) ? text : $"[{skill}] {text}", SkillMessageColor);
        }

        string TableText(int id) => ChatMessageIds.Text(_message, id);

        void AddTable(string text, uint? color = null) => Add(ChatKind.Notice, ChatCategory.Notice, text, color, true);

        void Add(ChatKind kind, ChatCategory category, string text, uint? color = null, bool markup = false) =>
            Log.Add(new ChatLine { Kind = kind, Category = category, Text = text, Color = color, Markup = markup });
    }
}
