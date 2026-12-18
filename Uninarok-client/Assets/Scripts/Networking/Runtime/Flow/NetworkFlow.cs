using System;
using Unity.Collections;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Managers;

namespace Uninarok.Networking.Flow
{
    /// <summary>
    /// The login, character and map flow as an explicit state machine (SPEC-0001 FR-10, FR-11, FR-13, FR-20; plan 4.9).
    /// It owns the state, every deadline, the hand-off between servers (which connection to open, which manager is active)
    /// and the <see cref="SessionContext"/>. The managers only speak their server's protocol; the game talks only to the flow.
    /// Every connection attempt and every wait for a server reply has a deadline, so no state can be stuck.
    /// Main thread only.
    /// </summary>
    public sealed class NetworkFlow : IDisposable
    {
        private readonly INetworkClient _client;
        private readonly IClock _clock;
        private readonly NetworkSettings _settings;
        private readonly ServerEndpoint _loginServer;

        // Exactly one manager is active at a time: entered before its connection opens, exited when leaving its server.
        private IServerManager _active;
        private ConnectionRole _activeRole;

        private bool _hasDeadline;
        private long _deadlineAt;
        private bool _connectionUp;       // false: waiting for the connection (ConnectTimeout); true: waiting for a reply (ReplyTimeout)
        private bool _authenticated;      // AUTHENTICATION_ACCEPTED arrived in LoadingMap
        private bool _disposed;

        public NetworkFlow(INetworkClient client, IClock clock, NetworkSettings settings, ServerEndpoint loginServer)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _loginServer = loginServer;

            Context = new SessionContext();
            Login = new LoginManager(client, Context);
            Character = new CharacterManager(client, Context, settings, clock);
            Zone = new ZoneManager(client, Context, clock, settings);

            _client.Connected += OnConnected;
            _client.Disconnected += OnDisconnected;
            Login.Accepted += OnLoginAccepted;
            Login.Refused += OnLoginRefused;
            Character.CharactersReceived += OnCharactersReceived;
            Character.CreationSucceeded += OnCreationFinished;
            Character.CreationFailed += OnCreationFailed;
            Character.MapServerAssigned += OnMapServerAssigned;
            Character.MapEnterRefused += OnMapEnterRefused;
            Character.ServerNotice += OnServerNotice;
            Zone.ServerNotice += OnServerNotice;
            Zone.Authenticated += OnAuthenticated;
            Zone.EnterRefused += OnEnterRefused;
            Zone.MapChangeOrdered += OnMapChangeOrdered;
            Zone.MapServerChangeOrdered += OnMapServerChangeOrdered;
            Zone.CharacterSelectGranted += OnCharacterSelectGranted;
            Zone.LeaveRefused += OnLeaveRefused;
            Zone.QuitGranted += OnQuitGranted;
        }

        public FlowState State { get; private set; } = FlowState.Idle;
        public FlowFailure? Failure { get; private set; }
        public SessionContext Context { get; }
        public LoginManager Login { get; }
        public CharacterManager Character { get; }
        public ZoneManager Zone { get; }

        public event Action<FlowState> StateChanged;

        /// <summary>
        /// The game must load <c>Context.Map</c> and call <see cref="MapLoaded"/>: raised in <c>LoadingMap</c> once the map server
        /// accepted the entry, and again for every map change, also one that arrives while a map is still loading (PLAN-0010 D15).
        /// </summary>
        public event Action MapLoadRequested;

        /// <summary>O servidor recusou sair ou voltar à seleção (até 10 s após lutar); o jogo segue em InGame (SPEC-0024 FR-5).</summary>
        public event Action LeaveRefused;

        /// <summary>O servidor aceitou encerrar a sessão. Levantado depois do <c>Disconnect</c>; quem fecha o app é a interface (SPEC-0024 FR-4).</summary>
        public event Action QuitAccepted;

        /// <summary>Verdadeiro da autorização de voltar à seleção até <c>CharSelection</c> ou uma falha (SPEC-0024 FR-3).</summary>
        public bool ReturningToCharacters { get; private set; }

        // ---- commands (main thread). Each validates the current state; otherwise it warns and is ignored. ----

        public void StartLogin(string user, string password)
        {
            if (State != FlowState.Idle) { Reject("StartLogin"); return; }

            Failure = null;
            Activate(Login, ConnectionRole.Login);
            Login.SetCredentials(user, password);
            BeginConnecting(FlowState.LoggingIn);
            _client.Connect(_loginServer.Host, _loginServer.Port, ConnectionRole.Login);
        }

        public void SelectServer(int index)
        {
            if (State != FlowState.ServerSelection) { Reject("SelectServer"); return; }
            if (index < 0 || index >= Context.Servers.Count) { Reject("SelectServer(" + index + "): no such server;"); return; }

            ServerEndpoint server = Context.Servers[index];
            Context.CharacterServer = server;
            Activate(Character, ConnectionRole.Character);
            BeginConnecting(FlowState.ConnectingToChar);
            _client.Connect(server.Host, server.Port, ConnectionRole.Character);
        }

        public bool CreateCharacter(in CharacterDraft draft)
        {
            if (!SelectionUnlocked("CreateCharacter")) return false;
            BeginWaitingForReply(FlowState.CreatingCharacter);
            Character.RequestCreate(in draft);
            return true;
        }

        public bool SelectCharacter(byte slot)
        {
            if (!SelectionUnlocked("SelectCharacter")) return false;
            BeginWaitingForReply(FlowState.SelectingCharacter);
            Character.RequestSelect(slot);
            return true;
        }

        // SPEC-0023 FR-7, FR-8 (plan 4.4): cada comando vale só no seu passo do portão. São 4 posições de botão.
        public bool SubmitPin(ReadOnlySpan<char> positions)
        {
            if (!AtPinStep("SubmitPin", PinGate.Enter) || !TryPinField("SubmitPin", positions, out FixedString32Bytes pin)) return false;
            Character.RequestPinCheck(in pin);
            return true;
        }

        public bool CreatePin(ReadOnlySpan<char> positions)
        {
            if (!AtPinStep("CreatePin", PinGate.Create) || !TryPinField("CreatePin", positions, out FixedString32Bytes pin)) return false;
            Character.RequestPinCreate(in pin);
            return true;
        }

        public bool ChangePin(ReadOnlySpan<char> oldPositions, ReadOnlySpan<char> newPositions)
        {
            // A troca vale quando o servidor a pede (Change) e por vontade do jogador no passo de digitar (Enter): o servidor
            // aceita a 0x08BE a qualquer momento da seleção.
            PinGate step = Character.PinGate == PinGate.Enter ? PinGate.Enter : PinGate.Change;
            if (!AtPinStep("ChangePin", step) || !TryPinField("ChangePin", oldPositions, out FixedString32Bytes oldPin)
                || !TryPinField("ChangePin", newPositions, out FixedString32Bytes newPin)) return false;
            Character.RequestPinChange(in oldPin, in newPin);
            return true;
        }

        /// <summary>
        /// SPEC-0023 FR-6 (plan 4.5): da lista de servidores ou da seleção de volta a <see cref="FlowState.Idle"/>, sem
        /// <see cref="Failure"/>. Fecha a conexão e descarta a sessão, como o <see cref="Reset"/>.
        /// </summary>
        public bool ReturnToLogin()
        {
            if (State != FlowState.ServerSelection && State != FlowState.CharSelection) { Reject("ReturnToLogin"); return false; }
            _client.Disconnect();                                   // silencioso; na lista de servidores não há conexão
            DeactivateManager();
            ClearDeadline();
            Context.Reset();
            Failure = null;
            SetState(FlowState.Idle);
            return true;
        }

        // SPEC-0023 FR-12, FR-15, FR-16 (plan 4.5): operações da seleção. Não criam estado de fluxo; o prazo de resposta vale
        // enquanto Character.Pending != None.
        public bool DeleteCharacter(int charId)
        {
            if (!SelectionUnlocked("DeleteCharacter")) return false;
            StartDeadline(_settings.ReplySeconds);
            Character.RequestDelete(charId);
            return true;
        }

        public bool CancelDelete(int charId)
        {
            if (!SelectionUnlocked("CancelDelete")) return false;
            StartDeadline(_settings.ReplySeconds);
            Character.RequestCancelDelete(charId);
            return true;
        }

        /// <param name="birthDate">Data de nascimento da conta, AAMMDD. É segredo: nunca vai para log (FR-3).</param>
        public bool ConfirmDelete(int charId, ReadOnlySpan<char> birthDate)
        {
            if (!SelectionUnlocked("ConfirmDelete")) return false;
            if (!TryDigits(birthDate, 6, out FixedString32Bytes date))
            {
                NetLog.Warn("ConfirmDelete ignored: 6-digit birth date expected");
                return false;
            }
            StartDeadline(_settings.ReplySeconds);
            Character.RequestConfirmDelete(charId, in date);
            return true;
        }

        public bool MoveCharacter(byte fromSlot, byte toSlot)
        {
            if (!SelectionUnlocked("MoveCharacter")) return false;
            StartDeadline(_settings.ReplySeconds);
            Character.RequestMove(fromSlot, toSlot);
            return true;
        }

        // SPEC-0024 FR-3, FR-4, FR-7 (plan 4.2): pedidos de saída. Valem só em InGame; falso = nada enviado.
        public bool RequestCharacterSelect() => State == FlowState.InGame ? Zone.RequestCharacterSelect() : Refuse("RequestCharacterSelect");

        public bool RequestQuit() => State == FlowState.InGame ? Zone.RequestQuit() : Refuse("RequestQuit");

        public bool RequestStandingResurrection() => State == FlowState.InGame ? Zone.RequestStandingResurrection() : Refuse("RequestStandingResurrection");

        private bool Refuse(string command)
        {
            Reject(command);
            return false;
        }

        /// <summary>The game finished loading the map scene. Valid in LoadingMap once the server accepted the entry.</summary>
        public void MapLoaded()
        {
            if (State != FlowState.LoadingMap || !_authenticated) { Reject("MapLoaded"); return; }
            ClearDeadline();
            Zone.SendMapLoaded();
            SetState(FlowState.InGame);
        }

        /// <summary>Failed or Disconnected back to Idle: clears the session and the failure, ready for a new login.</summary>
        public void Reset()
        {
            if (State != FlowState.Failed && State != FlowState.Disconnected) { Reject("Reset"); return; }
            Context.Reset();
            Failure = null;
            SetState(FlowState.Idle);
        }

        /// <summary>Called by <c>NetworkClient</c> after the pump: checks the deadline, then ticks the active manager (keepalives).</summary>
        public void Tick()
        {
            if (_disposed) return;
            // Na seleção o único prazo é o do pedido pendente: respondido o pedido, o prazo acaba.
            if (State == FlowState.CharSelection && Character.Pending == CharacterRequest.None) ClearDeadline();
            long now = _clock.NowMs;
            if (_hasDeadline && now >= _deadlineAt)
            {
                TimeOut();
                return;
            }
            _active?.Tick(now);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _client.Connected -= OnConnected;
            _client.Disconnected -= OnDisconnected;
            Login.Accepted -= OnLoginAccepted;
            Login.Refused -= OnLoginRefused;
            Character.CharactersReceived -= OnCharactersReceived;
            Character.CreationSucceeded -= OnCreationFinished;
            Character.CreationFailed -= OnCreationFailed;
            Character.MapServerAssigned -= OnMapServerAssigned;
            Character.MapEnterRefused -= OnMapEnterRefused;
            Character.ServerNotice -= OnServerNotice;
            Zone.ServerNotice -= OnServerNotice;
            Zone.Authenticated -= OnAuthenticated;
            Zone.EnterRefused -= OnEnterRefused;
            Zone.MapChangeOrdered -= OnMapChangeOrdered;
            Zone.MapServerChangeOrdered -= OnMapServerChangeOrdered;
            Zone.CharacterSelectGranted -= OnCharacterSelectGranted;
            Zone.LeaveRefused -= OnLeaveRefused;
            Zone.QuitGranted -= OnQuitGranted;

            DeactivateManager();
        }

        // ---- connection events ----

        private void OnConnected(ConnectionRole role)
        {
            if (_active == null || role != _activeRole) return;     // an event of a replaced connection is stale

            switch (State)
            {
                case FlowState.LoggingIn:
                case FlowState.ConnectingToChar:
                    _connectionUp = true;
                    StartDeadline(_settings.ReplySeconds);
                    _active.OnConnected();
                    break;

                case FlowState.ConnectingToMap:
                    _connectionUp = true;
                    StartDeadline(_settings.ReplySeconds);
                    SetState(FlowState.LoadingMap);
                    _active.OnConnected();
                    break;
            }
        }

        private void OnDisconnected(ConnectionRole role, CloseInfo info)
        {
            if (_active == null || role != _activeRole) return;     // not the connection in use
            EndSession(CodeFor(info), info?.Message);
        }

        private static FailureCode CodeFor(CloseInfo info)
        {
            switch (info?.Reason)
            {
                case CloseReason.ConnectFailed: return FailureCode.ConnectFailed;
                case CloseReason.RemoteClosed: return FailureCode.RemoteClosed;
                case CloseReason.ProtocolFault: return FailureCode.ProtocolFault;
                default: return FailureCode.TransportError;
            }
        }

        // ---- manager events ----

        private void OnLoginAccepted()
        {
            if (State != FlowState.LoggingIn) return;
            _client.Disconnect();                                   // the login connection is done
            DeactivateManager();
            ClearDeadline();
            SetState(FlowState.ServerSelection);
        }

        private void OnLoginRefused(LoginRefusal refusal)
        {
            if (State != FlowState.LoggingIn) return;
            // O 0x0081 não é uma recusa de login: vale o mesmo caminho dos outros servidores (SPEC-0023 plan 4.3).
            if (refusal.Source == LoginRefusalSource.ServerNotice) { OnServerNotice((byte)refusal.ErrorCode); return; }

            _client.Disconnect();
            var reason = new ServerReason(ReasonSource.LoginRefusal, refusal.ErrorCode, in refusal.BlockDate);
            EndSession(FailureCode.LoginRefused, refusal.ToString(), in reason);     // no retry: the caller decides (FR-11)
        }

        // SPEC-0023 FR-18 (plan 4.3): o 0x0081 encerra o fluxo na hora, em qualquer servidor. A conexão é fechada aqui,
        // então o fechamento que o servidor fizer depois é descartado e não troca o motivo.
        private void OnServerNotice(byte code)
        {
            if (_active == null) return;
            _client.Disconnect();
            var reason = new ServerReason(ReasonSource.ServerNotice, code, default);
            EndSession(FailureCode.RemoteClosed, "Server notice (code " + code + ")", in reason);
        }

        private void OnCharactersReceived()
        {
            if (State != FlowState.ConnectingToChar) return;
            ClearDeadline();
            SetState(FlowState.CharSelection);
        }

        private void OnCreationFinished()
        {
            if (State != FlowState.CreatingCharacter) return;
            ClearDeadline();
            SetState(FlowState.CharSelection);
        }

        private void OnCreationFailed(byte reason) => OnCreationFinished();     // the reason stays on Character (FR-13)

        private void OnMapEnterRefused(byte reason)
        {
            if (State == FlowState.SelectingCharacter)
            {
                ClearDeadline();
                SetState(FlowState.CharSelection);                  // the reason stays on Character.LastMapEnterRefusal
            }
            else if (State == FlowState.ConnectingToChar)
            {
                // SPEC-0023 FR-4 (plan 4.3): antes da lista, o 0x006C recusa a sessão inteira.
                _client.Disconnect();
                var refusal = new ServerReason(ReasonSource.CharacterRefusal, reason, default);
                EndSession(FailureCode.LoginRefused, "Character server refused the session (code " + reason + ")", in refusal);
            }
        }

        private void OnMapServerAssigned()
        {
            if (State != FlowState.SelectingCharacter) return;

            Activate(Zone, ConnectionRole.Map);                     // leaves the character manager, enters the zone manager
            _authenticated = false;
            BeginConnecting(FlowState.ConnectingToMap);
            _client.Connect(Context.Map.Host, Context.Map.Port, ConnectionRole.Map);
        }

        private void OnAuthenticated()
        {
            if (State != FlowState.LoadingMap) return;
            _authenticated = true;
            StartDeadline(_settings.MapLoadSeconds);                // the client's own scene load
            RequestMapLoad();
        }

        // The server moved the player on this map server (SPEC-0010 FR-15): load the map, then MAP_LOADED again.
        private void OnMapChangeOrdered()
        {
            if (State != FlowState.InGame && !(State == FlowState.LoadingMap && _authenticated)) return;
            _authenticated = true;
            _connectionUp = true;
            StartDeadline(_settings.MapLoadSeconds);
            SetState(FlowState.LoadingMap);
            RequestMapLoad();
        }

        // The server moved the player to another map server (SPEC-0010 FR-15): the character server handed the session over, so
        // the entry is the first one again, with the same account, character and auth code.
        private void OnMapServerChangeOrdered()
        {
            if (State != FlowState.InGame && !(State == FlowState.LoadingMap && _authenticated)) return;
            _client.Disconnect();                                   // silent: the old server is done with us
            Activate(Zone, ConnectionRole.Map);
            _authenticated = false;
            BeginConnecting(FlowState.ConnectingToMap);
            _client.Connect(Context.Map.Host, Context.Map.Port, ConnectionRole.Map);
        }

        // SPEC-0024 FR-3 (plan 4.2): o servidor autorizou voltar à seleção. A conexão do mapa é fechada aqui e o manager do mapa
        // deixado, então o fechamento que o servidor fizer depois é descartado (papel diferente do ativo). Repetido ou fora de
        // InGame, o 0x00B3 é ignorado.
        private void OnCharacterSelectGranted()
        {
            if (State != FlowState.InGame) return;
            if (string.IsNullOrEmpty(Context.CharacterServer.Host))
            {
                NetLog.Warn("CharacterSelectGranted ignored: no character server in the session");
                return;
            }
            _client.Disconnect();
            Activate(Character, ConnectionRole.Character);
            ReturningToCharacters = true;
            BeginConnecting(FlowState.ConnectingToChar);
            _client.Connect(Context.CharacterServer.Host, Context.CharacterServer.Port, ConnectionRole.Character);
        }

        private void OnLeaveRefused()
        {
            if (State != FlowState.InGame) return;
            try { LeaveRefused?.Invoke(); }
            catch (Exception e) { NetLog.HandlerError(e); }
        }

        // SPEC-0024 FR-4: Disconnect e saída do manager antes do evento, para um fechamento do servidor não virar Disconnected.
        private void OnQuitGranted()
        {
            if (State != FlowState.InGame) return;
            _client.Disconnect();
            DeactivateManager();
            ClearDeadline();
            try { QuitAccepted?.Invoke(); }
            catch (Exception e) { NetLog.HandlerError(e); }
        }

        private void RequestMapLoad()
        {
            try { MapLoadRequested?.Invoke(); }
            catch (Exception e) { NetLog.HandlerError(e); }          // as StateChanged
        }

        private void OnEnterRefused(byte code)
        {
            if (State != FlowState.ConnectingToMap && State != FlowState.LoadingMap) return;
            _client.Disconnect();
            DeactivateManager();
            ClearDeadline();
            Fail(FailureCode.MapRefused, "Map server refused the entry (code " + code + ")");
        }

        // ---- portão de PIN ----

        // SPEC-0023 FR-7: selecionar, criar, excluir e trocar de slot só na seleção e com o PIN resolvido.
        // Uma operação por vez (plan 4.5): com um pedido pendente, nenhuma outra começa.
        private bool SelectionUnlocked(string command)
        {
            if (State != FlowState.CharSelection) { Reject(command); return false; }
            if (Character.PinGate != PinGate.Passed)
            {
                NetLog.Warn(command + " ignored while the PIN gate is " + Character.PinGate);
                return false;
            }
            if (Character.Pending == CharacterRequest.None) return true;
            NetLog.Warn(command + " ignored while " + Character.Pending + " is pending");
            return false;
        }

        private bool AtPinStep(string command, PinGate step)
        {
            if (State != FlowState.CharSelection) { Reject(command); return false; }
            if (Character.PinGate == step) return true;
            NetLog.Warn(command + " ignored while the PIN gate is " + Character.PinGate);
            return false;
        }

        // O conteúdo nunca vai para log (FR-3).
        private static bool TryPinField(string command, ReadOnlySpan<char> positions, out FixedString32Bytes field)
        {
            bool valid = TryDigits(positions, 4, out field);
            if (!valid) NetLog.Warn(command + " ignored: 4 button positions expected");
            return valid;
        }

        private static bool TryDigits(ReadOnlySpan<char> text, int length, out FixedString32Bytes field)
        {
            field = default;
            bool valid = text.Length == length;
            for (int i = 0; valid && i < text.Length; i++)
            {
                char c = text[i];
                valid = c >= '0' && c <= '9';
                if (valid) field.Add((byte)c);
            }
            return valid;
        }

        // ---- state, managers, deadlines ----

        private void BeginConnecting(FlowState waitingState)
        {
            _connectionUp = false;
            StartDeadline(_settings.ConnectSeconds);
            SetState(waitingState);
        }

        private void BeginWaitingForReply(FlowState waitingState)
        {
            StartDeadline(_settings.ReplySeconds);
            SetState(waitingState);
        }

        // Makes 'manager' the active one: leaves the previous one first. Called BEFORE its connection opens, so no packet is missed.
        private void Activate(IServerManager manager, ConnectionRole role)
        {
            DeactivateManager();
            _active = manager;
            _activeRole = role;
            manager.Enter();
        }

        private void DeactivateManager()
        {
            IServerManager manager = _active;
            _active = null;
            manager?.Exit();
        }

        private void TimeOut()
        {
            FailureCode code = _connectionUp ? FailureCode.ReplyTimeout : FailureCode.ConnectTimeout;
            string message = _connectionUp ? "The server did not reply in time" : "The connection was not established in time";
            _client.Disconnect();
            DeactivateManager();
            ClearDeadline();
            Fail(code, message + " (" + State + ")");
        }

        // A sessão com o servidor atual acabou. No jogo vira Disconnected; antes disso, Failed. O manager é deixado antes da
        // troca de estado, para quem escuta StateChanged já poder chamar Reset e um novo login.
        private void EndSession(FailureCode code, string message, in ServerReason reason = default)
        {
            DeactivateManager();
            ClearDeadline();
            if (State != FlowState.InGame)
            {
                Fail(code, message, in reason);
                return;
            }
            // A falha é preenchida antes da troca de estado, para quem escuta StateChanged (SPEC-0023 FR-18).
            Failure = new FlowFailure(code, message, in reason);
            NetLog.Warn("Flow disconnected in " + State + ": " + Failure.Value);
            SetState(FlowState.Disconnected);
        }

        private void Fail(FailureCode code, string message, in ServerReason reason = default)
        {
            Failure = new FlowFailure(code, message, in reason);
            NetLog.Warn("Flow failed in " + State + ": " + Failure.Value);
            SetState(FlowState.Failed);
        }

        private void StartDeadline(float seconds)
        {
            _hasDeadline = true;
            _deadlineAt = _clock.NowMs + (long)(seconds * 1000f);
        }

        private void ClearDeadline() => _hasDeadline = false;

        private void SetState(FlowState next)
        {
            if (State == next) return;
            FlowState previous = State;
            State = next;
            if (next != FlowState.ConnectingToChar) ReturningToCharacters = false;     // vale só até chegar à seleção ou falhar
            NetLog.Info("Flow " + previous + " -> " + next);
            try { StateChanged?.Invoke(next); }
            catch (Exception e) { NetLog.HandlerError(e); }          // a UI handler must not break the flow
        }

        private void Reject(string command) => NetLog.Warn(command + " ignored in state " + State);
    }
}
