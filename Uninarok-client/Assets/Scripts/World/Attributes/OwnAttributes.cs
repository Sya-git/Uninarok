using System;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using UnityEngine;

namespace Uninarok.World
{
    /// <summary>
    /// Os atributos do personagem próprio como o servidor disse por último, e a opção Exibir Equip (SPEC-0027 FR-8 a FR-10;
    /// PLAN-0027 4.3). Vive em <c>WorldSession</c> e é mantido entre mapas. Os valores de combate ficam no
    /// <see cref="OwnStatus"/> (D2). Sem alocação nos tratadores, fora das mensagens de log.
    /// </summary>
    public sealed class OwnAttributes
    {
        // enum status_point_types: SP_STR a SP_LUK e SP_USTR a SP_ULUK, na ordem de AttributeKind (PLAN-0027 E4)
        const int VarStr = 13, VarStrCost = 32;
        const int Count = 6;
        const byte PointsPerRequest = 1;
        const uint ConfigShowEquip = 0; // PLAN-0027 E6

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly NetworkFlow _flow;
        readonly int[] _base = new int[Count], _bonus = new int[Count], _cost = new int[Count];

        readonly PacketHandler<STATUS_INITIAL> _onInitial;
        readonly PacketHandler<STATUS_VALUE> _onValue;
        readonly PacketHandler<STATUS_COST> _onCost;
        readonly PacketHandler<STATUS_UP_ACK> _onUpAck;
        readonly PacketHandler<CONFIG_NOTIFY> _onConfig;

        internal OwnAttributes(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _onInitial = OnInitial;
            _onValue = OnValue;
            _onCost = OnCost;
            _onUpAck = OnUpAck;
            _onConfig = OnConfig;
        }

        /// <summary>Muda quando algum valor muda.</summary>
        public int Version { get; private set; }

        public int Base(AttributeKind kind) => _base[(int)kind];

        public int Bonus(AttributeKind kind) => _bonus[(int)kind];

        /// <summary>Custo do próximo ponto; 0: o servidor ainda não disse.</summary>
        public int Cost(AttributeKind kind) => _cost[(int)kind];

        /// <summary>Há custo conhecido e pontos suficientes para ele.</summary>
        public bool CanRaise(AttributeKind kind) => Cost(kind) > 0 && _session.Status.StatusPoints >= Cost(kind);

        /// <summary>Pede um ponto no atributo; o estado só muda na resposta. Falso: nada foi enviado.</summary>
        public bool Raise(AttributeKind kind) =>
            _flow.State == FlowState.InGame && CanRaise(kind) &&
            _client.Send(new STATUS_UP((ushort)(VarStr + (int)kind), PointsPerRequest));

        /// <summary>Exibir Equip; começa falso (FR-10).</summary>
        public bool ShowEquip { get; private set; }

        /// <summary>Muda Exibir Equip no servidor. Falso: nada foi enviado.</summary>
        public bool SetShowEquip(bool value)
        {
            if (_flow.State != FlowState.InGame || !_client.Send(new CONFIG_SET(ConfigShowEquip, value ? 1u : 0u))) return false;
            SetShown(value); // D5: o 0x02D8 não tem resposta
            return true;
        }

        internal void Register(Subscriptions subscriptions)
        {
            subscriptions.Add(_onInitial);
            subscriptions.Add(_onValue);
            subscriptions.Add(_onCost);
            subscriptions.Add(_onUpAck);
            subscriptions.Add(_onConfig);
        }

        /// <summary>Outro personagem ou login: nada do anterior vale.</summary>
        internal void Reset()
        {
            Array.Clear(_base, 0, Count);
            Array.Clear(_bonus, 0, Count);
            Array.Clear(_cost, 0, Count);
            ShowEquip = false;
            Version++;
        }

        void OnInitial(in STATUS_INITIAL p)
        {
            SetInitial(AttributeKind.Str, p.Str, p.StrCost);
            SetInitial(AttributeKind.Agi, p.Agi, p.AgiCost);
            SetInitial(AttributeKind.Vit, p.Vit, p.VitCost);
            SetInitial(AttributeKind.Int, p.Int, p.IntCost);
            SetInitial(AttributeKind.Dex, p.Dex, p.DexCost);
            SetInitial(AttributeKind.Luk, p.Luk, p.LukCost);
            _session.Status.SetCombat(p);
        }

        // O bônus não vem no 0x00BD: chega no 0x0141 de cada atributo (E3).
        void SetInitial(AttributeKind kind, int value, int cost)
        {
            Set(_base, (int)kind, value);
            Set(_cost, (int)kind, cost);
        }

        void OnValue(in STATUS_VALUE p)
        {
            long i = (long)p.StatusId - VarStr;
            if (i < 0 || i >= Count)
            {
                Debug.Log($"[Attributes] atributo de tipo {p.StatusId} ignorado");
                return;
            }
            Set(_base, (int)i, p.Base);
            Set(_bonus, (int)i, p.Bonus);
        }

        void OnCost(in STATUS_COST p)
        {
            int i = p.StatusId - VarStrCost;
            if (i >= 0 && i < Count) Set(_cost, i, p.Cost);
        }

        // D10: o valor do ack vem preso a 255; o real chega no 0x0141.
        void OnUpAck(in STATUS_UP_ACK p)
        {
            if (!p.Ok) Debug.LogWarning($"[Attributes] o servidor recusou subir o atributo {p.StatusId}");
        }

        void OnConfig(in CONFIG_NOTIFY p) => SetShown(p.ShowEquip);

        void SetShown(bool value)
        {
            if (ShowEquip == value) return;
            ShowEquip = value;
            Version++;
        }

        void Set(int[] values, int i, int value)
        {
            if (values[i] == value) return;
            values[i] = value;
            Version++;
        }
    }
}
