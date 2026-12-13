using System;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x08BB, 8 bytes. Resultado da criação do PIN (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.5.</summary>
    public readonly struct PINCODE_MAKESTATE
    {
        public readonly short State;
        public readonly int PincodeSeed;

        public PINCODE_MAKESTATE(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
