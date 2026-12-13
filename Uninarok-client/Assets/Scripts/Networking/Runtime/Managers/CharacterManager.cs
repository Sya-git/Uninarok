using System;
using Unity.Collections;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Character;
using Uninarok.Networking.Packets.In.Login;
using Uninarok.Networking.Packets.Out.Character;

namespace Uninarok.Networking.Managers
{
    /// <summary>
    /// Protocol logic of the character server (SPEC-0001 FR-3, FR-9, FR-12, FR-13, FR-14, FR-20; plan 4.9). Requests entry,
    /// keeps the character list, PIN state and map assignment in the session, and sends the keepalive.
    /// It never changes flow state and never touches a socket.
    /// </summary>
    public sealed class CharacterManager : IServerManager
    {
        // SPEC-0023 plan 4.5: data de exclusão acima disto é timestamp Unix; abaixo, segundos restantes.
        private const int AbsoluteDateThreshold = 1_000_000_000;

        private readonly INetworkClient _client;
        private readonly IClock _clock;
        private readonly Func<long> _unixNowSeconds;
        private readonly SessionContext _context;
        private readonly NetworkSettings _settings;
        private readonly Subscriptions _subscriptions;

        private readonly PacketHandler<CHARACTER_DATA> _onCharacterData;
        private readonly PacketHandler<CHARACTER_SLOTS_INFO> _onSlots;
        private readonly PacketHandler<PINCODE_LOGINSTATE> _onPin;
        private readonly PacketHandler<PINCODE_LOGINSTATE3> _onPin3;
        private readonly PacketHandler<PINCODE_MAKESTATE> _onPinMade;
        private readonly PacketHandler<PINCODE_EDITSTATE> _onPinEdited;
        private readonly PacketHandler<CHARACTER_CREATION_SUCCESS> _onCreated;
        private readonly PacketHandler<CHARACTER_CREATION_FAILED> _onCreationFailed;
        private readonly PacketHandler<MAP_ENTER_REQUEST_ACCEPTED> _onMapAccepted;
        private readonly PacketHandler<MAP_ENTER_REQUEST_REFUSED> _onMapRefused;
        private readonly PacketHandler<CHARACTER_PAGE_DATA> _onPage;
        private readonly PacketHandler<CHARACTER_DELETE_RESERVED> _onDeleteReserved;
        private readonly PacketHandler<CHARACTER_DELETE_ACCEPTED> _onDeleteAccepted;
        private readonly PacketHandler<CHARACTER_DELETE_CANCELLED> _onDeleteCancelled;
        private readonly PacketHandler<CHARACTER_SLOT_MOVED> _onSlotMoved;
        private readonly PacketHandler<LOGIN_SERVER_NOTICE> _onNotice;

        // Keepalive: runs from OnConnected until Exit. The first Tick after OnConnected schedules the first ping.
        private bool _keepaliveActive;
        private bool _scheduleUnset;
        private long _nextPingAt;

        // SPEC-0023 plan 4.4: o que o portão de PIN espera. Só há espera enquanto PinGate == Waiting.
        private enum PinWait : byte { None, Push, Reply }
        private PinWait _pinWait;
        private long _pinDeadlineAt;
        private bool _pinStepFromServer;    // um estado do servidor já fixou o passo (o prazo vencido não fixa)

        /// <param name="unixNowSeconds">Relógio Unix usado para o prazo de exclusão; padrão: o do sistema (SPEC-0023 plan 4.5).</param>
        public CharacterManager(INetworkClient client, SessionContext context, NetworkSettings settings, IClock clock,
            Func<long> unixNowSeconds = null)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _unixNowSeconds = unixNowSeconds ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            _subscriptions = new Subscriptions(client);
            _onCharacterData = OnCharacterData;
            _onSlots = OnSlots;
            _onPin = OnPin;
            _onPin3 = OnPin3;
            _onPinMade = OnPinMade;
            _onPinEdited = OnPinEdited;
            _onCreated = OnCreated;
            _onCreationFailed = OnCreationFailed;
            _onMapAccepted = OnMapAccepted;
            _onMapRefused = OnMapRefused;
            _onPage = OnPage;
            _onDeleteReserved = OnDeleteReserved;
            _onDeleteAccepted = OnDeleteAccepted;
            _onDeleteCancelled = OnDeleteCancelled;
            _onSlotMoved = OnSlotMoved;
            _onNotice = OnNotice;
        }

        /// <summary><see cref="Managers.PinState.Unknown"/> on <see cref="Enter"/> and until the server reports it: never a default zero.</summary>
        public PinState PinState { get; private set; } = PinState.Unknown;

        /// <summary>Reason code of the last character-creation failure, or -1 when there was none since <see cref="Enter"/>.</summary>
        public int LastCreationFailure { get; private set; } = -1;

        /// <summary>Reason code of the last refused map-enter request, or -1 when there was none since <see cref="Enter"/>.</summary>
        public int LastMapEnterRefusal { get; private set; } = -1;

        public event Action<PinState> PinStateChanged;

        /// <summary>
        /// Passo do portão de PIN (SPEC-0023 FR-7, FR-8; plan 4.4). <see cref="Managers.PinGate.Waiting"/> desde
        /// <see cref="Enter"/> até o servidor informar o estado ou o prazo de resposta vencer.
        /// </summary>
        public PinGate PinGate { get; private set; }

        /// <summary>Seed do último pacote de estado; define a ordem dos botões (<see cref="PinScramble"/>).</summary>
        public uint PinSeed { get; private set; }

        /// <summary>Disparado a cada estado recebido (a seed muda junto), a cada recusa de PIN e no vencimento do prazo.</summary>
        public event Action<PinGate, PinError> PinGateChanged;

        /// <summary>Operação da seleção que espera resposta; <see cref="CharacterRequest.None"/> se não há (FR-12, FR-15, FR-16).</summary>
        public CharacterRequest Pending { get; private set; }

        /// <summary>Chegou a resposta de uma operação: o pedido (deduzido do pacote) e o <c>result</c> do servidor.</summary>
        public event Action<CharacterRequest, int> RequestFinished;

        /// <summary><c>Context.Characters</c> ou <c>Context.DeleteDeadlines</c> mudou.</summary>
        public event Action CharactersChanged;

        /// <summary><c>Context.Characters</c> was filled from the server's list.</summary>
        public event Action CharactersReceived;
        /// <summary>A character was created and added to <c>Context.Characters</c>.</summary>
        public event Action CreationSucceeded;
        public event Action<byte> CreationFailed;
        /// <summary><c>Context.Map</c> and <c>Context.CharacterId</c> are filled: connect to the map server.</summary>
        public event Action MapServerAssigned;
        /// <summary>
        /// 0x006C. Depois de um pedido de entrada no mapa, o fluxo volta à seleção; antes da lista, o servidor recusou a
        /// sessão e o fluxo falha (SPEC-0023 FR-4; plan 4.3).
        /// </summary>
        public event Action<byte> MapEnterRefused;
        /// <summary>0x0081: o servidor encerrou a sessão, com o código do motivo (SPEC-0023 FR-18; plan 4.3).</summary>
        public event Action<byte> ServerNotice;

        public void Enter()
        {
            PinState = PinState.Unknown;
            PinGate = PinGate.Waiting;
            PinSeed = 0;
            _pinWait = PinWait.None;
            _pinStepFromServer = false;
            LastCreationFailure = -1;
            LastMapEnterRefusal = -1;
            Pending = CharacterRequest.None;
            _keepaliveActive = false;

            _subscriptions.Add(_onCharacterData);
            _subscriptions.Add(_onSlots);
            _subscriptions.Add(_onPin);
            _subscriptions.Add(_onPin3);
            _subscriptions.Add(_onPinMade);
            _subscriptions.Add(_onPinEdited);
            _subscriptions.Add(_onCreated);
            _subscriptions.Add(_onCreationFailed);
            _subscriptions.Add(_onMapAccepted);
            _subscriptions.Add(_onMapRefused);
            _subscriptions.Add(_onPage);
            _subscriptions.Add(_onDeleteReserved);
            _subscriptions.Add(_onDeleteAccepted);
            _subscriptions.Add(_onDeleteCancelled);
            _subscriptions.Add(_onSlotMoved);
            _subscriptions.Add(_onNotice);
        }

        public void Exit()
        {
            _subscriptions.Clear();
            Pending = CharacterRequest.None;
            _pinWait = PinWait.None;
            _keepaliveActive = false;
        }

        /// <summary>
        /// The connection is up. The server first echoes the 4-byte account ID, which is not a packet, so the skip is
        /// registered BEFORE the entry request that provokes it (FR-3); then the keepalive starts.
        /// </summary>
        public void OnConnected()
        {
            _client.SkipNextBytes(4);
            _client.Send(new CHARACTER_SERVER_REQUEST_ENTRY(_context.AccountId, _context.AuthCode, _context.UserLevel, _context.Sex));
            _keepaliveActive = true;
            _scheduleUnset = true;
        }

        public void RequestCreate(in CharacterDraft draft)
        {
            _client.Send(new CREATE_CHARACTER(in draft.Name, draft.Slot, draft.HairColor, draft.HairStyle, draft.JobClass, draft.Sex));
        }

        public void RequestSelect(byte slot)
        {
            _context.SelectedSlot = slot;
            _client.Send(new SELECT_CHARACTER(slot));
        }

        // Os PINs abaixo são posições de botão, nunca dígitos (SPEC-0023 FR-3; plan 4.4).
        public void RequestPinCheck(in FixedString32Bytes positions)
            => _client.Send(new PINCODE_CHECK((int)_context.AccountId, in positions));

        public void RequestPinCreate(in FixedString32Bytes positions)
            => _client.Send(new PINCODE_SETNEW((int)_context.AccountId, in positions));

        public void RequestPinChange(in FixedString32Bytes oldPositions, in FixedString32Bytes newPositions)
            => _client.Send(new PINCODE_CHANGE((int)_context.AccountId, in oldPositions, in newPositions));

        // SPEC-0023 FR-12, FR-15, FR-16 (plan 4.5): o pedido fica pendente até o pacote de resposta. O estado é marcado antes
        // do envio. Quem valida o momento e conta o prazo é o NetworkFlow.
        public void RequestDelete(int charId)
        {
            Pending = CharacterRequest.Delete;
            _client.Send(new CHARACTER_DELETE_RESERVE(charId));
        }

        public void RequestCancelDelete(int charId)
        {
            Pending = CharacterRequest.CancelDelete;
            _client.Send(new CHARACTER_DELETE_CANCEL(charId));
        }

        public void RequestConfirmDelete(int charId, in FixedString32Bytes birthDate)
        {
            Pending = CharacterRequest.ConfirmDelete;
            _client.Send(new CHARACTER_DELETE_ACCEPT(charId, in birthDate));
        }

        public void RequestMove(byte fromSlot, byte toSlot)
        {
            Pending = CharacterRequest.Move;
            _client.Send(new CHARACTER_SLOT_MOVE(fromSlot, toSlot));
        }

        /// <summary>
        /// <c>CHARACTER_SERVER_PING</c> with the account ID every <c>CharacterKeepaliveSeconds</c> while connected to this
        /// server. A long gap sends one ping, not a burst. Allocates nothing.
        /// </summary>
        public void Tick(long nowMs)
        {
            TickPinGate(nowMs);
            if (!_keepaliveActive) return;
            long interval = (long)(_settings.CharacterKeepaliveSeconds * 1000f);
            if (interval <= 0) return;

            if (_scheduleUnset)
            {
                _nextPingAt = nowMs + interval;
                _scheduleUnset = false;
                return;
            }
            if (nowMs < _nextPingAt) return;

            _client.Send(new CHARACTER_SERVER_PING(_context.AccountId));
            _nextPingAt += interval;
            if (_nextPingAt <= nowMs) _nextPingAt = nowMs + interval;
        }

        // ---- handlers ----

        private void OnCharacterData(in CHARACTER_DATA p)
        {
            _context.Characters.Clear();
            _context.Characters.AddRange(p.Characters);
            _context.DeleteDeadlines.Clear();
            foreach (CharInfo c in p.Characters) ApplyDeleteDate(c.CharId, c.DeleteName);
            // SPEC-0023 FR-7: a lista chegou sem estado de PIN; dá um tempo ao 0x08B9 espontâneo antes de perguntar.
            if (PinGate == PinGate.Waiting && _pinWait == PinWait.None) WaitForPin(PinWait.Push, _settings.PinPushGraceSeconds, _clock.NowMs);
            CharactersReceived?.Invoke();
            CharactersChanged?.Invoke();
        }

        // FR-9: a página só acrescenta ou atualiza por CharId; quem remove é o 0x082A. Página vazia não muda nada.
        private void OnPage(in CHARACTER_PAGE_DATA p)
        {
            if (p.Characters.Length == 0) return;
            foreach (CharInfo c in p.Characters)
            {
                int index = IndexOf(c.CharId);
                if (index < 0) _context.Characters.Add(c);
                else _context.Characters[index] = c;
                ApplyDeleteDate(c.CharId, c.DeleteName);
            }
            CharactersChanged?.Invoke();
        }

        private void OnDeleteReserved(in CHARACTER_DELETE_RESERVED p)
        {
            // Na falha o Hercules manda lixo no campo de segundos: só vale em caso de sucesso.
            bool success = p.Result == 1;
            if (success) ApplyDeleteDate(p.CharId, p.Seconds);
            Finish(CharacterRequest.Delete, p.Result, success);
        }

        private void OnDeleteAccepted(in CHARACTER_DELETE_ACCEPTED p)
        {
            bool success = p.Result == 1;
            if (success)
            {
                int index = IndexOf(p.CharId);
                if (index >= 0) _context.Characters.RemoveAt(index);
                _context.DeleteDeadlines.Remove(p.CharId);
            }
            Finish(CharacterRequest.ConfirmDelete, p.Result, success);
        }

        private void OnDeleteCancelled(in CHARACTER_DELETE_CANCELLED p)
        {
            bool success = p.Result == 1;
            if (success) _context.DeleteDeadlines.Remove(p.CharId);
            Finish(CharacterRequest.CancelDelete, p.Result, success);
        }

        // A lista nova, quando houver, vem em pacote próprio.
        private void OnSlotMoved(in CHARACTER_SLOT_MOVED p) => Finish(CharacterRequest.Move, p.Result, false);

        private void OnSlots(in CHARACTER_SLOTS_INFO p)
        {
            _context.Slots = new CharacterSlots(p.CharSlots, p.AvailableCharSlots, p.CharSlots2, p.CharSlots3);
        }

        private void OnPin(in PINCODE_LOGINSTATE p) => ApplyPinState(p.PincodeSeed, p.State);

        private void OnPin3(in PINCODE_LOGINSTATE3 p) => ApplyPinState(p.PincodeSeed, p.State);

        private void OnPinMade(in PINCODE_MAKESTATE p)
        {
            PinError error;
            switch (p.State)
            {
                case 0: return;                                     // sucesso: o servidor pede o PIN em seguida
                case 1: error = PinError.Duplicated; break;
                case 2: error = PinError.Weak; break;
                case 3: error = PinError.PersonalNumber; break;
                default: error = PinError.Failed; break;
            }
            SetPinGate(PinGate, error);
        }

        private void OnPinEdited(in PINCODE_EDITSTATE p)
        {
            PinSeed = unchecked((uint)p.PincodeSeed);
            PinError error;
            switch (p.State)
            {
                case 0: error = PinError.None; break;
                case 2: error = PinError.Weak; break;
                case 3: error = PinError.PersonalNumber; break;
                default: error = PinError.Failed; break;
            }
            SetPinGate(PinGate, error);
        }

        private void OnCreated(in CHARACTER_CREATION_SUCCESS p)
        {
            _context.Characters.Add(p.Character);
            CreationSucceeded?.Invoke();
            CharactersChanged?.Invoke();
        }

        private void OnCreationFailed(in CHARACTER_CREATION_FAILED p)
        {
            LastCreationFailure = p.ErrorCode;
            CreationFailed?.Invoke(p.ErrorCode);
        }

        private void OnMapAccepted(in MAP_ENTER_REQUEST_ACCEPTED p)
        {
            _context.CharacterId = p.CharId;
            _context.Map = new MapEndpoint(p.FormatIpAddress(), p.Port, in p.MapName, in p.DnsHost);
            MapServerAssigned?.Invoke();
        }

        private void OnMapRefused(in MAP_ENTER_REQUEST_REFUSED p)
        {
            LastMapEnterRefusal = p.ErrorCode;
            MapEnterRefused?.Invoke(p.ErrorCode);
        }

        private void OnNotice(in LOGIN_SERVER_NOTICE p) => ServerNotice?.Invoke(p.ErrorCode);

        // ---- apoio ----

        // 0x08B9 e 0x0AE9. Um estado que não define o passo (5, desconhecido) não encerra a espera: assim nenhum valor
        // vindo do servidor deixa o portão preso em Waiting.
        private void ApplyPinState(int seed, short state)
        {
            PinGate gate = PinGate;
            PinError error = PinError.None;
            bool definesStep = true;
            switch (state)
            {
                case 0:
                case 7: gate = PinGate.Passed; break;
                case 1: gate = PinGate.Enter; break;
                case 2:                                             // Hercules: "criar PIN", também a resposta fixa ao 0x08C5
                case 4:                                             // rAthena: PINCODE_NEW, criar PIN
                    // Um 0x08B9 atrasado já fixou o passo: a resposta ao 0x08C5 que vem depois só troca a seed.
                    if (!_pinStepFromServer) gate = PinGate.Create;
                    break;
                case 3: gate = PinGate.Change; break;
                case 5: error = PinError.Weak; definesStep = false; break;
                case 8:
                    // Na troca, o PIN antigo errado mantém o passo: ir para Enter abandonaria a troca.
                    if (gate != PinGate.Change) gate = PinGate.Enter;
                    error = PinError.Wrong;
                    break;
                default:
                    NetLog.Warn("Unknown PIN state " + state + " ignored");
                    definesStep = false;
                    break;
            }

            if (definesStep)
            {
                _pinWait = PinWait.None;
                _pinStepFromServer = true;
            }
            PinSeed = unchecked((uint)seed);
            PinState = (PinState)state;
            // O portão é atualizado antes do PinStateChanged: quem o escuta já pode pedir personagem.
            SetPinGate(gate, error);
            PinStateChanged?.Invoke(PinState);
        }

        private void SetPinGate(PinGate gate, PinError error)
        {
            PinGate = gate;
            PinGateChanged?.Invoke(gate, error);
        }

        private void WaitForPin(PinWait wait, float seconds, long nowMs)
        {
            _pinWait = wait;
            _pinDeadlineAt = nowMs + (long)(seconds * 1000f);
        }

        // Graça vencida: pergunta (rAthena). Pergunta sem resposta: servidor sem PIN ativo (FR-7).
        private void TickPinGate(long nowMs)
        {
            if (_pinWait == PinWait.None || nowMs < _pinDeadlineAt) return;
            if (_pinWait == PinWait.Push)
            {
                WaitForPin(PinWait.Reply, _settings.PinReplySeconds, nowMs);
                _client.Send(new PINCODE_WINDOW_REQUEST((int)_context.AccountId));
                return;
            }
            _pinWait = PinWait.None;
            SetPinGate(PinGate.Passed, PinError.None);
        }

        // Encerra o pedido pendente (se for este) antes de avisar, para quem escuta já poder pedir outro.
        private void Finish(CharacterRequest request, int result, bool changed)
        {
            if (Pending == request) Pending = CharacterRequest.None;
            if (changed) CharactersChanged?.Invoke();
            RequestFinished?.Invoke(request, result);
        }

        // Prazo só para exibição (quem decide é o servidor). Zero: sem exclusão agendada. Valor já vencido vira prazo no passado.
        private void ApplyDeleteDate(int charId, int date)
        {
            if (date == 0)
            {
                _context.DeleteDeadlines.Remove(charId);
                return;
            }
            long remaining = date > AbsoluteDateThreshold ? date - _unixNowSeconds() : date;
            _context.DeleteDeadlines[charId] = _clock.NowMs + remaining * 1000L;
        }

        private int IndexOf(int charId)
        {
            for (int i = 0; i < _context.Characters.Count; i++)
                if (_context.Characters[i].CharId == charId) return i;
            return -1;
        }
    }
}
