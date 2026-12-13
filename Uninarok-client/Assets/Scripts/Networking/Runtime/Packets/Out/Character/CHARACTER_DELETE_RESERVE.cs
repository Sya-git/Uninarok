using System;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x0827, 6 bytes. Agenda a exclusão (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.8.</summary>
    public readonly struct CHARACTER_DELETE_RESERVE
    {
        public readonly int CharId;

        public CHARACTER_DELETE_RESERVE(int charId) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
