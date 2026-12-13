using System;
using Unity.Collections;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x08BE, 14 bytes. Troca o PIN (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.6.</summary>
    public readonly struct PINCODE_CHANGE
    {
        public readonly int AccountId;
        public readonly FixedString32Bytes OldPin;
        public readonly FixedString32Bytes NewPin;

        public PINCODE_CHANGE(int accountId, in FixedString32Bytes oldPin, in FixedString32Bytes newPin) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
