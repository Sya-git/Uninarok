using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x0AE9, 13 bytes. Estado do PIN com indicador extra (SPEC-0023 plan 4.2).</summary>
    [InPacket(PacketIds.PINCODE_LOGINSTATE3, Size)]
    public readonly struct PINCODE_LOGINSTATE3
    {
        public const int Size = 13;

        public readonly int PincodeSeed;
        public readonly int AccountId;
        public readonly short State;
        public readonly byte Flag;

        public PINCODE_LOGINSTATE3(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            PincodeSeed = r.ReadInt32();
            AccountId = r.ReadInt32();
            State = r.ReadInt16();
            Flag = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
