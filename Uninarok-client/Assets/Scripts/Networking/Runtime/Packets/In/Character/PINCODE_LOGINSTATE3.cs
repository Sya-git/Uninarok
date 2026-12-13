using System;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x0AE9, 13 bytes. Estado do PIN com indicador extra (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.5.</summary>
    public readonly struct PINCODE_LOGINSTATE3
    {
        public readonly int PincodeSeed;
        public readonly int AccountId;
        public readonly short State;
        public readonly byte Flag;

        public PINCODE_LOGINSTATE3(ReadOnlySpan<byte> payload) : this()
        {
        }
    }
}
