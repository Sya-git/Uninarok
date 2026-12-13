using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x08C5, 6 bytes. Pergunta o estado do PIN (SPEC-0023 plan 4.2).</summary>
    [OutPacket(PacketIds.PINCODE_WINDOW_REQUEST, Size)]
    public readonly struct PINCODE_WINDOW_REQUEST : IOutgoingPacket
    {
        public const int Size = 6;

        public readonly int AccountId;

        public PINCODE_WINDOW_REQUEST(int accountId)
        {
            AccountId = accountId;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PINCODE_WINDOW_REQUEST);
            w.WriteInt32(AccountId);
        }
    }
}
