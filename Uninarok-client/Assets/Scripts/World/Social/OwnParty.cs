using System;
using System.Collections.Generic;
using Uninarok.ClientData;
using Uninarok.Map;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.World.Chat;
using UnityEngine;

namespace Uninarok.World
{
    /// <summary>
    /// O grupo do personagem próprio (SPEC-0031 FR-2 a FR-7; plano §4.2). O estado só muda com a resposta do servidor. Sem
    /// cena. Thread principal.
    /// </summary>
    public sealed class OwnParty
    {
        const int MaxNameLength = PARTY_CREATE.NameBytes - 1;

        // Ids da msgstringtable (linha a partir de 0).
        const int LeftMessage = 84, OptionsRefusedMessage = 373;
        // 0x0105 result 2 e 3 ("cannot leave/expel party on this map" no clif.cpp): MSI_PREVENT_PARTY_LEAVE e _EXPEL.
        const int CannotLeaveMessage = 1872, CannotExpelMessage = 1873;

        const uint ExpEven = 1, ExpRefused = 2;

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly NetworkFlow _flow;
        readonly List<PartyMember> _members = new List<PartyMember>();
        string _name = string.Empty;

        readonly PacketHandler<PARTY_CREATE_ACK> _onCreateAck;
        readonly PacketHandler<PARTY_LIST> _onList;
        readonly PacketHandler<PARTY_MEMBER> _onMember;
        readonly PacketHandler<PARTY_INVITE> _onInvite;
        readonly PacketHandler<PARTY_INVITE_ACK> _onInviteAck;
        readonly PacketHandler<PARTY_MEMBER_LEFT> _onMemberLeft;
        readonly PacketHandler<PARTY_EXP_OPTION> _onExpOption;
        readonly PacketHandler<PARTY_OPTIONS> _onOptions;
        readonly PacketHandler<PARTY_HP> _onHp;
        readonly PacketHandler<PARTY_LEADER> _onLeader;
        readonly PacketHandler<PARTY_MEMBER_JOB_LEVEL> _onJobLevel;
        readonly PacketHandler<PARTY_MEMBER_DEAD> _onDead;

        internal OwnParty(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));

            _onCreateAck = OnCreateAck;
            _onList = OnList;
            _onMember = OnMember;
            _onInvite = OnInvite;
            _onInviteAck = OnInviteAck;
            _onMemberLeft = OnMemberLeft;
            _onExpOption = OnExpOption;
            _onOptions = OnOptions;
            _onHp = OnHp;
            _onLeader = OnLeader;
            _onJobLevel = OnJobLevel;
            _onDead = OnDead;
        }

        /// <summary>Muda a cada mudança do grupo ou de um membro: a vista só redesenha então.</summary>
        public int Version { get; private set; }

        public bool InParty => _members.Count > 0;

        /// <summary>"" fora de um grupo.</summary>
        public string Name => _name;

        public IReadOnlyList<PartyMember> Members => _members;

        public bool IsLeader => TryGetMember(_flow.Context.AccountId, out var own) && own.Leader;

        public PartyExp Exp { get; private set; }

        public bool ItemPickupShared { get; private set; }

        public bool ItemShareShared { get; private set; }

        /// <summary>Convite recebido: id e nome do grupo.</summary>
        public event Action<uint, string> Invited;

        // ---- pedidos ----

        public bool Create(string name, bool pickupShared, bool shareShared)
        {
            name = Clean(name);
            return name.Length > 0 && Send(new PARTY_CREATE(name, Flag(pickupShared), Flag(shareShared)));
        }

        public bool Invite(string name)
        {
            name = Clean(name);
            return name.Length > 0 && Send(new PARTY_INVITE_BY_NAME(name));
        }

        public bool ReplyInvite(uint partyId, bool accept) => Send(new PARTY_INVITE_REPLY(partyId, Flag(accept)));

        public bool Leave() => Send(new PARTY_LEAVE());

        public bool Expel(PartyMember member) => member != null && Send(new PARTY_EXPEL(member.AccountId, member.Name));

        public bool PassLeadership(PartyMember member) => member != null && Send(new PARTY_PASS_LEADERSHIP(member.AccountId));

        public bool ChangeOptions(PartyExp exp, bool pickupShared, bool shareShared) =>
            Send(new PARTY_CHANGE_OPTIONS((uint)exp, Flag(pickupShared), Flag(shareShared)));

        public bool TryGetMember(uint accountId, out PartyMember member)
        {
            foreach (var m in _members)
            {
                if (m.AccountId != accountId) continue;
                member = m;
                return true;
            }

            member = null;
            return false;
        }

        static string Clean(string name)
        {
            name = name?.Trim() ?? string.Empty;
            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength) : name;
        }

        static byte Flag(bool value) => value ? (byte)1 : (byte)0;

        bool Send<T>(in T packet) where T : struct, IOutgoingPacket => _flow.State == FlowState.InGame && _client.Send(packet);

        // ---- ciclo de vida ----

        internal void Register(Subscriptions subscriptions)
        {
            subscriptions.Add(_onCreateAck);
            subscriptions.Add(_onList);
            subscriptions.Add(_onMember);
            subscriptions.Add(_onInvite);
            subscriptions.Add(_onInviteAck);
            subscriptions.Add(_onMemberLeft);
            subscriptions.Add(_onExpOption);
            subscriptions.Add(_onOptions);
            subscriptions.Add(_onHp);
            subscriptions.Add(_onLeader);
            subscriptions.Add(_onJobLevel);
            subscriptions.Add(_onDead);
        }

        /// <summary>Outro personagem ou login. A troca de mapa não passa por aqui (plano §5).</summary>
        internal void Reset()
        {
            _members.Clear();
            _name = string.Empty;
            Exp = PartyExp.Each;
            ItemPickupShared = false;
            ItemShareShared = false;
            Version++;
        }

        // ---- lista e membros (FR-4) ----

        // Substitui a lista; quem continua (AID + CID) é o mesmo objeto, com o HP e a classe que tinha.
        void OnList(in PARTY_LIST p)
        {
            var previous = _members.ToArray();
            _members.Clear();
            _name = p.PartyName;
            foreach (var entry in p.Members)
            {
                // A classe do 0x0AE5 pode estar velha: só vale para quem ainda não estava na lista (FR-18).
                var member = Find(previous, entry.AccountId, entry.CharId)
                             ?? new PartyMember { AccountId = entry.AccountId, CharId = entry.CharId, Job = entry.Class };
                member.Level = entry.Level;
                Set(member, entry.Name, entry.Map, entry.Leader, entry.Online);
                _members.Add(member);
            }

            Version++;
        }

        // Pode chegar antes do primeiro 0x0AE5; vem também quando as regras de item mudam.
        void OnMember(in PARTY_MEMBER p)
        {
            var member = Find(_members, p.AccountId, p.CharId);
            if (member == null) _members.Add(member = new PartyMember { AccountId = p.AccountId, CharId = p.CharId });
            _name = p.PartyName;
            member.Job = p.Class;
            member.Level = p.Level;
            Set(member, p.Name, p.Map, p.Leader, p.Online);
            ItemPickupShared = p.SharePickup;
            ItemShareShared = p.ShareLoot;
            Version++;
        }

        static PartyMember Find(IReadOnlyList<PartyMember> members, uint accountId, uint charId)
        {
            foreach (var m in members)
                if (m.AccountId == accountId && m.CharId == charId) return m;
            return null;
        }

        static void Set(PartyMember member, string name, string map, bool leader, bool online)
        {
            member.Name = name;
            member.Map = MapSceneKeys.MapName(map);
            member.Leader = leader;
            member.Online = online;
            if (online) return;
            member.Hp = member.MaxHp = 0;
            member.Dead = false;
        }

        void OnHp(in PARTY_HP p)
        {
            if (!TryGetMember(p.AccountId, out var member)) return;
            bool dead = p.Hp == 0;
            if (member.Hp == p.Hp && member.MaxHp == p.MaxHp && member.Dead == dead) return;
            member.Hp = p.Hp;
            member.MaxHp = p.MaxHp;
            member.Dead = dead;
            Version++;
        }

        void OnJobLevel(in PARTY_MEMBER_JOB_LEVEL p)
        {
            if (!TryGetMember(p.AccountId, out var member) || (member.Job == p.Class && member.Level == p.Level)) return;
            member.Job = p.Class;
            member.Level = p.Level;
            Version++;
        }

        void OnDead(in PARTY_MEMBER_DEAD p)
        {
            if (!TryGetMember(p.AccountId, out var member) || member.Dead == p.Dead) return;
            member.Dead = p.Dead;
            Version++;
        }

        // ---- criação e convite (FR-2, FR-3) ----

        void OnCreateAck(in PARTY_CREATE_ACK p)
        {
            switch (p.Result)
            {
                case 0: AddLine(ChatKind.Notice, 77); break;
                case 1: AddLine(ChatKind.Error, 78); break; // nome em uso
                case 2: AddLine(ChatKind.Error, 79); break;
                default: WarnUnknown("0x00FA", p.Result); break;
            }
        }

        void OnInvite(in PARTY_INVITE p) => Invited?.Invoke(p.PartyId, p.PartyName);

        void OnInviteAck(in PARTY_INVITE_ACK p)
        {
            int id;
            switch (p.Result)
            {
                case 0: id = 80; break;
                case 1: id = 81; break;
                case 2: id = 82; break;
                case 3: id = 83; break;
                case 4: id = 608; break;
                case 5: id = 1324; break;
                case 7: id = 71; break;
                case 8: id = 1388; break; // leva o nome
                case 9: id = 1871; break;
                default: WarnUnknown("0x02C5", p.Result); return;
            }

            AddLine(p.Result == 2 ? ChatKind.Notice : ChatKind.Error, id, p.Name);
        }

        // ---- saída e liderança (FR-6) ----

        void OnMemberLeft(in PARTY_MEMBER_LEFT p)
        {
            switch (p.Result)
            {
                case 0:
                case 1: Remove(p.AccountId, p.Name); break;
                case 2: AddLine(ChatKind.Error, CannotLeaveMessage); break;
                case 3: AddLine(ChatKind.Error, CannotExpelMessage); break;
                default: WarnUnknown("0x0105", p.Result); break;
            }
        }

        void Remove(uint accountId, string name)
        {
            if (accountId == _flow.Context.AccountId && name == _session.OwnName)
            {
                Reset();
                AddLine(ChatKind.Notice, LeftMessage);
                return;
            }

            for (int i = 0; i < _members.Count; i++)
            {
                if (_members[i].AccountId != accountId || _members[i].Name != name) continue;
                _members.RemoveAt(i);
                Version++;
                return;
            }
        }

        void OnLeader(in PARTY_LEADER p)
        {
            foreach (var member in _members) member.Leader = member.AccountId == p.NewAccountId;
            Version++;
        }

        // ---- opções (FR-7) ----

        void OnExpOption(in PARTY_EXP_OPTION p) => SetExp(p.Exp);

        // Recusado (exp 2): o servidor volta a divisão para "cada um".
        void OnOptions(in PARTY_OPTIONS p)
        {
            ItemPickupShared = p.SharePickup;
            ItemShareShared = p.ShareLoot;
            SetExp(p.Exp);
            if (p.Exp == ExpRefused) AddLine(ChatKind.Error, OptionsRefusedMessage);
        }

        void SetExp(uint exp)
        {
            Exp = exp == ExpEven ? PartyExp.Even : PartyExp.Each;
            Version++;
        }

        // ---- chat ----

        void AddLine(ChatKind kind, int messageId, string argument = null) =>
            _session.Chat.AddSystemLine(kind, ClientText.Format(_session.Chat.TableText(messageId), argument));

        static void WarnUnknown(string packet, int result) =>
            Debug.LogWarning($"[World] {packet}: unknown party result {result}, no chat line.");
    }
}
