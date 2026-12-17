using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Uninarok.ClientData;
using Uninarok.Map;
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
    /// se digita e transforma os pacotes de fala, de sussurro (FR-10) e de aviso, e os ganhos e falhas do
    /// personagem (FR-15), em linhas do <see cref="ChatLog"/>. Sem cena.
    /// Thread principal.
    /// </summary>
    public sealed class OwnChat
    {
        // H1: o servidor descarta em silêncio o texto com 13 espaços seguidos.
        static readonly string TooManySpaces = new string(' ', 13), MostSpaces = new string(' ', 12);

        // clif_msgtable_skill: a mensagem de tabela com nome de skill sai em lilás no cliente original.
        const uint SkillMessageColor = 0xCDCDFF;

        // O autotrade responde sem WHISPER_ACK: o destino velho sai da fila para não casar com o ack seguinte.
        const long AckTimeoutMs = 5000;
        const int MaxRecentTargets = 10;
        const int MaxSentLines = 50;

        // FR-29: BA_FROSTJOKER (Piada Congelante) e DC_SCREAM (Escândalo).
        const int FrostJokeSkill = 318, ScreamSkill = 326;

        // O mesmo código ^RRGGBB que a tela converte em cor (RoColorText); este assembly não conhece o da interface.
        static readonly Regex ColorCode = new Regex(@"\^[0-9A-Fa-f]{6}");

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly NetworkFlow _flow;
        Func<int, string> _message;
        Func<uint, bool, string> _itemName;
        IReadOnlyList<string> _frostJokeLines, _screamLines;
        IChatPrefs _prefs;
        Func<IReadOnlyList<IChatCommandSource>> _commandSources;
        Func<int> _currentTab;
        string _saveFolder;
        readonly Action<string> _onSourceReply;

        // Sussurros enviados à espera do ack, que não traz o nome: o servidor responde na ordem dos envios.
        readonly Queue<(string Name, string Text, long SentAtMs)> _awaitingAck = new Queue<(string, string, long)>();
        readonly List<string> _recentTargets = new List<string>(); // o mais novo primeiro
        readonly List<string> _sentLines = new List<string>();     // o mais antigo primeiro

        // Nomes de /ex e /in à espera do 0x00D1, que não traz o nome: o servidor responde a todos, na ordem dos envios.
        readonly Queue<string> _awaitingIgnoreAck = new Queue<string>();

        readonly PacketHandler<UNIT_MESSAGE> _onUnitMessage;
        readonly PacketHandler<OWN_MESSAGE> _onOwnMessage;
        readonly PacketHandler<COLOR_MESSAGE> _onColorMessage;
        readonly PacketHandler<SERVICE_MESSAGE> _onServiceMessage;
        readonly PacketHandler<BROADCAST> _onBroadcast;
        readonly PacketHandler<BROADCAST_COLOR> _onBroadcastColor;
        readonly PacketHandler<PARTY_MESSAGE> _onPartyMessage;
        readonly PacketHandler<WHISPER> _onWhisper;
        readonly PacketHandler<WHISPER_ACK> _onWhisperAck;
        readonly PacketHandler<WHISPER_IGNORE_ACK> _onIgnoreAck;
        readonly PacketHandler<WHISPER_IGNORE_ALL_ACK> _onIgnoreAllAck;
        readonly PacketHandler<WHISPER_IGNORE_LIST> _onIgnoreList;
        readonly PacketHandler<USER_COUNT> _onUserCount;
        readonly PacketHandler<EMOTION> _onEmotion;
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
            _onBroadcast = OnBroadcast;
            _onBroadcastColor = OnBroadcastColor;
            _onPartyMessage = OnPartyMessage;
            _onWhisper = OnWhisper;
            _onWhisperAck = OnWhisperAck;
            _onIgnoreAck = OnIgnoreAck;
            _onIgnoreAllAck = OnIgnoreAllAck;
            _onIgnoreList = OnIgnoreList;
            _onUserCount = OnUserCount;
            _onEmotion = OnEmotion;
            _onTableMessage = OnTableMessage;
            _onTableValue = OnTableValue;
            _onTableSkill = OnTableSkill;
            _onTableText = OnTableText;
            _onTableTextColor = OnTableTextColor;
            _onTableColor = OnTableColor;
            _onSourceReply = ShowReply;

            // Ganhos e falhas (FR-15): o chat vive o mesmo tempo que a sessão.
            session.ItemAdded += OnItemAdded;
            session.Status.ZenyChanged += OnZenyChanged;
            session.ExpGained += OnExpGained;
            session.Combat.PickupRefused += OnPickupRefused;
            session.SkillEvent += OnSkillEvent;

            Options.Changed += ApplyOptions;
            GameCommands.Register(this, session.Own);
        }

        public ChatLog Log { get; } = new ChatLog();

        public ChatCommands Commands { get; } = new ChatCommands();

        /// <summary>Os liga e desliga do chat: <c>/skillfail</c> e <c>/nm</c> (FR-19).</summary>
        public ChatOptions Options { get; } = new ChatOptions();

        /// <summary>As opções de jogo e de áudio da sessão (SPEC-0024 plano §4.7), que os comandos de barra escrevem.</summary>
        internal GameOptions GameOptions => _session.Options;

        /// <summary>Unidade e texto: a fala que abre um balão (FR-9).</summary>
        public event Action<uint, string> Spoke;

        /// <summary>
        /// Nome, linha e se foi recebido: um sussurro que chegou, um enviado que o servidor aceitou ou o aviso de um enviado
        /// que ele recusou (FR-10).
        /// </summary>
        public event Action<string, ChatLine, bool> Whispered;

        /// <summary>Unidade e tipo: o emote a mostrar sobre ela (FR-20).</summary>
        public event Action<uint, int> Emoted;

        /// <summary>Texto e cor 0xRRGGBB de um anúncio, para as letras grandes da tela (FR-14).</summary>
        public event Action<string, uint> Announced;

        /// <summary>
        /// Uma linha para a janela da sala (FR-26): a fala de um membro ou a própria, que não entram no <see cref="Log"/>
        /// (H2), e o aviso de entrada ou saída, que entra também.
        /// </summary>
        public event Action<ChatLine> RoomLine;

        /// <summary>Os últimos 10 destinatários de sussurro da sessão, do mais novo ao mais antigo (FR-10).</summary>
        public IReadOnlyList<string> RecentTargets => _recentTargets;

        /// <summary>As últimas 50 linhas enviadas da sessão, da mais antiga à mais nova: as setas do campo (FR-3).</summary>
        public IReadOnlyList<string> SentLines => _sentLines;

        /// <summary>
        /// Os textos dos dados do cliente: a mensagem por id (null quando não existe) e o nome do item por id e identificação.
        /// </summary>
        public void UseTexts(Func<int, string> message, Func<uint, bool, string> itemName)
        {
            _message = message;
            _itemName = itemName;
        }

        /// <summary>
        /// As falas sorteadas ao usar Piada Congelante e Escândalo (FR-29); lista null ou vazia não diz nada.
        /// </summary>
        public void UseJokeLines(IReadOnlyList<string> frost, IReadOnlyList<string> scream)
        {
            _frostJokeLines = frost;
            _screamLines = scream;
        }

        /// <summary>
        /// Os emotes feitos por comando (FR-21): o tipo do servidor, o comando e os apelidos. Entregar de novo não repete.
        /// </summary>
        public void UseEmotes(IReadOnlyList<(int Type, string Command, string[] Aliases)> emotes)
        {
            foreach (var (type, command, aliases) in emotes) GameCommands.Emote(this, type, command, aliases);
        }

        /// <summary>
        /// Onde o modo do campo de mensagem (FR-32) e as <see cref="Options"/> (FR-19) são lembrados; sem elas, <c>/bm</c>
        /// não faz nada e as opções não são guardadas.
        /// </summary>
        public void UsePrefs(IChatPrefs prefs)
        {
            _prefs = prefs;
            if (prefs != null) Options.Load(prefs);
        }

        /// <summary>
        /// Onde procurar o comando que o chat não conhece (FR-31; plano §4.4, D5): lido só quando chega um. No release não há
        /// nenhuma fonte.
        /// </summary>
        public void UseCommandSources(Func<IReadOnlyList<IChatCommandSource>> sources) => _commandSources = sources;

        /// <summary>
        /// Leva as <see cref="Options"/> às regras do mundo (FR-19). A sessão chama de novo ao criar as linhas do tempo.
        /// </summary>
        internal void ApplyOptions()
        {
            var game = _session.Options;
            _session.Combat.NoCtrl = game.Get(GameOption.NoCtrl);
            if (_session.Timeline != null) _session.Timeline.ShowMiss = game.Get(GameOption.Miss);
            var skills = _session.SkillTimeline;
            if (skills == null) return;
            skills.Moments.EffectsEnabled = game.Get(GameOption.Effects);
            skills.ShowRefusalLabel = Options.SkillFail;
        }

        /// <summary>O índice da aba que está na tela, para o <c>/savechat</c> (FR-30); sem ela, a primeira.</summary>
        public void UseCurrentTab(Func<int> currentTab) => _currentTab = currentTab;

        /// <summary>A pasta dos arquivos do <c>/savechat</c> (FR-30).</summary>
        public string SaveFolder
        {
            get => _saveFolder ?? Path.Combine(UnityEngine.Application.persistentDataPath, "chat");
            set => _saveFolder = value;
        }

        /// <summary>
        /// Uma linha digitada: <c>@</c> e <c>#</c> vão ao servidor, <c>/</c> é comando do cliente e o resto é fala, ou
        /// sussurro quando há destinatário (FR-8, FR-16). Sem destinatário, <see cref="ChatDestination.Party"/> leva a
        /// fala ao canal do grupo quando há grupo (SPEC-0031 FR-12).
        /// </summary>
        public void Submit(string line, string whisperTo, ChatDestination destination = ChatDestination.All)
        {
            if (string.IsNullOrEmpty(line)) return;
            _sentLines.Add(line);
            if (_sentLines.Count > MaxSentLines) _sentLines.RemoveAt(0);
            while (line.Contains(TooManySpaces)) line = line.Replace(TooManySpaces, MostSpaces);

            if (line[0] == '/') RunCommand(line);
            else if (line[0] == '@' || line[0] == '#') _session.Own.Command(line);
            else if (!string.IsNullOrEmpty(whisperTo)) SendWhisper(whisperTo, line);
            else if (destination == ChatDestination.Party && _session.Party.InParty) SayToParty(line);
            else _session.Own.Command(line);
        }

        // Como a fala geral: nada sai enquanto o personagem não está no mundo.
        void SayToParty(string text)
        {
            if (!_session.Own.TryGet(out _, out _)) return;
            string name = OwnName();
            if (name != null) _client.Send(new PARTY_SAY(name, text));
        }

        void SendWhisper(string name, string text)
        {
            if (!_session.InGame) return;
            var packet = new WHISPER_SEND(name, text);
            _client.Send(packet);
            // Canais e NPCs não recebem ack nem são destinatários.
            if (name[0] == '#' || name.StartsWith("NPC:", StringComparison.OrdinalIgnoreCase)) return;

            DropExpired();
            _awaitingAck.Enqueue((name, packet.Text, _session.Clock.LocalNowMs));
            _recentTargets.Remove(name);
            _recentTargets.Insert(0, name);
            if (_recentTargets.Count > MaxRecentTargets) _recentTargets.RemoveAt(MaxRecentTargets);
        }

        // ---- emotes (FR-20) ----

        /// <summary>Pede um emote ao servidor; ele volta pelo <see cref="Emoted"/>, e a recusa vira linha de falha (H4).</summary>
        public void RequestEmote(int emotionType)
        {
            if (_session.InGame && emotionType >= 0 && emotionType <= byte.MaxValue)
                _client.Send(new EMOTION_REQUEST((byte)emotionType));
        }

        void OnEmotion(in EMOTION p) => Emoted?.Invoke(p.UnitId, p.Type);

        // ---- pedidos de bloqueio (FR-12): a lista é do servidor, nada é guardado no computador ----

        internal void IgnoreWhisper(string name, bool block)
        {
            if (!_session.InGame) return;
            _client.Send(new WHISPER_IGNORE(name, (byte)(block ? 0 : 1)));
            _awaitingIgnoreAck.Enqueue(name);
        }

        internal void IgnoreAllWhispers(bool block)
        {
            if (_session.InGame) _client.Send(new WHISPER_IGNORE_ALL((byte)(block ? 0 : 1)));
        }

        internal void RequestIgnoreList()
        {
            if (_session.InGame) _client.Send(new WHISPER_IGNORE_LIST_REQUEST());
        }

        // ---- modo do campo (FR-32) ----

        /// <summary>Inverte o modo e diz qual ficou.</summary>
        internal string ToggleAlwaysFocus()
        {
            if (_prefs == null) return null;
            _prefs.AlwaysFocus = !_prefs.AlwaysFocus;
            return _prefs.AlwaysFocus ? "Chat: campo de mensagem sempre focado" : "Chat: o Enter abre o campo de mensagem";
        }

        // ---- grupo (SPEC-0031 FR-13) ----

        // Lido a cada comando: a sessão cria o grupo depois do chat.
        internal OwnParty Party => _session.Party;

        // ---- informação (FR-18) ----

        internal void RequestUserCount()
        {
            if (_session.InGame) _client.Send(new USER_COUNT_REQUEST());
        }

        /// <summary>O mapa e a célula própria, sem pacote; null fora do jogo.</summary>
        internal string WhereAmI()
        {
            if (!_session.Own.TryGet(out var model, out int slot)) return null;
            string map = MapSceneKeys.MapName(_flow.Context.Map.MapName.ToString());
            return $"Mapa {map}, célula ({model[slot].CellX}, {model[slot].CellY})";
        }

        // Uma linha por comando; sem marcação, por causa dos <nome> da ajuda.
        internal void ShowHelp()
        {
            foreach (var (name, help) in Commands.All) Add(ChatKind.Notice, ChatCategory.None, $"{name}: {help}");
        }

        // ---- salvar (FR-30) ----

        /// <summary>Escreve a aba atual, sem marcação, e diz onde; a falha de escrita vira linha de erro.</summary>
        internal void SaveCurrentTab()
        {
            var lines = Log.Tabs[Math.Max(0, Math.Min(_currentTab?.Invoke() ?? 0, Log.Tabs.Count - 1))].Lines;
            var text = new string[lines.Count];
            // Só o texto do servidor tem códigos; o que o jogador digitou fica como está.
            for (int i = 0; i < text.Length; i++)
                text[i] = lines[i].Markup ? ColorCode.Replace(lines[i].Text, string.Empty) : lines[i].Text;

            string name = $"chat-{DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.txt";
            string path = Path.Combine(SaveFolder, name);
            try
            {
                Directory.CreateDirectory(SaveFolder);
                File.WriteAllLines(path, text);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                UnityEngine.Debug.LogWarning($"[World] /savechat could not write '{path}': {e.Message}");
                Add(ChatKind.Error, ChatCategory.None, $"Não foi possível salvar o chat em {path}");
                return;
            }

            ShowReply($"Chat salvo em {path}");
        }

        void DropExpired()
        {
            long now = _session.Clock.LocalNowMs;
            while (_awaitingAck.Count > 0 && now - _awaitingAck.Peek().SentAtMs > AckTimeoutMs) _awaitingAck.Dequeue();
        }

        void RunCommand(string line)
        {
            int space = line.IndexOf(' ');
            string name = space < 0 ? line : line.Substring(0, space);
            string arguments = space < 0 ? string.Empty : line.Substring(space + 1).Trim();
            if (!Commands.TryRun(name, arguments, out var reply) && !TryRunSource(line, out reply))
                reply = $"Comando desconhecido: {name}"; // FR-18: nada é enviado
            ShowReply(reply);
        }

        bool TryRunSource(string line, out string reply)
        {
            var sources = _commandSources?.Invoke();
            if (sources != null)
            {
                foreach (var source in sources)
                {
                    // Uma só assinatura por fonte, feita antes de executar: a resposta tardia vem por ela.
                    source.Replied -= _onSourceReply;
                    source.Replied += _onSourceReply;
                    if (source.TryRun(line, out reply)) return true;
                }
            }

            reply = null;
            return false;
        }

        void ShowReply(string reply)
        {
            if (!string.IsNullOrEmpty(reply)) Add(ChatKind.Notice, ChatCategory.None, reply);
        }

        internal void Register(Subscriptions subscriptions)
        {
            subscriptions.Add(_onUnitMessage);
            subscriptions.Add(_onOwnMessage);
            subscriptions.Add(_onColorMessage);
            subscriptions.Add(_onServiceMessage);
            subscriptions.Add(_onBroadcast);
            subscriptions.Add(_onBroadcastColor);
            subscriptions.Add(_onPartyMessage);
            subscriptions.Add(_onWhisper);
            subscriptions.Add(_onWhisperAck);
            subscriptions.Add(_onIgnoreAck);
            subscriptions.Add(_onIgnoreAllAck);
            subscriptions.Add(_onIgnoreList);
            subscriptions.Add(_onUserCount);
            subscriptions.Add(_onEmotion);
            subscriptions.Add(_onTableMessage);
            subscriptions.Add(_onTableValue);
            subscriptions.Add(_onTableSkill);
            subscriptions.Add(_onTableText);
            subscriptions.Add(_onTableTextColor);
            subscriptions.Add(_onTableColor);
        }

        /// <summary>Outro personagem ou login: o histórico some. A troca de mapa não passa por aqui (FR-1).</summary>
        internal void Reset()
        {
            Log.ClearLines();
            _awaitingAck.Clear();
            _recentTargets.Clear();
            _sentLines.Clear();
            _awaitingIgnoreAck.Clear();
        }

        // ---- fala (FR-9, FR-13) ----

        void OnUnitMessage(in UNIT_MESSAGE p)
        {
            if (IsRoomMemberSpeech(p.Text)) SayInRoom(ChatKind.Talk, p.Text);
            else if (Options.PublicTalk) Add(ChatKind.Talk, ChatCategory.Talk, p.Text); // /nm: só o balão (FR-19)
            Spoke?.Invoke(p.UnitId, p.Text);
        }

        // O 0x008D não diz quem é membro: o que separa é o nome à frente. O servidor não manda a fala de área a quem está
        // em sala, mas um script pode falar direto a um jogador (unittalk com alvo próprio).
        bool IsRoomMemberSpeech(string text)
        {
            var room = _session.Rooms.Current;
            if (room == null) return false;
            foreach (var (name, _) in room.Members)
                if (text.StartsWith(name + " : ", StringComparison.Ordinal)) return true;
            return false;
        }

        void SayInRoom(ChatKind kind, string text) =>
            RoomLine?.Invoke(new ChatLine { Kind = kind, Category = ChatCategory.Talk, Text = text });

        // 0x008E é tanto a própria fala de volta quanto a resposta de um comando ou um aviso: só o prefixo as separa.
        void OnOwnMessage(in OWN_MESSAGE p)
        {
            if (p.Text.Length == 0) return;
            if (IsOwnSpeech(p.Text))
            {
                if (_session.Rooms.Current != null) SayInRoom(ChatKind.OwnTalk, p.Text);
                else if (Options.PublicTalk) Add(ChatKind.OwnTalk, ChatCategory.Talk, p.Text);
                Spoke?.Invoke(_flow.Context.AccountId, p.Text);
            }
            else Add(ChatKind.Notice, ChatCategory.Notice, p.Text, markup: true);
        }

        bool IsOwnSpeech(string text)
        {
            string name = OwnName();
            return name != null && text.StartsWith(name + " : ", StringComparison.Ordinal);
        }

        string OwnName()
        {
            foreach (var c in _flow.Context.Characters)
                if (c.CharId == _flow.Context.CharacterId)
                    return c.Name.ToString();
            return null;
        }

        // Sem marcação: os canais chegam por aqui com texto de jogador.
        void OnColorMessage(in COLOR_MESSAGE p)
        {
            Add(ChatKind.Notice, ChatCategory.Notice, p.Text, p.Color);
            if (p.UnitId != 0) Spoke?.Invoke(p.UnitId, p.Text);
        }

        void OnServiceMessage(in SERVICE_MESSAGE p) => Add(ChatKind.Notice, ChatCategory.Notice, p.Text, p.Color, true);

        // ---- grupo (SPEC-0031 FR-12) ----

        // A própria fala volta pelo mesmo pacote. O balão só existe para quem está no mundo.
        void OnPartyMessage(in PARTY_MESSAGE p)
        {
            if (Options.PublicTalk) Add(ChatKind.Party, ChatCategory.Talk, p.Text); // /nm: só o balão, como na fala pública
            if (_session.Model != null && _session.Model.TryGetSlot(p.AccountId, out _)) Spoke?.Invoke(p.AccountId, p.Text);
        }

        // ---- anúncio (FR-14) ----

        void OnBroadcast(in BROADCAST p) => Announce(p.Text, p.Color);

        void OnBroadcastColor(in BROADCAST_COLOR p) => Announce(p.Text, p.Color);

        void Announce(string text, uint color)
        {
            if (text.Length == 0) return;
            Add(ChatKind.Notice, ChatCategory.Notice, text, color, true);
            Announced?.Invoke(text, color);
        }

        // ---- sussurro (FR-10) ----

        void OnWhisper(in WHISPER p)
        {
            var line = Add(ChatKind.Whisper, ChatCategory.Whisper, $"( De {p.Name} ) : {p.Text}");
            Whispered?.Invoke(p.Name, line, true);
        }

        void OnWhisperAck(in WHISPER_ACK p)
        {
            DropExpired();
            if (_awaitingAck.Count == 0) return;
            var (name, text, _) = _awaitingAck.Dequeue();

            var line = p.Result == 0
                ? Add(ChatKind.Whisper, ChatCategory.Whisper, $"( Para {name} ) : {text}")
                : Add(ChatKind.Error, ChatCategory.Whisper, TableText(RefusalMessage(p.Result)), markup: true);
            Whispered?.Invoke(name, line, false);
        }

        static int RefusalMessage(byte result) =>
            result == 2 ? ChatMessageIds.WhisperIgnoresYou :
            result == 3 ? ChatMessageIds.WhisperIgnoresAll : ChatMessageIds.WhisperTargetOffline;

        // ---- ignorados (FR-12) ----

        // O texto da tabela começa com ":", para vir depois do nome.
        void OnIgnoreAck(in WHISPER_IGNORE_ACK p)
        {
            string text = TableText(ChatMessageIds.WhisperIgnore(p.Type, p.Result));
            if (_awaitingIgnoreAck.Count > 0) text = $"{_awaitingIgnoreAck.Dequeue()} {text}";
            AddAnswer(p.Result, text);
        }

        void OnIgnoreAllAck(in WHISPER_IGNORE_ALL_ACK p) =>
            AddAnswer(p.Result, TableText(ChatMessageIds.WhisperIgnoreAll(p.Type, p.Result)));

        void OnIgnoreList(in WHISPER_IGNORE_LIST p)
        {
            if (p.Names.Length == 0) AddTable(TableText(ChatMessageIds.WhisperIgnoreListEmpty));
            // Nomes são de jogador: sem marcação.
            foreach (var name in p.Names) Add(ChatKind.Notice, ChatCategory.Notice, name);
        }

        void OnUserCount(in USER_COUNT p) => Add(ChatKind.Notice, ChatCategory.Notice, $"Jogadores online: {p.Count}");

        void AddAnswer(byte result, string text) =>
            Add(result == 0 ? ChatKind.Notice : ChatKind.Error, ChatCategory.Notice, text);

        // ---- ganhos e falhas (FR-15) ----

        void OnItemAdded(ItemGain gain)
        {
            string name = _itemName?.Invoke(gain.ItemId, gain.Identified);
            if (string.IsNullOrEmpty(name)) name = $"[item {gain.ItemId}]";
            Add(ChatKind.Gain, ChatCategory.Item, $"Obtido: {name} ({gain.Amount})");
        }

        void OnZenyChanged(long before, long after)
        {
            if (after > before) Add(ChatKind.Gain, ChatCategory.Item, $"Obtido: {after - before} zeny");
        }

        // Variável 1 é a EXP de base; 2, a de classe.
        void OnExpGained(int variable, long amount)
        {
            if (amount > 0) Add(ChatKind.Gain, ChatCategory.Exp, $"EXP de {(variable == 1 ? "base" : "classe")}: +{amount}");
        }

        void OnPickupRefused(byte result) =>
            Add(ChatKind.Error, ChatCategory.Item, TableText(PickupMessages.MessageId(result)));

        void OnSkillEvent(in SkillEvent e)
        {
            if (e.Kind == SkillEventKind.Used && e.CasterId == _flow.Context.AccountId) SayJoke(e.SkillId);
            if (e.Kind != SkillEventKind.Refused || !Options.SkillFail) return;
            string text = e.SkillId == SkillTimeline.BasicSkill
                ? TableText(ChatMessageIds.BasicSkillRefused(e.BType))
                : _session.SkillTimeline.RefusalText(e.Cause);
            Add(ChatKind.Error, ChatCategory.SkillFail, text);
        }

        // ---- piada (FR-29) ----

        // Sai como fala comum: a linha e o balão vêm da volta do servidor. Não entra no histórico do campo.
        void SayJoke(int skillId)
        {
            var lines = skillId == FrostJokeSkill ? _frostJokeLines : skillId == ScreamSkill ? _screamLines : null;
            if (lines == null || lines.Count == 0) return;
            string line = lines[UnityEngine.Random.Range(0, lines.Count)];
            if (!string.IsNullOrEmpty(line)) _session.Own.Command(line);
        }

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

        internal string TableText(int id) => ChatMessageIds.Text(_message, id);

        /// <summary>Linha de sistema (salas de chat): entra em todas as abas.</summary>
        internal void AddSystemLine(ChatKind kind, string text) => Add(kind, ChatCategory.None, text);

        /// <summary>Entrada ou saída de alguém da sala: no chat e na janela da sala (FR-26).</summary>
        internal void AddRoomNotice(string text) => RoomLine?.Invoke(Add(ChatKind.Notice, ChatCategory.None, text));

        void AddTable(string text, uint? color = null) => Add(ChatKind.Notice, ChatCategory.Notice, text, color, true);

        ChatLine Add(ChatKind kind, ChatCategory category, string text, uint? color = null, bool markup = false)
        {
            var line = new ChatLine { Kind = kind, Category = category, Text = text, Color = color, Markup = markup };
            Log.Add(line);
            return line;
        }
    }
}
