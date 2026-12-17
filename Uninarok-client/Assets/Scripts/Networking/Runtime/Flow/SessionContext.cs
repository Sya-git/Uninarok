using System.Collections.Generic;
using Uninarok.Networking.Data;

namespace Uninarok.Networking.Flow
{
    /// <summary>
    /// The single, correctly typed record handed from one server to the next (SPEC-0001 FR-12; plan 4.9): account,
    /// authorization codes, selected character, map address. It is the only place the flow and the managers share data.
    /// Ports are <c>ushort</c> end to end.
    /// </summary>
    public sealed class SessionContext
    {
        // login server
        public uint AccountId;
        public int AuthCode;
        public uint UserLevel;
        public AccountSex Sex;
        public readonly List<ServerEndpoint> Servers = new List<ServerEndpoint>();

        // character server
        public readonly List<CharInfo> Characters = new List<CharInfo>();
        public CharacterSlots Slots;

        /// <summary>Endereço do char-server escolhido em <c>SelectServer</c>; serve para reconectar ao voltar à seleção (SPEC-0024 plan 4.2).</summary>
        public ServerEndpoint CharacterServer;
        public int CharacterId;
        public byte SelectedSlot;

        /// <summary>Prazo local de exclusão por <c>CharId</c>, em milissegundos do <c>IClock.NowMs</c> (SPEC-0023 plan 4.5).</summary>
        public readonly Dictionary<int, long> DeleteDeadlines = new Dictionary<int, long>();

        // map server
        public MapEndpoint Map;
        public MapEntry Entry;

        /// <summary>Forgets everything: a new login starts from an empty session.</summary>
        public void Reset()
        {
            AccountId = 0;
            AuthCode = 0;
            UserLevel = 0;
            Sex = default;
            Servers.Clear();
            Characters.Clear();
            DeleteDeadlines.Clear();
            Slots = default;
            CharacterServer = default;
            CharacterId = 0;
            SelectedSlot = 0;
            Map = default;
            Entry = default;
        }
    }
}
