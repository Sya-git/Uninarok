using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Cliente para servidor de personagem, 0x08D4, 8 bytes. Move ou troca um personagem de slot (SPEC-0023 plan 4.2).</summary>
    [OutPacket(PacketIds.CHARACTER_SLOT_MOVE, Size)]
    public readonly struct CHARACTER_SLOT_MOVE : IOutgoingPacket
    {
        public const int Size = 8;

        public readonly ushort FromSlot;
        public readonly ushort ToSlot;

        public CHARACTER_SLOT_MOVE(ushort fromSlot, ushort toSlot)
        {
            FromSlot = fromSlot;
            ToSlot = toSlot;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.CHARACTER_SLOT_MOVE);
            w.WriteUInt16(FromSlot);
            w.WriteUInt16(ToSlot);
            w.WriteUInt16(0);                       // não usado pelo servidor
        }
    }
}
