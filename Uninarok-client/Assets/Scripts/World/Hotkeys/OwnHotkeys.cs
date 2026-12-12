using Uninarok.Networking.Client;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.World
{
    /// <summary>
    /// Os atalhos do personagem próprio como o servidor os guarda (2 abas de 38 entradas, itens incluídos), da sessão,
    /// mantidos entre mapas; é o único a enviar <c>HOTKEY_CHANGE</c> (SPEC-0020 FR-4, FR-6, FR-11; PLAN-0020 4.2).
    /// Thread principal. Corpo vazio até T2.2.
    /// </summary>
    public sealed class OwnHotkeys
    {
        public const int Tabs = 2, PerTab = 38, Bars = 4, SlotsPerBar = 9, FirstExtra = 36, Extras = 2;

        internal OwnHotkeys(WorldSession session, INetworkClient client) { }

        /// <summary>Muda a cada entrada alterada.</summary>
        public int Version { get; }

        /// <summary>A aba 0 chegou nesta entrada no jogo.</summary>
        public bool Received { get; }

        public HotkeyEntry Get(int tab, int index) => default;

        /// <summary>Põe a skill no slot e envia 0x0B21; substitui qualquer entrada, item inclusive.</summary>
        public bool SetSkill(int tab, int index, int skillId, int level) => false;

        /// <summary>Esvazia o slot, só se a entrada é skill.</summary>
        public bool Clear(int tab, int index) => false;

        /// <summary>Troca as duas entradas de verdade (itens inclusive) com dois 0x0B21.</summary>
        public bool Swap(int tab, int a, int b) => false;

        internal void Replace(in HOTKEY_LIST p) { }

        internal void Reset() { }
    }
}
