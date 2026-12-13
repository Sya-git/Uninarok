using System;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x0B70, tamanho variável. Resposta à mudança de slot (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.10.</summary>
    public readonly struct CHARACTER_SLOT_MOVED
    {
        public readonly ushort Result;

        public CHARACTER_SLOT_MOVED(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
