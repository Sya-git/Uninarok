#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using Unity.Collections;
using Uninarok.Networking.Client;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;

namespace Uninarok.Networking.Dev
{
    /// <summary>What <see cref="DevAutoLoginDriver"/> does at each step. Every field has an effect.</summary>
    public struct DevAutoLoginSettings
    {
        public int ServerIndex;
        public byte CharacterSlot;
        public CharacterDraft Draft;
        public int MaxLoginAttempts;
        /// <summary>Finish the map load at once, for runs with no world to load it (PLAN-0010 §7): the network probe.</summary>
        public bool CompleteMapLoadWithoutWorld;
    }

    /// <summary>
    /// Drives the flow for local testing (SPEC-0001 FR-15; plan 7.1): login, pick a server, create or pick a character,
    /// and, only where there is no world, finish the map load. Each action is issued once per state entry; a failed creation or a refused map entry is not
    /// retried in a loop; a failed login is retried only while attempts remain. Plain C# so it runs in tests with the real flow.
    /// SPEC-0023 FR-20 (PLAN-0023 4.14): enquanto <see cref="Driving"/>, não há telas de entrada; quando ele passa a
    /// <c>false</c>, o driver não age mais.
    /// </summary>
    public sealed class DevAutoLoginDriver : IDisposable
    {
        private readonly NetworkFlow _flow;
        private readonly DevAutoLoginSettings _settings;
        private readonly Func<DevCredentials?> _credentials;

        private FlowState? _actedFor;       // the state entry already handled
        private int _attempt;               // logins started so far
        private bool _createTried;          // one creation attempt per login
        private bool _selectTried;          // one character selection per login
        private bool _started;
        private bool _disposed;

        /// <summary>
        /// <c>true</c> do início do login até chegar ao jogo, falhar (sem mais tentativas, queda ou desistência) ou o PIN
        /// precisar ser digitado. Sem credenciais, nunca. Depois de <c>false</c> não volta a <c>true</c>: não há novo login.
        /// </summary>
        public bool Driving { get; private set; }

        public DevAutoLoginDriver(NetworkFlow flow, DevAutoLoginSettings settings, Func<DevCredentials?> credentials)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _settings = settings;
            _credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));

            _flow.StateChanged += OnStateChanged;
            _flow.Character.PinGateChanged += OnPinGateChanged;
            _flow.MapLoadRequested += OnMapLoadRequested;
        }

        /// <summary>Starts the first login. Does nothing (with a warning) when no credentials are set.</summary>
        public void Start()
        {
            if (_started || _disposed) return;
            _started = true;
            BeginLogin();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Driving = false;
            _flow.StateChanged -= OnStateChanged;
            _flow.Character.PinGateChanged -= OnPinGateChanged;
            _flow.MapLoadRequested -= OnMapLoadRequested;
        }

        private void BeginLogin()
        {
            DevCredentials? credentials = _credentials();
            if (credentials == null || !credentials.Value.IsValid)
            {
                Driving = false;
                NetLog.Warn("DevAutoLogin: no credentials set (EditorPrefs or " + DevCredentialsSource.FileName + "); doing nothing.");
                return;
            }

            _attempt++;
            _createTried = false;
            _selectTried = false;
            _actedFor = null;
            // Antes do StartLogin: uma falha dentro dele já encontra o driver conduzindo.
            Driving = _flow.State == FlowState.Idle;
            _flow.StartLogin(credentials.Value.User, credentials.Value.Password);
        }

        private void OnStateChanged(FlowState state)
        {
            if (_disposed) return;
            _actedFor = null;                                           // a new state entry: one action is allowed again
            if (!Driving) return;

            switch (state)
            {
                case FlowState.ServerSelection:
                    Act(state, () =>
                    {
                        _flow.SelectServer(_settings.ServerIndex);
                        if (_flow.State == FlowState.ServerSelection) Driving = false;     // recusado; o fluxo já avisou
                    });
                    break;

                case FlowState.CharSelection:
                    DecideInCharSelection();
                    break;

                case FlowState.InGame:
                case FlowState.Disconnected:
                    Driving = false;                                    // FR-20: depois de uma queda, sem novo login
                    break;

                case FlowState.Failed:
                    NetLog.Warn("DevAutoLogin: flow failed: " + _flow.Failure);
                    if (_attempt < _settings.MaxLoginAttempts)
                    {
                        Act(state, () =>
                        {
                            _flow.Reset();
                            BeginLogin();
                        });
                    }
                    else Driving = false;
                    break;
            }
        }

        private void OnPinGateChanged(PinGate gate, PinError error)
        {
            if (_disposed || !Driving) return;
            if (_flow.State == FlowState.CharSelection) DecideInCharSelection();   // the gate opens after the character list
        }

        private void OnMapLoadRequested()
        {
            if (_disposed || !_started || !_settings.CompleteMapLoadWithoutWorld) return;
            Act(FlowState.LoadingMap, () => _flow.MapLoaded());
        }

        private void DecideInCharSelection()
        {
            if (_actedFor == FlowState.CharSelection) return;

            PinGate gate = _flow.Character.PinGate;
            if (gate == PinGate.Waiting) return;                         // o estado do PIN ainda não chegou
            if (gate != PinGate.Passed)
            {
                GiveUp("PIN gate " + gate + " does not allow creating or selecting a character; the PIN has to be typed.");
                return;
            }

            if (_flow.Context.Characters.Count > 0)
            {
                if (_selectTried)
                {
                    GiveUp("the character selection was refused; not trying again.");
                    return;
                }
                _selectTried = true;
                Act(FlowState.CharSelection, () =>
                {
                    if (!_flow.SelectCharacter(_settings.CharacterSlot)) Driving = false;
                });
                return;
            }

            if (_createTried)
            {
                GiveUp("character creation failed (code " + _flow.Character.LastCreationFailure + "); not trying again.");
                return;
            }

            _createTried = true;
            Act(FlowState.CharSelection, () =>
            {
                CharacterDraft draft = _settings.Draft;
                if (!_flow.CreateCharacter(in draft)) Driving = false;
            });
        }

        // Desiste: daqui em diante as telas assumem.
        private void GiveUp(string reason)
        {
            NetLog.Warn("DevAutoLogin: " + reason);
            Driving = false;
        }

        // Marks the state entry as handled BEFORE acting: the action itself changes the state and may re-enter this class.
        private void Act(FlowState state, Action action)
        {
            if (_actedFor == state) return;
            _actedFor = state;
            action();
        }
    }
}
#endif
