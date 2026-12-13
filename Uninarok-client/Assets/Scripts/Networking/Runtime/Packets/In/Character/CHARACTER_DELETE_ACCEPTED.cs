using System;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x082A, 10 bytes. Resposta à exclusão definitiva (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.7.</summary>
    public readonly struct CHARACTER_DELETE_ACCEPTED
    {
        public readonly int CharId;
        public readonly int Result;

        public CHARACTER_DELETE_ACCEPTED(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
