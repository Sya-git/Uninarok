using System;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x08C5, 6 bytes. Pergunta o estado do PIN (SPEC-0023 plan 4.2). Ainda sem lógica: implementado em T1.6.</summary>
    public readonly struct PINCODE_WINDOW_REQUEST
    {
        public readonly int AccountId;

        public PINCODE_WINDOW_REQUEST(int accountId) : this()
        {
        }

        public int WireSize => 0;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}
