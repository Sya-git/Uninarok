using System;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x0828, 14 bytes. Resposta ao agendamento de exclusão (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.7.</summary>
    public readonly struct CHARACTER_DELETE_RESERVED
    {
        public readonly int CharId;
        public readonly int Result;
        public readonly int Seconds;

        public CHARACTER_DELETE_RESERVED(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
