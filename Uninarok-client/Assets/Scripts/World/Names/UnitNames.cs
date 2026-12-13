using System;
using Uninarok.Networking.Client;

namespace Uninarok.World
{
    /// <summary>O que o servidor disse do nome de uma unidade (SPEC-0021 FR-7, FR-8; PLAN-0021 4.6).</summary>
    public sealed class UnitName
    {
        public string Name, Party, Guild, Position;
        public int TitleId;

        /// <summary>Muda a cada resposta que altera a entrada.</summary>
        public int Version { get; internal set; }
    }

    /// <summary>
    /// Cache dos nomes das unidades do mapa (<c>WorldSession.Names</c>; SPEC-0021 FR-7, FR-8, FR-10; PLAN-0021 4.6).
    /// Stub: a implementação é da T4.6. Thread principal.
    /// </summary>
    public sealed class UnitNames
    {
        readonly WorldSession _session;
        readonly INetworkClient _client;

        internal UnitNames(WorldSession session, INetworkClient client)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        internal void Register(Subscriptions subscriptions) { }

        /// <summary>Esquece todos os nomes e pedidos.</summary>
        public void Reset() { }

        /// <summary>Pede o nome ao servidor, no máximo 1 vez por segundo por id.</summary>
        public void Request(uint id) { }

        /// <summary>O nome em cache, só se o slot da unidade ainda é da mesma geração.</summary>
        public bool TryGet(uint id, out UnitName name)
        {
            name = null;
            return false;
        }
    }
}
