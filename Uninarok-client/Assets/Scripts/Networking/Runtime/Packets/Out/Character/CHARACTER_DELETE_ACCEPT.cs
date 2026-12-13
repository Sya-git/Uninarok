using System;
using Unity.Collections;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x0829, 12 bytes. Exclusão definitiva com nascimento AAMMDD (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.8.</summary>
    public readonly struct CHARACTER_DELETE_ACCEPT
    {
        public readonly int CharId;
        public readonly FixedString32Bytes BirthDate;

        public CHARACTER_DELETE_ACCEPT(int charId, in FixedString32Bytes birthDate) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
