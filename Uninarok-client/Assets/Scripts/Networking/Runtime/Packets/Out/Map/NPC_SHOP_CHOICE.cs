using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para servidor de mapa, 0x00C5 (<c>CZ_ACK_SELECT_DEALTYPE</c>), 7 bytes. Escolha entre comprar e vender (SPEC-0029 plano 4.1).</summary>
    [OutPacket(PacketIds.NPC_SHOP_CHOICE, Size)]
    public readonly struct NPC_SHOP_CHOICE : IOutgoingPacket
    {
        public const int Size = 7;
        public const byte Buy = 0;
        public const byte Sell = 1;

        public readonly uint NpcId;
        public readonly byte Type;

        public NPC_SHOP_CHOICE(uint npcId, byte type)
        {
            NpcId = npcId;
            Type = type;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.NPC_SHOP_CHOICE);
            w.WriteUInt32(NpcId);
            w.WriteByte(Type);
        }
    }
}
