using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x099A (ZC_REQ_TAKEOFF_EQUIP_ACK), 9 bytes. Um item vestido foi retirado, ou o
    /// pedido foi recusado (SPEC-0026 FR-6, plan H4).
    /// </summary>
    [InPacket(PacketIds.UNEQUIP_ITEM_ACK, Size)]
    public readonly struct UNEQUIP_ITEM_ACK
    {
        public const int Size = 9;

        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;
        public readonly uint Location;
        /// <summary>0: sucesso.</summary>
        public readonly byte Result;

        public UNEQUIP_ITEM_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Index = r.ReadUInt16();
            Location = r.ReadUInt32();
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
