using System;
using Unity.Collections;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x08BA, 10 bytes. Cria o PIN (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.6.</summary>
    public readonly struct PINCODE_SETNEW
    {
        public readonly int AccountId;
        public readonly FixedString32Bytes Pin;

        public PINCODE_SETNEW(int accountId, in FixedString32Bytes pin) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
