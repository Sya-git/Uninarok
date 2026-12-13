using System;
using System.Collections.Generic;
using Unity.Collections;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.World
{
    /// <summary>O que o servidor disse do nome de uma unidade (SPEC-0021 FR-7, FR-8; PLAN-0021 4.6).</summary>
    public sealed class UnitName
    {
        public string Name, Party, Guild, Position;
        public int TitleId;

        /// <summary>Muda a cada resposta que altera a entrada; nunca repete um valor antigo.</summary>
        public int Version { get; internal set; }
    }

    /// <summary>
    /// Cache dos nomes das unidades do mapa (<c>WorldSession.Names</c>; SPEC-0021 FR-7, FR-8, FR-10; PLAN-0021 4.6, D13).
    /// Só guarda o nome de quem está no modelo, amarrado ao slot e à geração dele. <see cref="Request"/> e
    /// <see cref="TryGet"/> não alocam para um id já conhecido. Thread principal.
    /// </summary>
    public sealed class UnitNames
    {
        const long RequestIntervalMs = 1000;

        sealed class Entry
        {
            public bool Asked;
            public long AskedAtMs;
            // Nulo até a primeira resposta. Slot e Generation: a unidade a que o dado pertence.
            public UnitName Data;
            public int Slot, Generation;
            // O dado como veio no pacote, para comparar sem alocar quando o servidor o reenvia.
            public FixedString128Bytes Name, Party, Guild, Position;
        }

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly Dictionary<uint, Entry> _entries = new Dictionary<uint, Entry>();
        readonly List<uint> _gone = new List<uint>();
        readonly PacketHandler<UNIT_NAME_ACK> _onName;
        readonly PacketHandler<UNIT_NAME_ACK_NPC> _onNpcName;
        int _version; // Reset não zera: a vista compara (id, versão)

        internal UnitNames(WorldSession session, INetworkClient client)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _onName = OnName;
            _onNpcName = OnNpcName;
        }

        /// <summary>Ids com pedido ou nome guardado.</summary>
        internal int CachedCount => _entries.Count;

        internal void Register(Subscriptions subscriptions)
        {
            subscriptions.Add(_onName);
            subscriptions.Add(_onNpcName);
        }

        /// <summary>Esquece todos os nomes e pedidos.</summary>
        public void Reset() => _entries.Clear();

        /// <summary>
        /// Pede o nome ao servidor, no máximo 1 vez por segundo por id. Fora do jogo ou para um id que não está no mapa, nada
        /// é enviado.
        /// </summary>
        public void Request(uint id)
        {
            var model = _session.Model;
            if (model == null || !_session.InGame || !model.TryGetSlot(id, out _)) return;
            long now = _session.Clock.LocalNowMs;
            bool known = _entries.TryGetValue(id, out var entry);
            if (known && entry.Asked && now - entry.AskedAtMs < RequestIntervalMs) return;
            if (!_client.Send(new REQUEST_UNIT_NAME(id))) return;
            if (!known) entry = Add(model, id);
            entry.Asked = true;
            entry.AskedAtMs = now;
        }

        /// <summary>O nome em cache, só se o slot da unidade ainda é o mesmo e da mesma geração.</summary>
        public bool TryGet(uint id, out UnitName name)
        {
            name = null;
            var model = _session.Model;
            if (model == null || !_entries.TryGetValue(id, out var entry) || entry.Data == null) return false;
            if (!model.TryGetSlot(id, out int slot) || !Owns(model, entry, slot)) return false;
            name = entry.Data;
            return true;
        }

        void OnName(in UNIT_NAME_ACK p) => Store(p.UnitId, p.Name, p.Party, p.Guild, p.Position, p.TitleId);

        void OnNpcName(in UNIT_NAME_ACK_NPC p) => Store(p.UnitId, p.Name, default, default, default, 0);

        // Resposta a um pedido ou envio do servidor. De quem não está no mapa é descartada: não haveria geração a que amarrar.
        void Store(uint id, in FixedString128Bytes name, in FixedString128Bytes party, in FixedString128Bytes guild,
                   in FixedString128Bytes position, int titleId)
        {
            var model = _session.Model;
            if (model == null || !model.TryGetSlot(id, out int slot)) return;
            if (!_entries.TryGetValue(id, out var entry)) entry = Add(model, id);

            var data = entry.Data;
            if (data != null && Owns(model, entry, slot) && data.TitleId == titleId && entry.Name.Equals(name)
                && entry.Party.Equals(party) && entry.Guild.Equals(guild) && entry.Position.Equals(position)) return;

            if (data == null) entry.Data = data = new UnitName();
            entry.Slot = slot;
            entry.Generation = model[slot].Generation;
            entry.Name = name;
            entry.Party = party;
            entry.Guild = guild;
            entry.Position = position;
            data.Name = name.ToString();
            data.Party = party.ToString();
            data.Guild = guild.ToString();
            data.Position = position.ToString();
            data.TitleId = titleId;
            data.Version = ++_version;
        }

        // A geração conta por slot: sozinha ela se repete entre slots (D13).
        static bool Owns(WorldModel model, Entry entry, int slot) =>
            entry.Slot == slot && entry.Generation == model[slot].Generation;

        // Quem já saiu do mapa só é varrido quando o cache passa do dobro do que o modelo comporta.
        Entry Add(WorldModel model, uint id)
        {
            if (_entries.Count >= model.Capacity * 2)
            {
                foreach (var pair in _entries)
                    if (!model.TryGetSlot(pair.Key, out _)) _gone.Add(pair.Key);
                for (int i = 0; i < _gone.Count; i++) _entries.Remove(_gone[i]);
                _gone.Clear();
            }
            var entry = new Entry();
            _entries.Add(id, entry);
            return entry;
        }
    }
}
