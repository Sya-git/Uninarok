using System;
using Unity.Collections;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x08BE, 14 bytes. Troca o PIN (SPEC-0023 plan 4.2).</summary>
    [OutPacket(PacketIds.PINCODE_CHANGE, Size)]
    public readonly struct PINCODE_CHANGE : IOutgoingPacket
    {
        public const int Size = 14;

        public readonly int AccountId;
        public readonly FixedString32Bytes OldPin;
        public readonly FixedString32Bytes NewPin;

        public PINCODE_CHANGE(int accountId, in FixedString32Bytes oldPin, in FixedString32Bytes newPin)
        {
            AccountId = accountId;
            OldPin = oldPin;
            NewPin = newPin;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PINCODE_CHANGE);
            w.WriteInt32(AccountId);
            PinWire.Write(ref w, in OldPin);
            PinWire.Write(ref w, in NewPin);
        }
    }
}
