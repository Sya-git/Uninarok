using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x0827, 6 bytes. Agenda a exclusão (SPEC-0023 plan 4.2).</summary>
    [OutPacket(PacketIds.CHARACTER_DELETE_RESERVE, Size)]
    public readonly struct CHARACTER_DELETE_RESERVE : IOutgoingPacket
    {
        public const int Size = 6;

        public readonly int CharId;

        public CHARACTER_DELETE_RESERVE(int charId)
        {
            CharId = charId;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.CHARACTER_DELETE_RESERVE);
            w.WriteInt32(CharId);
        }
    }
}
