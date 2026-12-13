using System;
using Uninarok.Networking.Data;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x0B72, tamanho variável. Página de registros de personagem (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.12.</summary>
    public readonly struct CHARACTER_PAGE_DATA
    {
        public readonly CharInfo[] Characters;

        public CHARACTER_PAGE_DATA(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
