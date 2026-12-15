using System;
using System.Collections.Generic;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.World.Chat
{
    /// <summary>A placa de uma sala (SPEC-0022 FR-24). Atualizada no lugar; <see cref="OwnChatRooms.Version"/> avisa.</summary>
    public sealed class RoomInfo
    {
        /// <summary>0 na sala recém-criada: o servidor só o manda ao criador num <c>0x00DF</c>.</summary>
        public uint ChatId;
        /// <summary>Unidade do dono; 0 quando não se sabe (a liderança passou a outro membro).</summary>
        public uint OwnerId;
        public ushort Limit, Users;
        /// <summary>0 privada, 1 pública, 2 sala de espera de NPC, 3 zona PK.</summary>
        public byte Type;
        public string Title;
    }

    /// <summary>A sala em que o personagem está (SPEC-0022 FR-26).</summary>
    public sealed class RoomSession
    {
        public RoomInfo Info;
        public IReadOnlyList<(string Name, bool Owner)> Members;
        public bool IsOwner;
    }

    /// <summary>
    /// As salas de chat (<c>WorldSession.Rooms</c>; SPEC-0022 FR-23 a FR-28, FR-37; plano §4.3): as placas à vista, a sala
    /// em que se está e os pedidos. O estado só muda com a resposta do servidor. Enquanto há sala, o personagem fica travado
    /// (<see cref="ActionLock.ChatRoom"/>). Sem cena. Thread principal.
    /// </summary>
    public sealed class OwnChatRooms
    {
        const byte Private = 0, Public = 1;
        const int MinLimit = 2, MaxLimit = 20;
        // Tetos contra um servidor hostil: o real tem até 20 membros por sala de jogador e 128 por sala de NPC.
        const int MaxMembers = 256, MaxPlates = 1024;

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly NetworkFlow _flow;

        readonly Dictionary<uint, RoomInfo> _plates = new Dictionary<uint, RoomInfo>();
        readonly List<(string Name, bool Owner)> _members = new List<(string, bool)>();
        // Reaproveitada pelo UnitGone, que roda a cada unidade que sai da vista.
        readonly List<uint> _gone = new List<uint>();
        // Os dados do último pedido de criação, à espera do 0x00D6 (que não traz nada deles).
        RoomInfo _creating;

        readonly PacketHandler<ROOM_ENTRY> _onEntry;
        readonly PacketHandler<ROOM_REMOVE> _onRemove;
        readonly PacketHandler<ROOM_CHANGE> _onChange;
        readonly PacketHandler<ROOM_CREATE_ACK> _onCreateAck;
        readonly PacketHandler<ROOM_JOIN_REFUSED> _onRefused;
        readonly PacketHandler<ROOM_JOINED> _onJoined;
        readonly PacketHandler<ROOM_MEMBER_ENTRY> _onMemberEntry;
        readonly PacketHandler<ROOM_MEMBER_EXIT> _onMemberExit;
        readonly PacketHandler<ROOM_ROLE_CHANGE> _onRole;

        internal OwnChatRooms(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));

            _onEntry = OnEntry;
            _onRemove = OnRemove;
            _onChange = OnChange;
            _onCreateAck = OnCreateAck;
            _onRefused = OnRefused;
            _onJoined = OnJoined;
            _onMemberEntry = OnMemberEntry;
            _onMemberExit = OnMemberExit;
            _onRole = OnRole;
        }

        /// <summary>As placas por <c>ChatId</c>. A da sala atual é o mesmo objeto de <c>Current.Info</c>.</summary>
        public IReadOnlyDictionary<uint, RoomInfo> Plates => _plates;

        /// <summary>A sala em que se está; null fora de uma.</summary>
        public RoomSession Current { get; private set; }

        /// <summary>Muda a cada mudança de placa, sala ou membro: a vista só redesenha então.</summary>
        public int Version { get; private set; }

        /// <summary>Outra pessoa entrou na sala (FR-37); a lista recebida ao entrar não conta.</summary>
        public event Action MemberEntered;

        // ---- pedidos ----

        /// <summary>Pede a criação (FR-23). Falso: fora dos limites, já numa sala ou fora do jogo; nada é enviado.</summary>
        public bool Create(string title, int limit, bool isPublic, string password)
        {
            password = password ?? string.Empty;
            if (Current != null || !Valid(title, limit, password)) return false;
            byte type = isPublic ? Public : Private;
            if (!Send(new ROOM_CREATE((ushort)limit, type, password, title))) return false;
            _creating = new RoomInfo { Limit = (ushort)limit, Users = 1, Type = type, Title = title };
            return true;
        }

        /// <summary>Pede para entrar (FR-25).</summary>
        public bool Join(uint chatId, string password)
        {
            password = password ?? string.Empty;
            if (Current != null || password.Length > ROOM_CREATE.PasswordBytes) return false;
            return Send(new ROOM_JOIN(chatId, password));
        }

        /// <summary>O dono muda a sala (FR-27).</summary>
        public bool Change(string title, int limit, bool isPublic, string password)
        {
            password = password ?? string.Empty;
            if (Current == null || !Current.IsOwner || !Valid(title, limit, password)) return false;
            return Send(new ROOM_CHANGE_REQUEST((ushort)limit, isPublic ? Public : Private, password, title));
        }

        /// <summary>O dono passa a liderança a um membro (FR-27).</summary>
        public bool PassOwner(string name) => OwnerActionOn(name) && Send(new ROOM_OWNER_REQUEST(name));

        /// <summary>O dono expulsa um membro (FR-27).</summary>
        public bool Kick(string name) => OwnerActionOn(name) && Send(new ROOM_KICK(name));

        /// <summary>Pede para sair (FR-28). A sala só acaba com o <c>0x00DD</c> do próprio nome.</summary>
        public bool Leave() => Current != null && Send(new ROOM_LEAVE());

        static bool Valid(string title, int limit, string password) =>
            !string.IsNullOrEmpty(title) && title.Length <= ROOM_CREATE.MaxTitle
            && limit >= MinLimit && limit <= MaxLimit
            && password.Length <= ROOM_CREATE.PasswordBytes;

        // Só o dono, e sobre outro membro: o servidor deixaria o dono expulsar a si mesmo, e ele não voltaria.
        bool OwnerActionOn(string name)
        {
            if (Current == null || !Current.IsOwner || name == OwnName()) return false;
            return IndexOf(name) >= 0;
        }

        bool Send<T>(in T packet) where T : struct, IOutgoingPacket => _flow.State == FlowState.InGame && _client.Send(packet);

        // ---- ciclo de vida ----

        internal void Register(Subscriptions subscriptions)
        {
            subscriptions.Add(_onEntry);
            subscriptions.Add(_onRemove);
            subscriptions.Add(_onChange);
            subscriptions.Add(_onCreateAck);
            subscriptions.Add(_onRefused);
            subscriptions.Add(_onJoined);
            subscriptions.Add(_onMemberEntry);
            subscriptions.Add(_onMemberExit);
            subscriptions.Add(_onRole);
        }

        /// <summary>O mapa ficou para trás: as placas e a sala dele não valem mais, e a trava solta.</summary>
        internal void ClearMap()
        {
            _creating = null;
            if (_plates.Count > 0)
            {
                _plates.Clear();
                Version++;
            }
            LeaveCurrent();
        }

        internal void Reset() => ClearMap();

        // ---- placas (FR-24) ----

        void OnEntry(in ROOM_ENTRY p)
        {
            if (!_plates.TryGetValue(p.ChatId, out var info))
            {
                if (_plates.Count >= MaxPlates) return;
                info = Current != null && Current.Info.ChatId == p.ChatId ? Current.Info : new RoomInfo();
                _plates.Add(p.ChatId, info);
            }
            Fill(info, p.OwnerId, p.ChatId, p.Limit, p.Users, p.Type, p.Title);
        }

        void OnRemove(in ROOM_REMOVE p)
        {
            if (_plates.Remove(p.ChatId)) Version++;
        }

        /// <summary>As placas daquele dono não valem mais (D16); a sala em que se está continua.</summary>
        internal void UnitGone(uint unitId)
        {
            _gone.Clear();
            foreach (var plate in _plates)
                if (plate.Value.OwnerId == unitId) _gone.Add(plate.Key);
            if (_gone.Count == 0) return;
            foreach (uint chatId in _gone) _plates.Remove(chatId);
            Version++;
        }

        // O 0x00DF vai só a quem está na sala.
        void OnChange(in ROOM_CHANGE p)
        {
            if (Current != null)
            {
                Fill(Current.Info, p.OwnerId, p.ChatId, p.Limit, p.Users, p.Type, p.Title);
                if (_plates.ContainsKey(p.ChatId)) _plates[p.ChatId] = Current.Info;
            }
            else if (_plates.TryGetValue(p.ChatId, out var info))
                Fill(info, p.OwnerId, p.ChatId, p.Limit, p.Users, p.Type, p.Title);
        }

        void Fill(RoomInfo info, uint ownerId, uint chatId, ushort limit, ushort users, byte type, string title)
        {
            info.OwnerId = ownerId;
            info.ChatId = chatId;
            info.Limit = limit;
            info.Users = users;
            info.Type = type;
            info.Title = title;
            Version++;
        }

        // ---- criar e entrar (FR-23, FR-25) ----

        // H3: o 0x00D7 da sala não chega a quem a cria; a sala é o que se pediu, com o próprio como dono.
        void OnCreateAck(in ROOM_CREATE_ACK p)
        {
            var info = _creating;
            _creating = null;
            if (p.Result != 0)
            {
                Say(ChatKind.Error, Text(p.Result == 2 ? ChatMessageIds.RoomSameTitle : ChatMessageIds.RoomLimitExceeded));
                return;
            }
            if (info == null) return; // o pedido ficou no mapa anterior

            info.OwnerId = _flow.Context.AccountId;
            _members.Clear();
            _members.Add((OwnName(), true));
            Enter(info);
        }

        // Os motivos sem linha própria na tabela do cliente são texto do cliente.
        void OnRefused(in ROOM_JOIN_REFUSED p)
        {
            string reason = p.Result switch
            {
                0 => Text(ChatMessageIds.RoomFull),
                1 => "Senha da sala incorreta.",
                2 => Text(ChatMessageIds.RoomKicked),
                3 => null, // sucesso, sem mensagem
                4 => Text(ChatMessageIds.NotEnoughZeny),
                5 => "Seu nível é baixo demais para entrar nesta sala.",
                6 => "Seu nível é alto demais para entrar nesta sala.",
                7 => "Sua classe não pode entrar nesta sala.",
                _ => $"Entrada na sala recusada ({p.Result}).",
            };
            if (reason != null) Say(ChatKind.Error, reason);
        }

        void OnJoined(in ROOM_JOINED p)
        {
            _creating = null; // já numa sala: o servidor não cria outra
            _members.Clear();
            for (int i = 0; i < p.Members.Length && i < MaxMembers; i++) _members.Add((p.Members[i].Name, p.Members[i].Owner));
            if (!_plates.TryGetValue(p.ChatId, out var info)) info = new RoomInfo { ChatId = p.ChatId, Title = string.Empty };
            info.Users = (ushort)_members.Count;
            Enter(info);
        }

        // ---- dentro da sala (FR-26, FR-27, FR-37) ----

        void OnMemberEntry(in ROOM_MEMBER_ENTRY p)
        {
            if (Current == null || _members.Count >= MaxMembers) return;
            _members.Add((p.Name, false));
            Changed();
            if (p.Name == OwnName()) return;
            _session.Chat.AddRoomNotice(ClientText.Format(Text(ChatMessageIds.RoomEntered), p.Name));
            MemberEntered?.Invoke();
        }

        void OnMemberExit(in ROOM_MEMBER_EXIT p)
        {
            if (Current == null) return;
            if (p.Name == OwnName())
            {
                LeaveCurrent();
                if (p.Kicked) Say(ChatKind.Notice, Text(ChatMessageIds.RoomKicked));
                return;
            }

            // Do fim para o começo: numa sala de NPC o primeiro é o NPC, que pode ter o nome de um jogador.
            int i = _members.Count - 1;
            while (i >= 0 && _members[i].Name != p.Name) i--;
            if (i < 0) return;
            _members.RemoveAt(i);
            Changed();
            _session.Chat.AddRoomNotice(
                ClientText.Format(Text(p.Kicked ? ChatMessageIds.RoomMemberKicked : ChatMessageIds.RoomLeft), p.Name));
        }

        // O servidor manda em pares; só um é o dono. Sobre quem já saiu, nada muda.
        void OnRole(in ROOM_ROLE_CHANGE p)
        {
            if (Current == null) return;
            int i = IndexOf(p.Name);
            if (i < 0) return;
            if (p.Owner)
            {
                for (int k = 0; k < _members.Count; k++) _members[k] = (_members[k].Name, k == i);
                // Só o ID do próprio é conhecido: os membros vêm por nome.
                Current.Info.OwnerId = p.Name == OwnName() ? _flow.Context.AccountId : 0;
            }
            else _members[i] = (p.Name, false);
            Changed();
        }

        // ---- estado ----

        void Enter(RoomInfo info)
        {
            Current = new RoomSession { Info = info, Members = _members };
            _session.Own.SetLock(ActionLock.ChatRoom, true);
            Changed();
        }

        void LeaveCurrent()
        {
            if (Current == null) return;
            Current = null;
            _members.Clear();
            _session.Own.SetLock(ActionLock.ChatRoom, false);
            Version++;
        }

        // Os membros mudaram: ocupação e liderança acompanham.
        void Changed()
        {
            // Pelo número de membros: em sala de NPC, o 0x00DC e o 0x00DD não contam o NPC.
            Current.Info.Users = (ushort)_members.Count;
            string own = OwnName();
            bool owner = false;
            foreach (var member in _members)
                if (member.Owner && member.Name == own) owner = true;
            Current.IsOwner = owner;
            Version++;
        }

        int IndexOf(string name)
        {
            for (int i = 0; i < _members.Count; i++)
                if (_members[i].Name == name) return i;
            return -1;
        }

        string OwnName()
        {
            foreach (var c in _flow.Context.Characters)
                if (c.CharId == _flow.Context.CharacterId) return c.Name.ToString();
            return string.Empty;
        }

        // ---- linhas do chat ----

        string Text(int id) => _session.Chat.TableText(id);

        void Say(ChatKind kind, string text) => _session.Chat.AddSystemLine(kind, text);
    }
}
