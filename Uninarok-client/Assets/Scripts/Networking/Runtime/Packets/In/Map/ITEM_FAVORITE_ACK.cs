using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0908 (ZC_INVENTORY_TAB), 5 bytes. Um item entrou ou saiu dos favoritos (SPEC-0026
    /// FR-6, plan H5).
    /// </summary>
    [InPacket(PacketIds.ITEM_FAVORITE_ACK, Size)]
    public readonly struct ITEM_FAVORITE_ACK
    {
        public const int Size = 5;

        /// <summary>O slot mais 2.</summary>
        public readonly ushort Index;
        /// <summary>0: favorito; 1: normal.</summary>
        public readonly byte Type;

        public ITEM_FAVORITE_ACK(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Index = r.ReadUInt16();
            Type = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}
