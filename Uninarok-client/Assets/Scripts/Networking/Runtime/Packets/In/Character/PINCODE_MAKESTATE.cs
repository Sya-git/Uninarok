using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x08BB, 8 bytes. Resultado da criação do PIN (SPEC-0023 plan 4.2).</summary>
    [InPacket(PacketIds.PINCODE_MAKESTATE, Size)]
    public readonly struct PINCODE_MAKESTATE
    {
        public const int Size = 8;

        public readonly short State;
        public readonly int PincodeSeed;

        public PINCODE_MAKESTATE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            State = r.ReadInt16();
            PincodeSeed = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
