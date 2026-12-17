using System;
using Uninarok.Networking.Flow;

namespace Uninarok.World
{
    /// <summary>
    /// Sair, selecionar personagem e ressurreição no lugar do personagem próprio (SPEC-0024 FR-3, FR-4, FR-5, FR-7; PLAN-0024 4.2):
    /// a fachada do jogo para a interface. Os pedidos vão ao fluxo (que só os aceita em jogo); a recusa e o aceite de sair voltam
    /// pelos eventos. Thread principal.
    /// </summary>
    public sealed class OwnLeave
    {
        /// <summary>Cadeia de itens de ressurreição no lugar (PLAN-0024 4.2): 7621, 6293 e 6316; basta um.</summary>
        static readonly uint[] ResurrectItems = { 7621, 6293, 6316 };

        readonly WorldSession _session;
        readonly NetworkFlow _flow;

        internal OwnLeave(WorldSession session, NetworkFlow flow)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _flow.LeaveRefused += OnRefused;
            _flow.QuitAccepted += OnQuitAccepted;
        }

        /// <summary>O servidor recusou sair (FR-5): o jogo segue; quem mostra o aviso é a interface.</summary>
        public event Action Refused;

        /// <summary>O servidor aceitou fechar o jogo (FR-4); quem fecha o aplicativo é a interface.</summary>
        public event Action QuitAccepted;

        /// <summary>Pede a volta à seleção de personagens (FR-3). Falso: nada foi enviado (fora de jogo).</summary>
        public bool RequestCharacterSelect() => _flow.RequestCharacterSelect();

        /// <summary>Pede para sair do jogo (FR-4). Falso: nada foi enviado.</summary>
        public bool RequestQuit() => _flow.RequestQuit();

        /// <summary>Morto (sem fingir) em jogo e com algum item da cadeia de ressurreição no inventário (FR-7).</summary>
        public bool CanResurrect => IsDead && HasResurrectItem();

        /// <summary>Pede a ressurreição no lugar (FR-7); falso: não pode ou nada foi enviado.</summary>
        public bool ResurrectInPlace() => CanResurrect && _flow.RequestStandingResurrection();

        bool IsDead
        {
            get
            {
                var model = _session.Model;
                return _flow.State == FlowState.InGame && model != null && model.TryGetSlot(model.OwnId, out int slot)
                       && model[slot].State == EntityState.Dead && !model[slot].Feigning;
            }
        }

        bool HasResurrectItem()
        {
            foreach (uint id in ResurrectItems)
                if (_session.Inventory.CountOf(id) > 0) return true;
            return false;
        }

        internal void Detach()
        {
            _flow.LeaveRefused -= OnRefused;
            _flow.QuitAccepted -= OnQuitAccepted;
        }

        void OnRefused() => Refused?.Invoke();

        void OnQuitAccepted() => QuitAccepted?.Invoke();
    }
}
