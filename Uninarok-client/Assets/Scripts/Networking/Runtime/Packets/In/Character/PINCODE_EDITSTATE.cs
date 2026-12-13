using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x08BF, 8 bytes. Resultado da troca do PIN, com uma nova seed (SPEC-0023 plan 4.2).</summary>
    [InPacket(PacketIds.PINCODE_EDITSTATE, Size)]
    public readonly struct PINCODE_EDITSTATE
    {
        public const int Size = 8;

        public readonly short State;
        public readonly int PincodeSeed;

        public PINCODE_EDITSTATE(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            State = r.ReadInt16();
            PincodeSeed = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}
