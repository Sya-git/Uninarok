using System;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x082C, 10 bytes. Resposta ao cancelamento da exclusão (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.7.</summary>
    public readonly struct CHARACTER_DELETE_CANCELLED
    {
        public readonly int CharId;
        public readonly int Result;

        public CHARACTER_DELETE_CANCELLED(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
