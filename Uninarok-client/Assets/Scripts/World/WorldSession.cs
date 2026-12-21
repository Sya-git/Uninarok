using System;
using Uninarok.Map;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.World.Chat;

namespace Uninarok.World
{
    /// <summary>Um item que entrou no inventário (SPEC-0021 FR-13; PLAN-0021 4.8).</summary>
    public readonly struct ItemGain
    {
        public readonly uint ItemId;
        public readonly int Amount;
        public readonly bool Identified;
        public readonly byte Refine;

        public ItemGain(uint itemId, int amount, bool identified, byte refine)
        {
            ItemId = itemId;
            Amount = amount;
            Identified = identified;
            Refine = refine;
        }
    }

    /// <summary>
    /// Packets to the world model (SPEC-0010 FR-3 to FR-8, FR-15, FR-16; PLAN-0010 4.6): one handler per packet, each one model
    /// call. It owns the model of the current map and feeds the server clock. Handlers are subscribed while the flow is on a map
    /// server and do nothing while there is no model. No allocation in a handler. Main thread.
    /// </summary>
    public sealed class WorldSession : IDisposable
    {
        const byte ActSit = 2, ActStand = 3;
        const ushort VarSpeed = 0; // SP_SPEED
        const int DefaultSpeed = 150; // DEFAULT_WALK_SPEED

        readonly NetworkFlow _flow;
        readonly ServerClock _clock;
        readonly WorldSettings _settings;
        readonly Subscriptions _subscriptions;
        bool _disposed;

        // The own character between maps: what the server last said of it. Nothing before the first entry of a character.
        bool _entered;
        EntityLook _ownLook;
        UninarokDirection _ownFacing;
        short _ownSpeed;

        readonly PacketHandler<UNIT_STAND_ENTRY> _onStand;
        readonly PacketHandler<UNIT_NEW_ENTRY> _onNew;
        readonly PacketHandler<UNIT_MOVE_ENTRY> _onMoveEntry;
        readonly PacketHandler<UNIT_STATE_CHANGE> _onStateChange;
        readonly PacketHandler<UNIT_MOVE> _onMove;
        readonly PacketHandler<PLAYER_MOVE> _onOwnMove;
        readonly PacketHandler<UNIT_STOP_MOVE> _onStop;
        readonly PacketHandler<UNIT_SLIDE> _onSlide;
        readonly PacketHandler<UNIT_VANISH> _onVanish;
        readonly PacketHandler<UNIT_DIRECTION> _onDirection;
        readonly PacketHandler<UNIT_LOOK_CHANGE> _onLook;
        readonly PacketHandler<UNIT_ACT> _onAct;
        readonly PacketHandler<ITEM_ENTRY> _onItem;
        readonly PacketHandler<ITEM_FALL_ENTRY> _onItemFall;
        readonly PacketHandler<ITEM_DISAPPEAR> _onItemGone;
        readonly PacketHandler<PARAMETER_CHANGE> _onParameter;
        // SPEC-0011
        bool _statusKnown;
        readonly PacketHandler<DAMAGE> _onDamage;
        readonly PacketHandler<LONG_PARAMETER_CHANGE> _onLongParameter;
        readonly PacketHandler<EXP_GAIN> _onExpGain;
        readonly PacketHandler<ATTACK_RANGE> _onAttackRange;
        readonly PacketHandler<ATTACK_TOO_FAR> _onTooFar;
        readonly PacketHandler<RESURRECTION> _onResurrection;
        readonly PacketHandler<ACTION_FAILURE> _onActionFailure;
        readonly PacketHandler<ITEM_PICKUP_ACK> _onPickupAnswer;
        // SPEC-0015
        readonly PacketHandler<SKILL_LIST> _onSkillList;
        readonly PacketHandler<SKILL_ADD> _onSkillAdd;
        readonly PacketHandler<SKILL_UPDATE> _onSkillUpdate;
        readonly PacketHandler<SKILL_LEVEL_UP> _onSkillLevelUp;
        readonly PacketHandler<SKILL_REMOVE> _onSkillRemove;
        readonly PacketHandler<STATUS_CHANGE> _onStatusChange;
        readonly PacketHandler<STATUS_CHANGE_END> _onStatusChangeEnd;
        readonly PacketHandler<NOTIFY_EFFECT> _onNotifyEffect;
        readonly PacketHandler<SKILL_COOLDOWN> _onSkillCooldown;
        readonly PacketHandler<SKILL_UNIT_ENTRY> _onSkillUnitEntry;
        readonly PacketHandler<SKILL_UNIT_REMOVE> _onSkillUnitRemove;
        readonly PacketHandler<SKILL_CAST> _onSkillCast;
        readonly PacketHandler<SKILL_CAST_CANCEL> _onSkillCastCancel;
        readonly PacketHandler<UNIT_SNAP> _onSnap;
        readonly PacketHandler<SKILL_DAMAGE> _onSkillDamage;
        readonly PacketHandler<SKILL_NO_DAMAGE> _onSkillNoDamage;
        readonly PacketHandler<SKILL_GROUND> _onSkillGround;
        readonly PacketHandler<SKILL_REFUSED> _onSkillRefused;
        // SPEC-0020
        readonly PacketHandler<HOTKEY_LIST> _onHotkeyList;

        public WorldSession(INetworkClient client, NetworkFlow flow, ServerClock clock, WorldSettings settings)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _subscriptions = new Subscriptions(client);

            _onStand = OnStand;
            _onNew = OnNew;
            _onMoveEntry = OnMoveEntry;
            _onStateChange = OnStateChange;
            _onMove = OnMove;
            _onOwnMove = OnOwnMove;
            _onStop = OnStop;
            _onSlide = OnSlide;
            _onVanish = OnVanish;
            _onDirection = OnDirection;
            _onLook = OnLook;
            _onAct = OnAct;
            _onItem = OnItem;
            _onItemFall = OnItemFall;
            _onItemGone = OnItemGone;
            _onParameter = OnParameter;
            _onDamage = OnDamage;
            _onLongParameter = OnLongParameter;
            _onExpGain = OnExpGain;
            _onAttackRange = OnAttackRange;
            _onTooFar = OnTooFar;
            _onResurrection = OnResurrection;
            _onActionFailure = OnActionFailure;
            _onPickupAnswer = OnPickupAnswer;
            _onSkillList = OnSkillList;
            _onSkillAdd = OnSkillAdd;
            _onSkillUpdate = OnSkillUpdate;
            _onSkillLevelUp = OnSkillLevelUp;
            _onSkillRemove = OnSkillRemove;
            _onStatusChange = OnStatusChange;
            _onStatusChangeEnd = OnStatusChangeEnd;
            _onNotifyEffect = OnNotifyEffect;
            _onSkillCooldown = OnSkillCooldown;
            _onSkillUnitEntry = OnSkillUnitEntry;
            _onSkillUnitRemove = OnSkillUnitRemove;
            _onSkillCast = OnSkillCast;
            _onSkillCastCancel = OnSkillCastCancel;
            _onSnap = OnSnap;
            _onSkillDamage = OnSkillDamage;
            _onSkillNoDamage = OnSkillNoDamage;
            _onSkillGround = OnSkillGround;
            _onSkillRefused = OnSkillRefused;
            _onHotkeyList = OnHotkeyList;
            Own = new OwnCharacter(this, client, _flow);
            Combat = new OwnCombat(this, client, _flow);
            SkillUse = new OwnSkillUse(this, client, _flow);
            Restart = new RestartPrompt(this, client, _flow);
            Hotkeys = new OwnHotkeys(this, client);
            Names = new UnitNames(this, client);
            Inventory = new OwnInventory(this, client, _flow);
            NpcDialog = new OwnNpcDialog(this, client, _flow);
            Shop = new OwnNpcShop(this, client, _flow);
            Chat = new OwnChat(this, client, _flow);
            Options.Changed += ApplyOptions;
            Attributes = new OwnAttributes(this, client, _flow);
            Rooms = new OwnChatRooms(this, client, _flow);
            Party = new OwnParty(this, client, _flow);
            Friends = new OwnFriends(this, client, _flow);
            Leave = new OwnLeave(this, _flow);

            _flow.StateChanged += OnStateChanged;
            _flow.MapLoadRequested += OnMapLoadRequested;
            _flow.Zone.HeartbeatAnswered += OnHeartbeatAnswered;
            OnStateChanged(_flow.State);
        }

        /// <summary>The world of the current map; null until <see cref="BeginMap"/> and after <see cref="EndMap"/>.</summary>
        public WorldModel Model { get; private set; }

        /// <summary>A conversa com NPCs (SPEC-0028 FR-1).</summary>
        public OwnNpcDialog NpcDialog { get; }

        /// <summary>A loja de NPC, comprar e vender (SPEC-0029 FR-1).</summary>
        public OwnNpcShop Shop { get; }

        /// <summary>O chat do personagem próprio (SPEC-0022).</summary>
        public OwnChat Chat { get; }

        /// <summary>As salas de chat (SPEC-0022 FR-23).</summary>
        public OwnChatRooms Rooms { get; }

        /// <summary>O grupo do personagem próprio, mantido entre mapas (SPEC-0031 FR-4).</summary>
        public OwnParty Party { get; }

        /// <summary>A lista de amigos, mantida entre mapas (SPEC-0031 FR-8).</summary>
        public OwnFriends Friends { get; }

        /// <summary>Sair, selecionar personagem e ressurreição no lugar (SPEC-0024 FR-3, FR-4, FR-5, FR-7).</summary>
        public OwnLeave Leave { get; }

        /// <summary>The rules of the own character.</summary>
        public OwnCharacter Own { get; }

        /// <summary>The own character's attacks and pickups (SPEC-0011 FR-2, FR-3, FR-10).</summary>
        public OwnCombat Combat { get; }

        /// <summary>
        /// As opções de jogo e de áudio (SPEC-0024 FR-13); a mesma instância do <c>WorldBootstrap</c> depois de
        /// <see cref="UseOptions"/>. Antes disso, uma só desta sessão, com os padrões.
        /// </summary>
        public GameOptions Options { get; private set; } = new GameOptions();

        /// <summary>Liga a sessão às opções do jogo (SPEC-0024 plano §4.3); quem aplica cada opção as lê por aqui.</summary>
        public void UseOptions(GameOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (ReferenceEquals(options, Options)) return;
            Options.Changed -= ApplyOptions;
            Options = options;
            Options.Changed += ApplyOptions;
            ApplyOptions();
        }

        /// <summary>
        /// Leva as opções de jogo e os liga e desliga do chat às regras do mundo (SPEC-0024 FR-8, FR-9; plano §4.7). Chamado
        /// em <c>Changed</c>, ao criar as linhas do tempo e ao começar o mapa.
        /// </summary>
        internal void ApplyOptions()
        {
            Combat.NoCtrl = Options.Get(GameOption.NoCtrl);
            SkillUse.NoShift = Options.Get(GameOption.NoShift);
            if (Timeline != null) Timeline.ShowMiss = Options.Get(GameOption.Miss);
            var skills = SkillTimeline;
            if (skills == null) return;
            skills.Moments.EffectsEnabled = Options.Get(GameOption.Effects);
            skills.ShowRefusalLabel = Chat.Options.SkillFail;
        }

        /// <summary>The own character's death prompt (SPEC-0011 FR-8), without its view.</summary>
        public RestartPrompt Restart { get; }

        /// <summary>What is shown of each blow, and when (SPEC-0011 FR-4 to FR-6, FR-9, FR-14); null until <see cref="UseCombat"/>.</summary>
        public CombatTimeline Timeline { get; private set; }

        /// <summary>The combat values: the own character's rules and a timeline for every map from now on (PLAN-0011 §5, D17).</summary>
        public void UseCombat(CombatSettings settings, int slots = 2048)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            Combat.Use(settings);
            Restart.TimeoutMs = settings.RestartTimeoutMs;
            Timeline = new CombatTimeline(settings, slots);
            Timeline.Use(Model);
            SkillTimeline?.Use(Model, SkillUnits, Casts, Timeline);
            ApplyOptions();
        }

        /// <summary>As skills do personagem próprio, mantidas entre mapas (SPEC-0015 FR-1).</summary>
        public OwnSkills Skills { get; } = new OwnSkills(null);

        /// <summary>Os atalhos do personagem próprio, mantidos entre mapas (SPEC-0020 FR-6).</summary>
        public OwnHotkeys Hotkeys { get; }

        /// <summary>O inventário do personagem próprio, mantido entre mapas (SPEC-0026 FR-6).</summary>
        public OwnInventory Inventory { get; }

        /// <summary>Os atributos do personagem próprio e Exibir Equip, mantidos entre mapas (SPEC-0027 FR-8 a FR-10).</summary>
        public OwnAttributes Attributes { get; }

        /// <summary>Os nomes das unidades do mapa, por pedido e cache (SPEC-0021 FR-7, FR-8).</summary>
        public UnitNames Names { get; }

        /// <summary>O personagem da sessão (<c>SessionContext.CharacterId</c>); 0 fora do jogo (SPEC-0019 FR-1).</summary>
        public int CharacterId => _flow.Context.CharacterId;

        /// <summary>
        /// O nome do personagem da sessão, pela lista de personagens; "" sem ela (SPEC-0025 FR-3; PLAN-0025 4.2). Aloca: ler só
        /// quando <see cref="CharacterId"/> muda.
        /// </summary>
        public string OwnName
        {
            get
            {
                foreach (var c in _flow.Context.Characters)
                    if (c.CharId == _flow.Context.CharacterId) return c.Name.ToString();
                return string.Empty;
            }
        }

        /// <summary>O visual do próprio personagem: o do mundo e, sem mapa, o último guardado (SPEC-0025 FR-3, FR-4).</summary>
        public bool TryGetOwnLook(out EntityLook look)
        {
            if (Model != null && Model.TryGetSlot(Model.OwnId, out int slot))
            {
                look = Model[slot].Look;
                return true;
            }
            look = _ownLook; // guardado no EndMap; só vale depois da primeira entrada
            return _entered;
        }

        internal bool InGame => _flow.State == FlowState.InGame;

        /// <summary>Os casts em andamento do mapa (SPEC-0015 FR-5).</summary>
        public SkillCasts Casts { get; private set; } = new SkillCasts();

        /// <summary>As unidades de skill de chão do mapa (SPEC-0015 FR-11).</summary>
        public SkillUnits SkillUnits { get; } = new SkillUnits();

        /// <summary>Os valores de skills da sessão; nulo até <see cref="UseSkills"/>.</summary>
        public SkillSettings SkillSettings { get; private set; }

        /// <summary>O uso de skills do personagem próprio (SPEC-0015 FR-2, FR-7, FR-9); valores padrão até <see cref="UseSkills"/>.</summary>
        public OwnSkillUse SkillUse { get; }

        /// <summary>A linha do tempo das skills de todas as unidades à vista (SPEC-0015 FR-4 a FR-13); nula até <see cref="UseSkills"/>.</summary>
        public SkillTimeline SkillTimeline { get; private set; }

        /// <summary>O preload dos sons das skills do mapa (SPEC-0015 FR-12); nulo até <see cref="UseSkills"/> com um centro de som.</summary>
        public SkillPreloads Preloads { get; private set; }

        /// <summary>Os ganchos de skills, em ordem (SPEC-0015 FR-13): cast, uso, golpe, chão, unidades e recusa.</summary>
        public event SkillEventHandler SkillEvent;

        Uninarok.SkillData.SkillDatabase _skillDb;
        Uninarok.Audio.ISoundCentre _skillSounds;

        /// <summary>
        /// Liga os valores e o catálogo de skills à sessão (PLAN-0015 4.9): o catálogo (pode ser nulo: só o modelo), os slots dos
        /// casts, os valores do uso próprio, a linha do tempo e o preload dos sons. Os efeitos e o palco vêm de
        /// <see cref="UseSkillView"/>; sem eles a linha do tempo roda sem desenhar nada.
        /// </summary>
        public void UseSkills(SkillSettings settings, Uninarok.SkillData.SkillDatabase db, Uninarok.Audio.ISoundCentre sounds, int slots = 2048)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            SkillSettings = settings;
            _skillDb = db;
            _skillSounds = sounds;
            Skills.Use(db);
            SkillUse.Use(settings, db);
            if (slots != Casts.Capacity)
            {
                Casts = new SkillCasts(slots);
                Casts.OwnId = Model?.OwnId ?? 0;
            }
            if (SkillTimeline != null) SkillTimeline.Event -= ForwardSkillEvent;
            SkillTimeline = new SkillTimeline(settings, slots);
            SkillTimeline.UseData(db, Timeline?.Jobs);
            SkillTimeline.Moments.Use(db, null, null, sounds, settings.EffectsCategory);
            SkillTimeline.Use(Model, SkillUnits, Casts, Timeline);
            SkillTimeline.Event += ForwardSkillEvent;
            ApplyOptions();
            Preloads = sounds != null ? new SkillPreloads(sounds) : null;
            Preloads?.UseData(db);
            if (Model != null) Preloads?.OnMapBegun(Skills);
        }

        /// <summary>Liga o jogador de efeitos e o palco da vista (T5.1); sem eles os momentos não desenham nem tocam.</summary>
        public void UseSkillView(ISkillEffects effects, ISkillStage stage)
        {
            if (SkillSettings == null) throw new InvalidOperationException("UseSkills first");
            SkillTimeline.Moments.Use(_skillDb, effects, stage, _skillSounds, SkillSettings.EffectsCategory);
        }

        void ForwardSkillEvent(in SkillEvent e) => SkillEvent?.Invoke(e);

        public ServerClock Clock => _clock;
        public WorldSettings Settings => _settings;

        /// <summary>The own character's HP, SP, levels, EXP and range, kept across maps (SPEC-0011 FR-1).</summary>
        public OwnStatus Status { get; } = new OwnStatus();

        public delegate void BlowHandler(in Blow blow);

        /// <summary>Every blow in view, as it is handled (SPEC-0011 FR-11: the dev HUD).</summary>
        public event BlowHandler BlowReceived;

        /// <summary>EXP gained by the own character: variable (1 base, 2 job) and amount (SPEC-0011 FR-11).</summary>
        public event Action<int, long> ExpGained;

        /// <summary>The server said the own character is too far from this target (SPEC-0011 FR-11).</summary>
        public event Action<uint> TooFarAnswered;

        /// <summary>The server answered a pickup: item id and result as received, 0 is success (SPEC-0011 FR-11).</summary>
        public event Action<uint, byte> PickupAnswered;

        /// <summary>Um item entrou no inventário: só na resposta de sucesso, mesmo sem modelo de mapa (SPEC-0021 FR-13).</summary>
        public event Action<ItemGain> ItemAdded;

        /// <summary>Efeito de clima pedido pelo servidor sobre o próprio personagem: unidade e id do efeito (SPEC-0006 FR-18, D34). Vem do 0x01F3 (<see cref="NOTIFY_EFFECT"/>).</summary>
        public event Action<uint, int> MapEffectRequested;

        /// <summary>A noite começou (true) ou acabou (false) para o próprio personagem (SPEC-0006 FR-18, D34). Vem do ícone <c>SI_SKE</c> do 0x0983.</summary>
        public event Action<bool> NightChanged;

        void Raise(in Blow blow) => BlowReceived?.Invoke(blow);

        void RaiseExp(int varId, long amount) => ExpGained?.Invoke(varId, amount);

        /// <summary>The map is loaded: a new world on its cells; without data (null) the world is tracked with nothing walkable (FR-1).</summary>
        public void BeginMap(MapData map) => BeginMap(map != null ? new MapDataWalkGrid(map) : new UnknownWalkGrid());

        internal void BeginMap(IWalkGrid grid)
        {
            EndMap();
            Model = new WorldModel(grid, _settings);
            Timeline?.Use(Model);
            SkillTimeline?.Use(Model, SkillUnits, Casts, Timeline);
            AddOwn();
            Preloads?.OnMapBegun(Skills);
            ApplyOptions();
        }

        // FR-1: the selected character on the cell and facing the server gave. The character server's data are from before the first
        // map: after that the look and the speed are what the server last said, and nobody enters a map dead.
        void AddOwn()
        {
            var context = _flow.Context;
            if (context.AccountId == 0) return;
            var entry = context.Entry;
            var facing = entry.Position.Direction;
            var state = EntityState.Standing;
            if (!_entered)
            {
                _entered = true;
                var character = Selected(context);
                _ownLook = LookOf(character);
                if (_ownSpeed == 0) _ownSpeed = character.DefaultWalkSpeed > 0 ? character.DefaultWalkSpeed : (short)DefaultSpeed;
                if (character.CharId != 0 && character.Hp == 0) state = EntityState.Dead;
            }
            else if (entry.StartTick == 0 && _settings.WarpKeepsDirection) facing = _ownFacing; // D14
            Model.Upsert(context.AccountId, EntityKind.Player, _ownLook, _ownSpeed, entry.Position.X, entry.Position.Y, facing, HeadDirection.Straight, state);
            Model.OwnId = context.AccountId;
            Casts.OwnId = context.AccountId;
            SetOwnHp();
        }

        // The own entity has the HP of the status (SPEC-0011 FR-1, PLAN-0011 4.2).
        void SetOwnHp() => Model?.SetHp(Model.OwnId, (int)Math.Min(Status.Hp, int.MaxValue), (int)Math.Min(Status.MaxHp, int.MaxValue));

        // The character server lists them; the selected slot, else the selected id.
        static CharInfo Selected(SessionContext context)
        {
            foreach (var c in context.Characters)
                if (c.CharId == context.CharacterId) return c;
            foreach (var c in context.Characters)
                if (c.Slot == context.SelectedSlot) return c;
            return default;
        }

        internal static EntityLook LookOf(in CharInfo c) => new EntityLook
        {
            Job = c.Class,
            HairStyle = unchecked((ushort)c.Hair),
            HairColour = unchecked((ushort)c.HairColor),
            ClothColour = unchecked((ushort)c.ClothesColor),
            BodyStyle = unchecked((ushort)c.Body),
            Weapon = c.Weapon,
            Shield = c.LookShield,
            HeadTop = unchecked((ushort)c.LookHeadTop),
            HeadMid = unchecked((ushort)c.LookHeadMid),
            HeadBottom = unchecked((ushort)c.LookHeadBottom),
            Robe = unchecked((ushort)c.LookRobe),
            Sex = (byte)c.Sex,
        };

        /// <summary>Empties the world: map change, disconnect (FR-3). The handlers stay.</summary>
        public void EndMap()
        {
            Combat.Cancel();
            SkillUse.Cancel();
            Timeline?.Use(null);
            Casts.Clear();
            SkillUnits.Clear();
            SkillTimeline?.Clear();
            SkillTimeline?.Use(null, SkillUnits, Casts, Timeline);
            Preloads?.OnMapEnded();
            Names.Reset();
            var model = Model;
            if (model == null) return;
            // Depois da guarda: o BeginMap passa por aqui sem mundo, e a conversa aberta durante o carregamento fica (H4).
            NpcDialog.Close();
            Shop.Close(); // SPEC-0029 FR-9: a loja não atravessa a troca de mapa
            Rooms.ClearMap(); // SPEC-0022 D15: vale também no teleporte dentro do mesmo servidor de mapa
            // SPEC-0026 D15: idem a lista de identificação; o servidor a descarta ao tirar o personagem do mapa (H12).
            Inventory.DiscardIdentify();
            if (model.TryGetSlot(model.OwnId, out int slot))
            {
                _ownLook = model[slot].Look;
                _ownFacing = model[slot].Facing;
            }
            Model = null;
            model.Clear();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _flow.StateChanged -= OnStateChanged;
            _flow.MapLoadRequested -= OnMapLoadRequested;
            _flow.Zone.HeartbeatAnswered -= OnHeartbeatAnswered;
            Leave.Detach();
            _subscriptions.Clear();
            EndMap();
        }

        // ---- flow and clock ----

        void OnStateChanged(FlowState state)
        {
            if (state == FlowState.LoadingMap || state == FlowState.InGame)
            {
                Subscribe();
                if (state == FlowState.InGame) NpcDialog.FlushPendingClose();
            }
            else
            {
                _subscriptions.Clear();
                EndMap(); // left the map server, or moves to another one
                NpcDialog.Reset(); // D7: o script e o fechamento adiado ficaram no servidor de mapa deixado
                Shop.Reset(); // SPEC-0029 FR-9: idem a loja
                Rooms.Reset(); // SPEC-0022: a sala também, com ou sem mundo montado
                // Another character or login: nothing of the old one counts. A move to another map server keeps it.
                if (state != FlowState.ConnectingToMap)
                {
                    _entered = false;
                    _ownSpeed = 0;
                    _statusKnown = false;
                    Status.Reset();
                    Skills.Reset(); // S1: o servidor reenvia 0x010F só ao entrar de novo no servidor de mapa
                    Hotkeys.Reset(); // SPEC-0020 H3: o 0x0B20 só vem no connect_new
                    Inventory.Reset(); // SPEC-0026: o servidor reenvia as listas em cada entrada (H1)
                    Attributes.Reset(); // SPEC-0027: o 0x00BD vem de novo na entrada
                    Chat.Reset(); // SPEC-0022 FR-1: a troca de mapa mantém o histórico
                    Party.Reset(); // SPEC-0031: a troca de mapa mantém o grupo
                    Friends.Reset(); // SPEC-0031: a troca de mapa não reenvia a lista
                }
            }
        }

        // Entry or map change: the old world is over before the new map loads.
        void OnMapLoadRequested()
        {
            EndMap();
            var entry = _flow.Context.Entry;
            if (entry.StartTick != 0) _clock.Start(entry.StartTick); // a map change carries no tick (MapEntry)
        }

        void OnHeartbeatAnswered(uint serverTick, long sentMs, long receivedMs) => _clock.Sample(serverTick, sentMs, receivedMs);

        void Subscribe()
        {
            // The character server's data, before the map server's first status packet (they can come while the map loads).
            if (!_statusKnown && _flow.Context.AccountId != 0)
            {
                _statusKnown = true;
                Status.From(Selected(_flow.Context));
            }
            _subscriptions.Add(_onDamage);
            _subscriptions.Add(_onLongParameter);
            _subscriptions.Add(_onExpGain);
            _subscriptions.Add(_onAttackRange);
            _subscriptions.Add(_onTooFar);
            _subscriptions.Add(_onResurrection);
            _subscriptions.Add(_onActionFailure);
            _subscriptions.Add(_onPickupAnswer);
            _subscriptions.Add(_onSkillList);
            _subscriptions.Add(_onSkillAdd);
            _subscriptions.Add(_onSkillUpdate);
            _subscriptions.Add(_onSkillLevelUp);
            _subscriptions.Add(_onSkillRemove);
            _subscriptions.Add(_onStatusChange);
            _subscriptions.Add(_onStatusChangeEnd);
            _subscriptions.Add(_onNotifyEffect);
            _subscriptions.Add(_onSkillCooldown);
            _subscriptions.Add(_onSkillUnitEntry);
            _subscriptions.Add(_onSkillUnitRemove);
            _subscriptions.Add(_onSkillCast);
            _subscriptions.Add(_onSkillCastCancel);
            _subscriptions.Add(_onSnap);
            _subscriptions.Add(_onSkillDamage);
            _subscriptions.Add(_onSkillNoDamage);
            _subscriptions.Add(_onSkillGround);
            _subscriptions.Add(_onSkillRefused);
            _subscriptions.Add(_onHotkeyList);
            _subscriptions.Add(_onStand);
            _subscriptions.Add(_onNew);
            _subscriptions.Add(_onMoveEntry);
            _subscriptions.Add(_onStateChange);
            _subscriptions.Add(_onMove);
            _subscriptions.Add(_onOwnMove);
            _subscriptions.Add(_onStop);
            _subscriptions.Add(_onSlide);
            _subscriptions.Add(_onVanish);
            _subscriptions.Add(_onDirection);
            _subscriptions.Add(_onLook);
            _subscriptions.Add(_onAct);
            _subscriptions.Add(_onItem);
            _subscriptions.Add(_onItemFall);
            _subscriptions.Add(_onItemGone);
            _subscriptions.Add(_onParameter);
            Names.Register(_subscriptions);
            NpcDialog.Register(_subscriptions);
            Shop.Register(_subscriptions);
            Inventory.Register(_subscriptions);
            Attributes.Register(_subscriptions);
            Chat.Register(_subscriptions);
            Rooms.Register(_subscriptions);
            Party.Register(_subscriptions);
            Friends.Register(_subscriptions);
        }

        // ---- handlers ----

        void OnStand(in UNIT_STAND_ENTRY p)
        {
            if (Model == null) return;
            var look = Look(p.Job, p.HairStyle, p.Weapon, p.Shield, p.HeadBottom, p.HeadTop, p.HeadMid, p.HairColour, p.ClothColour, p.Robe, p.Sex, p.BodyStyle);
            DropStalePlates(p.UnitId, KindOf(p.ObjectType, p.CharacterId));
            Model.Upsert(p.UnitId, KindOf(p.ObjectType, p.CharacterId), look, p.Speed, p.Position.X, p.Position.Y, p.Position.Direction, (HeadDirection)p.HeadDirection, StateOf(p.State));
            Model.SetOptions(p.UnitId, p.EffectState);
            Model.SetHp(p.UnitId, p.Hp, p.MaxHp);
        }

        void OnNew(in UNIT_NEW_ENTRY p)
        {
            if (Model == null) return;
            var look = Look(p.Job, p.HairStyle, p.Weapon, p.Shield, p.HeadBottom, p.HeadTop, p.HeadMid, p.HairColour, p.ClothColour, p.Robe, p.Sex, p.BodyStyle);
            DropStalePlates(p.UnitId, KindOf(p.ObjectType, p.CharacterId));
            Model.Upsert(p.UnitId, KindOf(p.ObjectType, p.CharacterId), look, p.Speed, p.Position.X, p.Position.Y, p.Position.Direction, (HeadDirection)p.HeadDirection, EntityState.Standing);
            Model.SetOptions(p.UnitId, p.EffectState);
            Model.SetHp(p.UnitId, p.Hp, p.MaxHp);
        }

        void OnMoveEntry(in UNIT_MOVE_ENTRY p)
        {
            if (Model == null) return;
            var look = Look(p.Job, p.HairStyle, p.Weapon, p.Shield, p.HeadBottom, p.HeadTop, p.HeadMid, p.HairColour, p.ClothColour, p.Robe, p.Sex, p.BodyStyle);
            DropStalePlates(p.UnitId, KindOf(p.ObjectType, p.CharacterId));
            Model.UpsertWalking(p.UnitId, KindOf(p.ObjectType, p.CharacterId), look, p.Speed, p.Move.SourceX, p.Move.SourceY, p.Move.DestX, p.Move.DestY,
                                (HeadDirection)p.HeadDirection, p.MoveStartTime, _clock.Now);
            // From PACKETVER 20131223 a monster's HP comes in this entry, re-sent after each change (SPEC-0011 H10).
            Model.SetOptions(p.UnitId, p.EffectState);
            Model.SetHp(p.UnitId, p.Hp, p.MaxHp);
        }

        // SPEC-0028 FR-13: o 0x0229 muda as opções (camuflagem) de uma unidade já presente.
        void OnStateChange(in UNIT_STATE_CHANGE p) => Model?.SetOptions(p.UnitId, p.EffectState);

        // SPEC-0022 D16: o 0x00D7 de um jogador vem depois do pacote de entrada, então a placa guardada dele é velha. Só de
        // jogador: a do NPC chega antes da entrada.
        void DropStalePlates(uint id, EntityKind kind)
        {
            if (kind == EntityKind.Player && !Model.TryGetSlot(id, out _)) Rooms.UnitGone(id);
        }

        void OnMove(in UNIT_MOVE p) => Model?.Walk(p.UnitId, p.Move.SourceX, p.Move.SourceY, p.Move.DestX, p.Move.DestY, p.StartTick, _clock.Now);

        void OnOwnMove(in PLAYER_MOVE p) => Model?.Walk(Model.OwnId, p.Move.SourceX, p.Move.SourceY, p.Move.DestX, p.Move.DestY, p.StartTick, _clock.Now);

        void OnStop(in UNIT_STOP_MOVE p) => Model?.Stop(p.UnitId, p.X, p.Y);

        // Um pulo de quem acabou de usar uma skill de pulo rápido é um deslize; o resto (knock-back) é um pulo (SPEC-0015 FR-8, S13).
        void OnSlide(in UNIT_SLIDE p) => Jump(p.UnitId, p.X, p.Y);

        void OnSnap(in UNIT_SNAP p) => Jump(p.UnitId, p.X, p.Y);

        void Jump(uint id, int x, int y)
        {
            if (Model == null) return;
            if (SkillTimeline != null && SkillTimeline.OnPositionJump(id, x, y, _clock.Now)) return;
            Model.Slide(id, x, y);
        }

        void OnVanish(in UNIT_VANISH p)
        {
            if (Model == null) return;
            var reason = p.Type <= (byte)VanishReason.FeignedDeath ? (VanishReason)p.Type : VanishReason.OutOfSight;
            SkillTimeline?.EndCastById(p.UnitId, _clock.Now, cancelled: true); // FR-6: sumir ou morrer acaba o cast
            if (p.UnitId == Model.OwnId && reason == VanishReason.Died)
            {
                Combat.Cancel(); // SPEC-0011 FR-8
                SkillUse.Cancel();
                NpcDialog.Close(); // SPEC-0028 H7: o servidor limpa o script sozinho
                Shop.Close(); // SPEC-0029 FR-9
            }
            // SPEC-0022 D16: o 0x00D8 só chega a quem está perto. Morto e fingindo de morto continuam à vista.
            if (reason != VanishReason.Died && reason != VanishReason.FeignedDeath) Rooms.UnitGone(p.UnitId);
            Model.Vanish(p.UnitId, reason, _clock.Now);
        }

        void OnDirection(in UNIT_DIRECTION p) =>
            Model?.Turn(p.UnitId, (UninarokDirection)p.Direction, p.HeadDirection <= 2 ? (HeadDirection)p.HeadDirection : HeadDirection.Straight);

        void OnLook(in UNIT_LOOK_CHANGE p) => Model?.SetLook(p.UnitId, (LookType)p.Type, unchecked((int)p.Value), unchecked((int)p.Value2));

        // Sitting, standing and picking up (SPEC-0011 FR-10: a player faces the item and bends down once).
        void OnAct(in UNIT_ACT p)
        {
            if (p.Action == ActSit) Model?.SetState(p.UnitId, EntityState.Sitting);
            else if (p.Action == ActStand) Model?.SetState(p.UnitId, EntityState.Standing);
            else if (p.Action == UNIT_ACT.PickUp && Model != null)
            {
                if (Model.TryGetSlot(p.UnitId, out int unit) && Model.TryGetSlot(p.TargetId, out int item) && Model[item].IsItem)
                {
                    ref readonly var u = ref Model[unit];
                    ref readonly var i = ref Model[item];
                    if (u.Kind == EntityKind.Player && !u.Walking && (u.CellX != i.CellX || u.CellY != i.CellY))
                        Model.Turn(p.UnitId, (UninarokDirection)OwnCharacter.DirectionTo(u.CellX, u.CellY, i.CellX, i.CellY), HeadDirection.Straight);
                }
                Timeline?.AddPickUp(p.UnitId, p.TargetId, _clock.Now);
            }
        }

        void OnItem(in ITEM_ENTRY p) => Model?.AddItem(p.ItemObjectId, (int)p.ItemId, p.Identified, p.X, p.Y, p.SubX, p.SubY, p.Amount);

        void OnItemFall(in ITEM_FALL_ENTRY p) => Model?.AddItem(p.ItemObjectId, (int)p.ItemId, p.Identified, p.X, p.Y, p.SubX, p.SubY, p.Amount, true, _clock.Now);

        void OnItemGone(in ITEM_DISAPPEAR p) => Model?.RemoveItem(p.ItemObjectId);

        void OnParameter(in PARAMETER_CHANGE p)
        {
            if (p.VarId == VarSpeed)
            {
                _ownSpeed = (short)Math.Clamp(p.Value, 1, short.MaxValue); // also before the map is loaded
                Model?.SetSpeed(Model.OwnId, _ownSpeed);
                return;
            }
            // HP while dead is the restart HP (display_fake_hp_when_dead): it never stands the character up (SPEC-0011 FR-1).
            if (Status.SetParameter(p.VarId, p.Value) && (p.VarId == OwnStatus.VarHp || p.VarId == OwnStatus.VarMaxHp)) SetOwnHp();
        }

        // ---- combat (SPEC-0011, PLAN-0011 4.3) ----

        void OnDamage(in DAMAGE p)
        {
            if (Model == null) return;
            var blow = Blow.From(p, _clock.Now);
            Model.Strike(blow);
            Combat.OnBlow(blow, blow.At);
            Timeline?.Add(blow);
            Raise(blow);
        }

        void OnLongParameter(in LONG_PARAMETER_CHANGE p) => Status.SetLongParameter(p.VarId, p.Value);

        void OnExpGain(in EXP_GAIN p) => RaiseExp(p.VarId, p.Amount);

        void OnAttackRange(in ATTACK_RANGE p) => Status.SetAttackRange(p.Range);

        void OnTooFar(in ATTACK_TOO_FAR p)
        {
            Status.SetAttackRange(p.Range);
            Combat.OnTooFar(p, _clock.Now);
            TooFarAnswered?.Invoke(p.TargetId);
        }

        void OnActionFailure(in ACTION_FAILURE p) => Combat.OnActionFailure(p.Type);

        void OnPickupAnswer(in ITEM_PICKUP_ACK p)
        {
            Combat.OnPickupAnswer(p.Result, _clock.Now);
            PickupAnswered?.Invoke(p.ItemId, p.Result);
            if (p.Result == 0) ItemAdded?.Invoke(new ItemGain(p.ItemId, p.Amount, p.Identified, p.Refine));
        }

        void OnResurrection(in RESURRECTION p) => Model?.SetState(p.UnitId, EntityState.Standing);

        // ---- skills (SPEC-0015, PLAN-0015 4.2) ----
        // A lista é da sessão, não do mapa: chega antes de BeginMap e vale sem modelo. As unidades de chão são do mapa.

        void OnSkillList(in SKILL_LIST p)
        {
            Skills.Replace(p);
            Preloads?.OnSkillsChanged(Skills);
        }

        void OnSkillAdd(in SKILL_ADD p)
        {
            Skills.Upsert(new OwnSkill(p.Id, p.Level, p.Sp, p.Range, p.Inf, p.UpFlag != 0));
            Preloads?.OnSkillsChanged(Skills);
        }

        void OnSkillUpdate(in SKILL_UPDATE p)
        {
            Skills.Upsert(new OwnSkill(p.Id, p.Level, p.Sp, p.Range, p.Inf, p.UpFlag != 0));
            Preloads?.OnSkillsChanged(Skills);
        }

        void OnSkillLevelUp(in SKILL_LEVEL_UP p)
        {
            Skills.SetLevel(p);
            Preloads?.OnSkillsChanged(Skills);
        }

        void OnSkillRemove(in SKILL_REMOVE p)
        {
            Skills.Remove(p.Id);
            Preloads?.OnSkillsChanged(Skills);
        }

        // D10: do ícone de estado o delay pós-cast (46) do próprio personagem; Left zero (ou fim) o limpa.
        // D28: e Fingir de Morto (29) de qualquer unidade, só a pose.
        // D34: e a noite (SI_SKE, 160) do próprio personagem, para a atmosfera do mapa.
        void OnStatusChange(in STATUS_CHANGE p)
        {
            if (p.Index == STATUS_CHANGE.TrickDeadIcon)
            {
                Model?.Feign(p.UnitId, p.State != 0);
                return;
            }
            if (p.Index == STATUS_CHANGE.NightIcon)
            {
                if (p.UnitId == _flow.Context.AccountId) NightChanged?.Invoke(p.State != 0);
                return;
            }
            if (p.Index != STATUS_CHANGE.PostDelayIcon || p.UnitId != _flow.Context.AccountId) return;
            Skills.SetDelay(p.State == 0 || p.Left == 0 ? 0 : unchecked(_clock.Now + p.Left));
        }

        // D28: o fim de um estado (e o início sem display_status_timers); só Fingir de Morto (29) é tratado.
        // D34: o clima (neve, folhas, chuva...) chega como efeito do próprio personagem.
        void OnNotifyEffect(in NOTIFY_EFFECT p)
        {
            if (p.UnitId == _flow.Context.AccountId) MapEffectRequested?.Invoke(p.UnitId, p.EffectId);
        }

        void OnStatusChangeEnd(in STATUS_CHANGE_END p)
        {
            // @day/@night do servidor: sem display_status_timers o ícone da noite vem por aqui (State 1 começa, 0 termina)
            if (p.Index == STATUS_CHANGE.NightIcon)
            {
                if (p.UnitId == _flow.Context.AccountId) NightChanged?.Invoke(p.State != 0);
                return;
            }
            if (p.Index == STATUS_CHANGE.TrickDeadIcon) Model?.Feign(p.UnitId, p.State != 0);
        }

        void OnSkillCooldown(in SKILL_COOLDOWN p) => Skills.SetCooldown(p.SkillId, unchecked(_clock.Now + p.DelayMs));

        void OnSkillUnitEntry(in SKILL_UNIT_ENTRY p)
        {
            if (Model == null) return;
            int i = SkillUnits.Upsert(p);
            SkillTimeline?.OnUnit(i, true, SkillUnits[i], _clock.Now);
        }

        void OnSkillUnitRemove(in SKILL_UNIT_REMOVE p)
        {
            if (Model != null && SkillUnits.Remove(p.UnitId, out var removed)) SkillTimeline?.OnUnit(-1, false, removed, _clock.Now);
        }

        // Respostas a pedidos de uso: terminam a espera do watchdog do uso próprio (D4) e vão para a linha do tempo.

        void OnSkillCast(in SKILL_CAST p)
        {
            uint now = _clock.Now;
            SkillUse.OnCast(p, now);
            if (SkillTimeline == null) return;
            Preloads?.OnCastStart(p.SkillId);
            SkillTimeline.OnCast(p, now);
        }

        void OnSkillCastCancel(in SKILL_CAST_CANCEL p) => SkillTimeline?.OnCancel(p.UnitId, _clock.Now);

        void OnSkillDamage(in SKILL_DAMAGE p)
        {
            uint now = _clock.Now;
            SkillUse.OnUse(p.SourceId, p.SkillId, now);
            SkillTimeline?.OnDamage(p, now);
        }

        void OnSkillNoDamage(in SKILL_NO_DAMAGE p)
        {
            uint now = _clock.Now;
            SkillUse.OnUse(p.SourceId, p.SkillId, now);
            SkillTimeline?.OnNoDamage(p, now);
        }

        void OnSkillGround(in SKILL_GROUND p)
        {
            uint now = _clock.Now;
            SkillUse.OnUse(p.SourceId, p.SkillId, now);
            SkillTimeline?.OnGround(p, now);
        }

        // Só o próprio personagem recebe recusas (clif_skill_fail); vale também sem modelo.
        void OnSkillRefused(in SKILL_REFUSED p)
        {
            uint now = _clock.Now;
            SkillUse.OnRefused(p, now);
            SkillTimeline?.OnRefused(p, now);
        }

        // ---- atalhos (SPEC-0020, PLAN-0020 4.2) ----
        // Como a lista de skills: da sessão, chega antes de BeginMap e vale sem modelo.

        void OnHotkeyList(in HOTKEY_LIST p) => Hotkeys.Replace(p);

        // ---- wire to model ----

        // UNIT_MOVE_ENTRY.md: a monster or pet that looks like a player class is sent as a player without a character id.
        internal static EntityKind KindOf(byte objectType, uint characterId)
        {
            switch (objectType)
            {
                case 0: return characterId != 0 ? EntityKind.Player : EntityKind.Monster;
                case 1: return EntityKind.Npc;
                case 5: return EntityKind.Monster;
                case 6: return EntityKind.Npc;
                case 7: return EntityKind.Pet;
                case 8: return EntityKind.Homunculus;
                case 9: return EntityKind.Mercenary;
                case 10: return EntityKind.Elemental;
                default: return EntityKind.Other;
            }
        }

        static EntityState StateOf(byte state) => state == 1 ? EntityState.Dead : state == 2 ? EntityState.Sitting : EntityState.Standing;

        static EntityLook Look(short job, ushort hair, uint weapon, uint shield, ushort bottom, ushort top, ushort mid,
                               short hairColour, short clothColour, ushort robe, byte sex, ushort body) => new EntityLook
        {
            Job = job,
            HairStyle = hair,
            Weapon = unchecked((int)weapon),
            Shield = unchecked((int)shield),
            HeadBottom = bottom,
            HeadTop = top,
            HeadMid = mid,
            HairColour = unchecked((ushort)hairColour),
            ClothColour = unchecked((ushort)clothColour),
            Robe = robe,
            Sex = sex,
            BodyStyle = body,
        };
    }
}
