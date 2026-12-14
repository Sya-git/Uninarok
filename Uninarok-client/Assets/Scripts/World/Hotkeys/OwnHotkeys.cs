using System;
using UnityEngine;
using Uninarok.Networking.Client;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.World
{
    /// <summary>
    /// Os atalhos do personagem próprio como o servidor os guarda (2 abas de 38 entradas, itens incluídos), da sessão,
    /// mantidos entre mapas; é o único a enviar <c>HOTKEY_CHANGE</c> (SPEC-0020 FR-4, FR-6, FR-11; PLAN-0020 4.2).
    /// Os envios só valem com a aba 0 recebida e em jogo; o servidor não responde, então a entrada local muda junto.
    /// Thread principal.
    /// </summary>
    public sealed class OwnHotkeys
    {
        public const int Tabs = 2, PerTab = 38, Bars = 4, SlotsPerBar = 9, FirstExtra = 36, Extras = 2;

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly HotkeyEntry[] _entries = new HotkeyEntry[Tabs * PerTab];

        internal OwnHotkeys(WorldSession session, INetworkClient client)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        /// <summary>Muda a cada entrada alterada.</summary>
        public int Version { get; private set; }

        /// <summary>A aba 0 chegou nesta entrada no jogo.</summary>
        public bool Received { get; private set; }

        /// <summary>A entrada crua; vazia fora das abas e índices válidos.</summary>
        public HotkeyEntry Get(int tab, int index) => Valid(tab, index) ? _entries[At(tab, index)] : default;

        /// <summary>Põe a skill no slot e envia 0x0B21; substitui qualquer entrada, item inclusive.</summary>
        public bool SetSkill(int tab, int index, int skillId, int level) =>
            CanSend(tab, index) && Put(tab, index, new HotkeyEntry(HotkeyEntry.TypeSkill, (uint)skillId, (short)level));

        /// <summary>
        /// Põe o item no slot e envia 0x0B21; substitui qualquer entrada. Grava quantidade 0: o total vem do inventário
        /// (SPEC-0026 FR-18; PLAN-0026 D8).
        /// </summary>
        public bool SetItem(int tab, int index, uint itemId) =>
            CanSend(tab, index) && Put(tab, index, new HotkeyEntry(HotkeyEntry.TypeItem, itemId, 0));

        /// <summary>Esvazia o slot; falso se já está vazio.</summary>
        public bool Clear(int tab, int index) =>
            CanSend(tab, index) && !_entries[At(tab, index)].IsEmpty && Put(tab, index, default);

        /// <summary>Troca as duas entradas de verdade (itens inclusive) com dois 0x0B21.</summary>
        public bool Swap(int tab, int a, int b)
        {
            if (!CanSend(tab, a) || !CanSend(tab, b)) return false;
            var first = _entries[At(tab, a)];
            var second = _entries[At(tab, b)];
            return Put(tab, a, second) && Put(tab, b, first);
        }

        // H3: a aba 1 só vem quando tem conteúdo, e depois da aba 0; por isso a aba 0 zera a aba 1.
        internal void Replace(in HOTKEY_LIST p)
        {
            if (p.Tab >= Tabs)
            {
                Debug.LogWarning($"HOTKEY_LIST com aba {p.Tab} ignorada");
                return;
            }
            if (p.Tab == 0)
            {
                Array.Clear(_entries, PerTab, PerTab);
                Received = true;
            }
            Array.Copy(p.Hotkeys, 0, _entries, At(p.Tab, 0), PerTab);
            Version++;
        }

        internal void Reset()
        {
            Array.Clear(_entries, 0, _entries.Length);
            Received = false;
            Version++;
        }

        static bool Valid(int tab, int index) => (uint)tab < Tabs && (uint)index < PerTab;

        static int At(int tab, int index) => tab * PerTab + index;

        // O pacote não valida a aba nem o índice (H2): índice 38 na aba 0 cairia na aba 1.
        bool CanSend(int tab, int index) => Received && _session.InGame && Valid(tab, index);

        // Entrada igual à atual: nada é enviado. Só muda a local se o envio saiu.
        bool Put(int tab, int index, in HotkeyEntry entry)
        {
            ref var current = ref _entries[At(tab, index)];
            if (current.Type == entry.Type && current.Id == entry.Id && current.Count == entry.Count) return true;
            if (!_client.Send(new HOTKEY_CHANGE((ushort)tab, (ushort)index, entry))) return false;
            current = entry;
            Version++;
            return true;
        }
    }
}
