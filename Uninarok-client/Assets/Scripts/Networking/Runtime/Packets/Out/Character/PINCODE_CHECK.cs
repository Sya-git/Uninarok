using System;
using Unity.Collections;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x08B8, 10 bytes. Envia o PIN (SPEC-0023 plan 4.2).</summary>
    [OutPacket(PacketIds.PINCODE_CHECK, Size)]
    public readonly struct PINCODE_CHECK : IOutgoingPacket
    {
        public const int Size = 10;

        public readonly int AccountId;
        public readonly FixedString32Bytes Pin;

        public PINCODE_CHECK(int accountId, in FixedString32Bytes pin)
        {
            AccountId = accountId;
            Pin = pin;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PINCODE_CHECK);
            w.WriteInt32(AccountId);
            PinWire.Write(ref w, in Pin);
        }
    }
}
