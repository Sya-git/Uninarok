using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x082B, 6 bytes. Cancela a exclusão (SPEC-0023 plan 4.2).</summary>
    [OutPacket(PacketIds.CHARACTER_DELETE_CANCEL, Size)]
    public readonly struct CHARACTER_DELETE_CANCEL : IOutgoingPacket
    {
        public const int Size = 6;

        public readonly int CharId;

        public CHARACTER_DELETE_CANCEL(int charId)
        {
            CharId = charId;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.CHARACTER_DELETE_CANCEL);
            w.WriteInt32(CharId);
        }
    }
}
