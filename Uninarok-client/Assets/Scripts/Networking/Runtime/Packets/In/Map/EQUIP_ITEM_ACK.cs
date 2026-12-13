using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0999 (ZC_REQ_WEAR_EQUIP_ACK), 11 bytes. Resposta ao pedido de vestir um item
    /// (SPEC-0026 FR-6, FR-10, plan H4).
    /// </summary>
    [InPacket(PacketIds.EQUIP_ITEM_ACK, Size)]
    public readonly struct EQUIP_ITEM_ACK
    {
        public const int Size = 11;

        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;
        /// <summary>Onde o item foi vestido.</summary>
        public readonly uint Location;
        public readonly ushort ViewSprite;
        /// <summary>0: sucesso.</summary>
        public readonly byte Result;

        public EQUIP_ITEM_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Index = r.ReadUInt16();
            Location = r.ReadUInt32();
            ViewSprite = r.ReadUInt16();
            Result = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
